using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;
using FluentValidation;

namespace AcademicAdvising.Application.Registration;

/// <summary>Registers the courses of a draft. All of them, or none.</summary>
public sealed record ConfirmRegistration(int RequestId, byte[] RowVersion);

internal sealed class ConfirmRegistrationValidator : AbstractValidator<ConfirmRegistration>
{
    public ConfirmRegistrationValidator() => RuleFor(r => r.RowVersion).NotEmpty().WithName("نسخة الطلب");
}

internal sealed class ConfirmRegistrationHandler(
    RequestEditor editor, IRegistrationStore store, IEnrollmentRepository enrollments, RegistrationJournal journal,
    IRequestContext context, TimeProvider clock) : ICommandHandler<ConfirmRegistration, RequestView>
{
    public Task<Result<RequestView>> HandleAsync(ConfirmRegistration command, CancellationToken cancellationToken) =>
        editor.ChangeAsync(command.RequestId, command.RowVersion, ConfirmAsync, cancellationToken);

    private async Task<Error?> ConfirmAsync(
        RegistrationRequest request, Student student, CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0)
        {
            const string empty = "الطلب لا يحتوي على مقررات";
            return Error.RuleViolation(empty, [new("EMPTY_REQUEST", ValidationSeverity.Fail, empty)]);
        }

        // From here on nobody else can take a seat in these courses, so the seats counted below stay true.
        await store.LockOfferingsAsync(
            request.SemesterId, [.. request.Items.Select(i => i.CourseId)], cancellationToken);
        var (check, facts) = await editor.ValidateAsync(request, student, cancellationToken);
        if (Refusal(check) is { } refusal)
        {
            return refusal;
        }

        var now = clock.GetUtcNow().UtcDateTime;
        request.Confirm((byte)check.TotalCredits, facts.Cgpa, now);
        await RegisterAsync(request, check, facts, cancellationToken);
        UseOverrides(check, student, now);
        journal.OnBehalf("REGISTRATION_CONFIRMED", request, student);
        journal.TellStudent(request, student);
        return null;
    }

    /// <summary>A full course is a conflict with another student. Everything else is a broken rule.</summary>
    private static Error? Refusal(RegistrationCheck check)
    {
        var fails = check.Findings.Where(f => f.Severity == ValidationSeverity.Fail).ToList();
        if (fails.Count == 0)
        {
            return null;
        }

        return fails.All(f => f.RuleCode == RegistrationRuleCodes.Capacity)
            ? Error.Conflict(string.Join(" · ", fails.Select(f => f.Message)), RegistrationRuleCodes.Capacity)
            : Error.RuleViolation("التسجيل لا يستوفي كل القواعد",
                [.. fails.Select(f => new RuleViolation(f.RuleCode, f.Severity, f.Message))]);
    }

    private async Task RegisterAsync(
        RegistrationRequest request, RegistrationCheck check, RegistrationFacts facts,
        CancellationToken cancellationToken)
    {
        var rows = (await store.GetEnrollmentsAsync(request.StudentId, request.SemesterId, cancellationToken))
            .ToDictionary(e => e.CourseId);
        foreach (var courseId in check.DroppedCourseIds)
        {
            rows[courseId].Drop();
        }

        var offerings = (await store.GetOfferingsAsync(request.SemesterId, check.AddedCourseIds, cancellationToken))
            .ToDictionary(o => o.CourseId);
        var attempts = await store.CountAttemptsAsync(request.StudentId, check.AddedCourseIds, cancellationToken);
        var userId = context.RequiredUserId();
        foreach (var courseId in check.AddedCourseIds)
        {
            var hours = facts.Courses[courseId].CreditHours;
            var itemId = request.Items.Single(i => i.CourseId == courseId).ItemId;
            var exception = check.OverrideFor(courseId);
            var mode = exception is not null ? EnrollmentMode.Override
                : request.Mode == RequestMode.Assisted ? EnrollmentMode.Assisted
                : EnrollmentMode.Self;
            if (rows.TryGetValue(courseId, out var dropped))
            {
                dropped.RegisterAgain(hours, userId, mode, itemId, exception?.OverrideId);
                continue;
            }

            enrollments.Add(Enrollment.Register(
                request.StudentId, offerings[courseId], hours, (byte)(attempts.GetValueOrDefault(courseId) + 1),
                userId, mode, itemId, exception?.OverrideId));
        }
    }

    /// <summary>An exception works for one registration.</summary>
    private void UseOverrides(RegistrationCheck check, Student student, DateTime now)
    {
        var needed = check.AddedCourseIds.Select(check.OverrideFor).Append(check.ExtraHoursOverride)
            .OfType<RuleOverride>().Distinct().Where(o => o.Status == OverrideStatus.Active);
        foreach (var exception in needed.ToList())
        {
            exception.Use(now);
            journal.OverrideUsed(exception, student);
        }
    }
}
