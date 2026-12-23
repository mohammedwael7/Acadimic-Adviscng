using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;
using FluentValidation;

namespace AcademicAdvising.Application.Registration;

/// <summary>Opens the student's draft, or starts one.</summary>
/// <param name="StudentId">Null means the signed-in student.</param>
/// <param name="SemesterId">Null means the semester whose registration is open.</param>
/// <param name="Reason">Why somebody else registers for the student. A student needs none.</param>
public sealed record StartRegistration(int? StudentId, int? SemesterId, string? Reason);

internal sealed class StartRegistrationValidator : AbstractValidator<StartRegistration>
{
    public StartRegistrationValidator(IRequestContext context)
    {
        When(_ => !context.Roles.Contains(RoleName.Student), () =>
        {
            RuleFor(r => r.StudentId).NotNull().WithName("الطالب");
            RuleFor(r => r.Reason).NotEmpty().MaximumLength(300).WithName("سبب التسجيل بالنيابة");
        });
    }
}

internal sealed class StartRegistrationHandler(
    IRequestContext context, IStudentScope scope, IStudentRepository students, IRegistrationReader reader,
    IRegistrationStore store, IRegistrationRequestRepository requests, RegistrationContext registration,
    RequestEditor editor, RegistrationJournal journal, IUnitOfWork unitOfWork)
    : ICommandHandler<StartRegistration, RequestView>
{
    public async Task<Result<RequestView>> HandleAsync(StartRegistration command, CancellationToken cancellationToken)
    {
        var studentId = await scope.ResolveAsync(command.StudentId?.ToString() ?? "me", cancellationToken);
        if (!studentId.IsSuccess)
        {
            return studentId.Error!;
        }

        Result<RequestView> result = Error.NotFound();
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await store.LockStudentAsync(studentId.Value, token);
            var student = (await students.GetByIdAsync(studentId.Value, token))!;
            result = await StartAsync(student, command, token);
        }, cancellationToken);
        return result;
    }

    private async Task<Result<RequestView>> StartAsync(
        Student student, StartRegistration command, CancellationToken cancellationToken)
    {
        if (RequestEditor.RefusalOf(student) is { } refusal)
        {
            return refusal;
        }

        var period = await registration.FindOpenPeriodAsync(student.StudentId, command.SemesterId, cancellationToken);
        if (period is null)
        {
            const string closed = "التسجيل غير مفتوح الآن";
            return Error.RuleViolation(closed,
                [new(RegistrationRuleCodes.PeriodOpen, ValidationSeverity.Fail, closed)]);
        }

        // The mode comes from who is signed in, never from the request body.
        var userId = context.RequiredUserId();
        var reason = userId == student.UserId ? null : command.Reason;
        var draft = await store.GetDraftIdAsync(student.StudentId, period.SemesterId, cancellationToken) is { } id
            ? await store.GetAsync(id, cancellationToken)
            : null;
        if (draft?.PeriodId == period.PeriodId)
        {
            if (draft.ActingUserId != userId)
            {
                draft.HandOver(userId, reason);
                journal.OnBehalf("REGISTRATION_TAKEN_OVER", draft, student);
                store.MarkChanged(draft);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return await editor.ViewAsync(draft, student, cancellationToken);
        }

        var request = reason is null
            ? RegistrationRequest.StartSelf(student.StudentId, period.SemesterId, period.PeriodId, userId)
            : RegistrationRequest.StartAssisted(
                student.StudentId, period.SemesterId, period.PeriodId, userId, reason);
        await FillAsync(request, draft, period, cancellationToken);
        if (draft is not null)
        {
            // Saved first, because a student has one draft in a semester.
            draft.Cancel();
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        requests.Add(request);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        journal.OnBehalf("REGISTRATION_STARTED", request, student);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await editor.ViewAsync(
            (await store.GetAsync(request.RequestId, cancellationToken))!, student, cancellationToken);
    }

    /// <summary>
    /// Carries over what the student chose in an earlier period. An add/drop request is the whole semester, so it
    /// also starts with the registered courses. In the other periods those would only be repeated.
    /// </summary>
    private async Task FillAsync(
        RegistrationRequest request, RegistrationRequest? old, RegistrationPeriod period,
        CancellationToken cancellationToken)
    {
        var registered = (await reader.GetRegisteredCreditsAsync(
            request.StudentId, request.SemesterId, cancellationToken)).Keys.ToHashSet();
        foreach (var item in old?.Items.Where(i => !registered.Contains(i.CourseId)) ?? [])
        {
            request.AddCourse(item.CourseId, item.SourceRecItemId);
        }

        if (period.PeriodType == PeriodType.AddDrop)
        {
            foreach (var courseId in registered)
            {
                request.AddCourse(courseId);
            }
        }
    }
}
