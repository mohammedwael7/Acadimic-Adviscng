using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal static class CurrentPlans
{
    /// <summary>
    /// The plans that count for each student. Streaming ends the division plan and starts the program plan, but
    /// Level 1 still has to be completed, so the latest plan of each kind counts, whether or not it has ended.
    /// </summary>
    public static async Task<ILookup<int, int>> OfAsync(
        AppDbContext context, IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken)
    {
        var assigned = await context.StudentStudyPlans.AsNoTracking()
            .Where(p => studentIds.Contains(p.StudentId))
            .OrderByDescending(p => p.EffectiveFrom).ThenByDescending(p => p.StudentStudyPlanId)
            .Select(p => new { p.StudentId, p.StudyPlanId, IsProgramPlan = p.StudyPlan.ProgramId != null })
            .ToListAsync(cancellationToken);
        return assigned.DistinctBy(p => (p.StudentId, p.IsProgramPlan)).ToLookup(p => p.StudentId, p => p.StudyPlanId);
    }
}
