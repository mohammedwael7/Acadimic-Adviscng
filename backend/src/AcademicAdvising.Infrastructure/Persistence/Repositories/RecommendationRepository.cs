using AcademicAdvising.Application.Recommendations;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Recommendations;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class RecommendationRepository(AppDbContext context) : IRecommendationRepository
{
    public Task<Semester?> GetNextSemesterAsync(CancellationToken cancellationToken = default) =>
        context.Semesters.AsNoTracking().Where(s => s.Status == SemesterStatus.Planned)
            .OrderBy(s => s.StartDate).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, byte>> GetCourseTermsAsync(
        int studentId, CancellationToken cancellationToken = default)
    {
        var planIds = (await CurrentPlans.OfAsync(context, [studentId], cancellationToken))[studentId].ToList();
        var terms = await context.StudyPlanCourses
            .Where(c => planIds.Contains(c.StudyPlanId) && c.RecommendedTerm != null)
            .Select(c => new { c.CourseId, Term = c.RecommendedTerm!.Value }).ToListAsync(cancellationToken);
        return terms.GroupBy(c => c.CourseId).ToDictionary(g => g.Key, g => g.Min(c => c.Term));
    }

    public Task<CourseRecommendationSet?> GetActiveAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        context.CourseRecommendationSets.Include(s => s.Items)
            .Where(s => s.StudentId == studentId && s.SemesterId == semesterId
                && s.Status == RecommendationSetStatus.Active)
            .OrderByDescending(s => s.GeneratedAt).ThenByDescending(s => s.SetId)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(CourseRecommendationSet set) => context.CourseRecommendationSets.Add(set);
}
