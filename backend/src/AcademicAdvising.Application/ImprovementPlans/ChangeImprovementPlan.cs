using System.Linq.Expressions;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.Improvement;
using FluentValidation;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>
/// Replaces the text and the steps of an active plan, until the registration of the semesters it names is over (the
/// user's decision of 2026-12-24). The risk or warning behind it stays.
/// </summary>
public sealed record UpdateImprovementPlan(
    int ImprovementPlanId, string? Goals, string? Rationale, DateOnly? StartDate, DateOnly? TargetDate,
    IReadOnlyList<PlanStep>? Items) : IPlanContent;

/// <param name="ImprovementPlanId">The plan.</param>
/// <param name="Status">Completed or Cancelled.</param>
/// <param name="OutcomeNote">What came out of it.</param>
public sealed record CloseImprovementPlan(int ImprovementPlanId, ImprovementPlanStatus? Status, string? OutcomeNote);

/// <summary>Corrects the result and the note of a closed plan, and nothing else.</summary>
public sealed record CorrectPlanOutcome(int ImprovementPlanId, ImprovementPlanStatus? Status, string? OutcomeNote);

internal static class OutcomeRules
{
    public static void CheckOutcome<T>(
        this AbstractValidator<T> validator, Expression<Func<T, ImprovementPlanStatus?>> status,
        Expression<Func<T, string?>> outcomeNote)
    {
        validator.RuleFor(status).Must(s => s is ImprovementPlanStatus.Completed or ImprovementPlanStatus.Cancelled)
            .WithMessage("حدد هل الخطة مكتملة أو ملغاة").WithName("الحالة");
        validator.RuleFor(outcomeNote).NotEmpty().MaximumLength(1000).WithName("النتيجة");
    }
}

internal sealed class UpdateImprovementPlanValidator : AbstractValidator<UpdateImprovementPlan>
{
    public UpdateImprovementPlanValidator() => this.CheckContent();
}

internal sealed class CloseImprovementPlanValidator : AbstractValidator<CloseImprovementPlan>
{
    public CloseImprovementPlanValidator() => this.CheckOutcome(r => r.Status, r => r.OutcomeNote);
}

internal sealed class CorrectPlanOutcomeValidator : AbstractValidator<CorrectPlanOutcome>
{
    public CorrectPlanOutcomeValidator() => this.CheckOutcome(r => r.Status, r => r.OutcomeNote);
}

internal sealed class UpdateImprovementPlanHandler(
    PlanAccess access, PlanStepChecker checker, IStudentRepository students, IImprovementPlanRepository plans,
    IRegistrationStore store, PlanJournal journal, IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<UpdateImprovementPlan, ImprovementPlanView>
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

        // A plan that names no semester has no registration to wait for.
        var semesters = stored.Items.Select(i => i.TargetSemesterId).OfType<int>().ToHashSet();
        if (semesters.Count > 0 && semesters.SetEquals(await plans.GetRegistrationOverAsync(
            semesters, clock.GetUtcNow().UtcDateTime, cancellationToken)))
        {
            return PlanErrors.RegistrationClosed;
        }

        var steps = request.Steps();
        var student = (await students.GetByIdAsync(stored.StudentId, cancellationToken))!;
        var others = await plans.GetActiveChangesAsync(
            stored.StudentId, stored.ImprovementPlanId, cancellationToken);
        var limits = await checker.CheckAsync(student, steps, stored.Steps(), others, cancellationToken);
        if (!limits.IsSuccess)
        {
            return limits.Error!;
        }

        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            await store.LockStudentAsync(stored.StudentId, token);
            var plan = (await plans.GetForUpdateAsync(stored.ImprovementPlanId, token))!;
            if (plan.Status != ImprovementPlanStatus.Active)
            {
                error = PlanErrors.Closed;
                return;
            }

            // Somebody saved this plan or another one while the steps were checked.
            if (!plan.Steps().SequenceEqual(stored.Steps()) || !others.SequenceEqual(
                await plans.GetActiveChangesAsync(stored.StudentId, stored.ImprovementPlanId, token)))
            {
                error = Error.Conflict();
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

internal sealed class CloseImprovementPlanHandler(OutcomeWriter writer, TimeProvider clock)
    : ICommandHandler<CloseImprovementPlan, ImprovementPlanView>
{
    public Task<Result<ImprovementPlanView>> HandleAsync(
        CloseImprovementPlan request, CancellationToken cancellationToken) =>
        writer.WriteAsync(request.ImprovementPlanId, mustBeActive: true, plan =>
        {
            var now = clock.GetUtcNow().UtcDateTime;
            if (request.Status == ImprovementPlanStatus.Completed)
            {
                plan.Complete(request.OutcomeNote!, now);
            }
            else
            {
                plan.Cancel(request.OutcomeNote!, now);
            }
        }, cancellationToken);
}

internal sealed class CorrectPlanOutcomeHandler(OutcomeWriter writer)
    : ICommandHandler<CorrectPlanOutcome, ImprovementPlanView>
{
    public Task<Result<ImprovementPlanView>> HandleAsync(
        CorrectPlanOutcome request, CancellationToken cancellationToken) =>
        writer.WriteAsync(request.ImprovementPlanId, mustBeActive: false,
            plan => plan.CorrectOutcome(request.Status!.Value, request.OutcomeNote!), cancellationToken);
}

/// <summary>Writes the outcome of a plan, at the closing or later, with the audit entry and the notification.</summary>
internal sealed class OutcomeWriter(
    PlanAccess access, IImprovementPlanRepository plans, PlanJournal journal, IUnitOfWork unitOfWork)
{
    public async Task<Result<ImprovementPlanView>> WriteAsync(
        int planId, bool mustBeActive, Action<ImprovementPlan> write, CancellationToken cancellationToken)
    {
        Error? error = null;
        await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var plan = await plans.GetForUpdateAsync(planId, token);
            if (plan is null || await access.AsAdvisorAsync(plan.StudentId, token) is not { } sides)
            {
                error = Error.NotFound();
                return;
            }

            if (plan.Status == ImprovementPlanStatus.Active != mustBeActive)
            {
                error = mustBeActive ? PlanErrors.Closed : PlanErrors.StillActive;
                return;
            }

            var before = PlanJournal.Snapshot(plan);
            write(plan);
            if (PlanJournal.Snapshot(plan) == before)
            {
                return;
            }

            await (mustBeActive
                ? journal.ClosedAsync(plan, sides.StudentUserId, before, token)
                : journal.CorrectedAsync(plan, sides.StudentUserId, before, token));
            await unitOfWork.SaveChangesAsync(token);
        }, cancellationToken);
        return error is null ? (await plans.FindAsync(planId, cancellationToken))! : error;
    }
}
