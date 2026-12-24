using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Improvement;
using FluentValidation;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>Replaces the text and the steps of an active plan. The risk or warning behind it stays.</summary>
public sealed record UpdateImprovementPlan(
    int ImprovementPlanId, string? Goals, string? Rationale, DateOnly? StartDate, DateOnly? TargetDate,
    IReadOnlyList<PlanStep>? Items) : IPlanContent;

/// <param name="ImprovementPlanId">The plan.</param>
/// <param name="Status">Completed or Cancelled.</param>
/// <param name="OutcomeNote">What came out of it.</param>
public sealed record CloseImprovementPlan(int ImprovementPlanId, ImprovementPlanStatus? Status, string? OutcomeNote);

internal sealed class UpdateImprovementPlanValidator : AbstractValidator<UpdateImprovementPlan>
{
    public UpdateImprovementPlanValidator() => this.CheckContent();
}

internal sealed class CloseImprovementPlanValidator : AbstractValidator<CloseImprovementPlan>
{
    public CloseImprovementPlanValidator()
    {
        RuleFor(r => r.Status).Must(s => s is ImprovementPlanStatus.Completed or ImprovementPlanStatus.Cancelled)
            .WithMessage("حدد هل الخطة مكتملة أو ملغاة").WithName("الحالة");
        RuleFor(r => r.OutcomeNote).NotEmpty().MaximumLength(1000).WithName("النتيجة");
    }
}

internal sealed class UpdateImprovementPlanHandler(
    PlanAccess access, PlanStepChecker checker, IStudentRepository students, IImprovementPlanRepository plans,
    PlanJournal journal, IUnitOfWork unitOfWork) : ICommandHandler<UpdateImprovementPlan, ImprovementPlanView>
{
    public async Task<Result<ImprovementPlanView>> HandleAsync(
        UpdateImprovementPlan request, CancellationToken cancellationToken)
    {
        var stored = await plans.FindAsync(request.ImprovementPlanId, cancellationToken);
        if (stored is null || await access.AsAdvisorAsync(stored.StudentId, cancellationToken) is not { } sides)
        {
            return Error.NotFound();
        }

        if (stored.Status != ImprovementPlanStatus.Active)
        {
            return PlanErrors.Closed;
        }

        var steps = request.Steps();
        var student = (await students.GetByIdAsync(stored.StudentId, cancellationToken))!;
        var limits = await checker.CheckAsync(student, steps, stored.Steps(), cancellationToken);
        if (!limits.IsSuccess)
        {
            return limits.Error!;
        }

        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var plan = (await plans.GetForUpdateAsync(stored.ImprovementPlanId, token))!;
            if (plan.Status != ImprovementPlanStatus.Active)
            {
                error = PlanErrors.Closed;
                return;
            }

            var before = PlanJournal.Snapshot(plan);
            plan.Revise(request.Goals!, request.Rationale, request.StartDate!.Value, request.TargetDate);
            if (!plan.Steps().SequenceEqual(steps))
            {
                foreach (var item in plan.Items.ToList())
                {
                    plan.RemoveItem(item);
                }

                // The new steps get their ids here, so that the audit entry lists them in their order.
                plan.AddSteps(steps, limits.Value);
                await unitOfWork.SaveChangesAsync(token);
            }

            if (PlanJournal.Snapshot(plan) != before)
            {
                await journal.ChangedAsync(plan, sides.StudentUserId, before, token);
                await unitOfWork.SaveChangesAsync(token);
            }
        }, cancellationToken);
        return error is null ? (await plans.FindAsync(stored.ImprovementPlanId, cancellationToken))! : error;
    }
}

internal sealed class CloseImprovementPlanHandler(
    PlanAccess access, IImprovementPlanRepository plans, PlanJournal journal, IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CloseImprovementPlan, ImprovementPlanView>
{
    public async Task<Result<ImprovementPlanView>> HandleAsync(
        CloseImprovementPlan request, CancellationToken cancellationToken)
    {
        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var plan = await plans.GetForUpdateAsync(request.ImprovementPlanId, token);
            if (plan is null || await access.AsAdvisorAsync(plan.StudentId, token) is not { } sides)
            {
                error = Error.NotFound();
                return;
            }

            if (plan.Status != ImprovementPlanStatus.Active)
            {
                error = PlanErrors.Closed;
                return;
            }

            var before = PlanJournal.Snapshot(plan);
            var now = clock.GetUtcNow().UtcDateTime;
            if (request.Status == ImprovementPlanStatus.Completed)
            {
                plan.Complete(request.OutcomeNote!, now);
            }
            else
            {
                plan.Cancel(request.OutcomeNote!, now);
            }

            await journal.ClosedAsync(plan, sides.StudentUserId, before, token);
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return error is null ? (await plans.FindAsync(request.ImprovementPlanId, cancellationToken))! : error;
    }
}
