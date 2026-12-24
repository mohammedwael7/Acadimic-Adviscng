using System.Linq.Expressions;
using AcademicAdvising.Application.ImprovementPlans;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Risk;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class ImprovementPlanRepository(AppDbContext context) : IImprovementPlanRepository
{
    public async Task<IReadOnlyList<ImprovementPlanView>> ListAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await ReadAsync(p => p.StudentId == studentId, cancellationToken);

    public async Task<ImprovementPlanView?> FindAsync(int planId, CancellationToken cancellationToken = default) =>
        (await ReadAsync(p => p.ImprovementPlanId == planId, cancellationToken)).SingleOrDefault();

    public async Task<ImprovementPlan?> GetForUpdateAsync(int planId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a row needs a transaction.");
        }

        // The lock comes first and the values second, so nothing changes between reading and saving.
        await context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM [ImprovementPlans] WITH (UPDLOCK, ROWLOCK) WHERE [ImprovementPlanId] = {planId}",
            cancellationToken);
        return await context.ImprovementPlans.Include(p => p.Items)
            .SingleOrDefaultAsync(p => p.ImprovementPlanId == planId, cancellationToken);
    }

    public Task<bool> HasActiveAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.ImprovementPlans.AnyAsync(
            p => p.StudentId == studentId && p.Status == ImprovementPlanStatus.Active, cancellationToken);

    public Task<bool> IsOpenRiskAsync(long riskId, int studentId, CancellationToken cancellationToken = default) =>
        context.AcademicRisks.AnyAsync(
            r => r.RiskId == riskId && r.StudentId == studentId && r.Status != RiskStatus.Resolved, cancellationToken);

    public void Add(ImprovementPlan plan) => context.ImprovementPlans.Add(plan);

    public void Add(AuditLog entry) => context.AuditLogs.Add(entry);

    private async Task<List<ImprovementPlanView>> ReadAsync(
        Expression<Func<ImprovementPlan, bool>> filter, CancellationToken cancellationToken) =>
        await context.ImprovementPlans.Where(filter)
            .OrderBy(p => p.Status == ImprovementPlanStatus.Active ? 0 : 1).ThenByDescending(p => p.ImprovementPlanId)
            .Select(p => new ImprovementPlanView(
                p.ImprovementPlanId, p.StudentId, p.AdvisorId, p.Advisor.User.FullNameAr, p.Status, p.RiskId, p.WarningId,
                p.Rationale, p.Goals, p.StartDate, p.TargetDate, p.CreatedAt, p.UpdatedAt, p.ClosedAt, p.OutcomeNote,
                (from item in p.Items
                 join target in context.Semesters on item.TargetSemesterId equals target.SemesterId into targets
                 from semester in targets.DefaultIfEmpty()
                 orderby item.PlanItemId
                 select new PlanItemView(
                     item.PlanItemId, item.ActionType, item.CourseId, item.Course!.CourseCode, item.Course.TitleAr,
                     item.TargetSemesterId, semester!.AcademicYear, semester == null ? null : semester.Term,
                     item.ReasonText, item.ChangeType)).ToList()))
            .ToListAsync(cancellationToken);
}
