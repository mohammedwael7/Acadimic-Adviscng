using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using FluentValidation;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>The advisor writes a plan for a struggling student, because of an open risk or an active warning.</summary>
public sealed record CreateImprovementPlan(
    int? StudentId, long? RiskId, int? WarningId, string? Goals, string? Rationale, DateOnly? StartDate,
    DateOnly? TargetDate, IReadOnlyList<PlanStep>? Items) : IPlanContent;

internal sealed class CreateImprovementPlanValidator : AbstractValidator<CreateImprovementPlan>
{
    public CreateImprovementPlanValidator()
    {
        RuleFor(r => r.StudentId).NotNull().WithName("الطالب");
        this.CheckContent();
    }
}

internal sealed class CreateImprovementPlanHandler(
    PlanAccess access, PlanStepChecker checker, IStudentRepository students, IRiskRepository risks,
    IImprovementPlanRepository plans, IRegistrationStore store, PlanJournal journal, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateImprovementPlan, ImprovementPlanView>
{
    public async Task<Result<ImprovementPlanView>> HandleAsync(
        CreateImprovementPlan request, CancellationToken cancellationToken)
    {
        var studentId = request.StudentId!.Value;
        if (await access.AsAdvisorAsync(studentId, cancellationToken) is not { } sides)
        {
            return Error.NotFound();
        }

        if (await CheckCauseAsync(request, studentId, cancellationToken) is { } refused)
        {
            return refused;
        }

        var steps = request.Steps();
        var student = (await students.GetByIdAsync(studentId, cancellationToken))!;
        var others = await plans.GetActiveChangesAsync(studentId, null, cancellationToken);
        var limits = await checker.CheckAsync(student, steps, [], others, cancellationToken);
        if (!limits.IsSuccess)
        {
            return limits.Error!;
        }

        var plan = new ImprovementPlan(studentId, sides.AdvisorId, request.Goals!, request.StartDate!.Value,
            request.WarningId, request.RiskId, request.Rationale, request.TargetDate);
        plan.AddSteps(steps, limits.Value);

        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            // Two plans written at the same time must not pass the common limit together.
            await store.LockStudentAsync(studentId, token);
            if (!others.SequenceEqual(await plans.GetActiveChangesAsync(studentId, null, token)))
            {
                error = Error.Conflict();
                return;
            }

            // The audit entry and the notification need the id of the plan, which exists after the first save.
            plans.Add(plan);
            await unitOfWork.SaveChangesAsync(token);
            await journal.CreatedAsync(plan, sides.StudentUserId, token);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return error is null ? (await plans.FindAsync(plan.ImprovementPlanId, cancellationToken))! : error;
    }

    /// <summary>BR-IMP-01.</summary>
    private async Task<Error?> CheckCauseAsync(
        CreateImprovementPlan request, int studentId, CancellationToken cancellationToken)
    {
        if (request.RiskId is null && request.WarningId is null)
        {
            return Refuse("PLAN_NEEDS_CAUSE", "اربط خطة التحسين بخطر مفتوح أو إنذار نشط");
        }

        if (request.RiskId is { } riskId && !await plans.IsOpenRiskAsync(riskId, studentId, cancellationToken))
        {
            return Refuse("RISK_NOT_OPEN", "الخطر غير موجود لهذا الطالب أو انتهى");
        }

        if (request.WarningId is not { } warningId)
        {
            return null;
        }

        var warning = (await risks.GetWarningsAsync(studentId, cancellationToken))
            .FirstOrDefault(w => w.Warning.WarningId == warningId);
        if (warning?.Warning.Status != WarningStatus.Active)
        {
            return Refuse("WARNING_NOT_ACTIVE", "الإنذار غير موجود لهذا الطالب أو انتهى");
        }

        // The student sees the plan at once, so it would reveal a result before the faculty publishes it.
        return warning.Warning.ReasonCode == WarningReason.LowCgpa && !warning.IsCgpaPublished
            ? Refuse("RESULT_NOT_PUBLISHED", "نتيجة فصل هذا الإنذار لم تُنشر بعد")
            : null;
    }

    private static Error Refuse(string code, string message) =>
        Error.RuleViolation("لا يمكن حفظ خطة التحسين", [new(code, ValidationSeverity.Fail, message)]);
}

/// <summary>
/// The current advisor of the student writes, changes and closes the plans, also one that a former advisor wrote.
/// Otherwise a plan would stay open for ever after the student moves to another advisor.
/// </summary>
internal sealed class PlanAccess(IRequestContext context, IStudentScope scope, IMeetingRepository meetings)
{
    /// <summary>Null when the signed-in user is not the student's current advisor.</summary>
    public async Task<MeetingSides?> AsAdvisorAsync(int studentId, CancellationToken cancellationToken) =>
        (await scope.ResolveAsync($"{studentId}", cancellationToken)).IsSuccess
        && await meetings.GetCurrentSidesAsync(studentId, cancellationToken) is { } sides
        && sides.AdvisorUserId == context.RequiredUserId()
            ? sides
            : null;
}

internal static class PlanErrors
{
    public static readonly Error Closed =
        Error.Conflict("خطة التحسين مغلقة. يمكن تصحيح النتيجة والملاحظة فقط", "PLAN_CLOSED");

    public static readonly Error StillActive = Error.Conflict("خطة التحسين ما زالت نشطة. أغلقها أولًا", "PLAN_ACTIVE");

    public static readonly Error RegistrationClosed =
        Error.Conflict("انتهى موعد التسجيل، ولا يمكن تعديل خطة التحسين", "REGISTRATION_CLOSED");
}

internal static class PlanSteps
{
    /// <param name="plan">The plan.</param>
    /// <param name="steps">Steps that <see cref="PlanStepChecker"/> accepted.</param>
    /// <param name="limits">Its answer.</param>
    public static void AddSteps(
        this ImprovementPlan plan, IEnumerable<PlanStep> steps, IReadOnlyDictionary<int, int> limits)
    {
        foreach (var step in steps)
        {
            if (step.ChangeType is { } change)
            {
                var semesterId = step.TargetSemesterId!.Value;
                plan.AddCourseChange(step.ActionType!.Value, step.ReasonText!, step.CourseId!.Value, semesterId, change,
                    limits[semesterId]);
            }
            else
            {
                plan.AddStep(step.ActionType!.Value, step.ReasonText!, step.CourseId, step.TargetSemesterId);
            }
        }
    }
}
