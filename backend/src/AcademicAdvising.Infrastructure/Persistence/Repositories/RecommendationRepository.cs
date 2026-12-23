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
        // The choice of CurriculumRepository: the latest plan of each kind, whether or not it has ended.
        var assigned = await context.StudentStudyPlans.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.EffectiveFrom).ThenByDescending(p => p.StudentStudyPlanId)
            .Select(p => new { p.StudyPlanId, IsProgramPlan = p.StudyPlan.ProgramId != null })
            .ToListAsync(cancellationToken);
        var planIds = assigned.DistinctBy(p => p.IsProgramPlan).Select(p => p.StudyPlanId).ToList();
        var terms = await context.StudyPlanCourses
            .Where(c => planIds.Contains(c.StudyPlanId) && c.RecommendedTerm != null)
            .Select(c => new { c.CourseId, Term = c.RecommendedTerm!.Value }).ToListAsync(cancellationToken);
        return terms.GroupBy(c => c.CourseId).ToDictionary(g => g.Key, g => g.Min(c => c.Term));
    }

    public async Task<KnownResults> GetKnownResultsAsync(
        int studentId, int? programId, Semester semester, CancellationToken cancellationToken = default)
    {
        var attempts = await context.Enrollments
            .Where(e => e.StudentId == studentId && e.Status != EnrollmentStatus.Dropped)
            .Select(e => new
            {
                e.CourseId,
                IsEarlier = e.Semester.StartDate < semester.StartDate,
                Passed = e.Grade == null ? (bool?)null : e.Grade.IsPassing,

                // A row for the student's own program says more than the row for every program, so it wins.
                IsPublished = context.GradePublications
                    .Where(p => p.SemesterId == e.SemesterId && p.ResultType == ResultType.Final
                        && (p.ProgramId == null || p.ProgramId == programId))
                    .OrderBy(p => p.ProgramId == null ? 1 : 0).Select(p => p.IsPublished).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var known = attempts.Where(a => a.IsPublished && a.Passed is not null).ToList();
        var passed = known.Where(a => a.Passed == true).Select(a => a.CourseId).ToHashSet();
        return new(
            passed, known.Where(a => a.Passed == false).Select(a => a.CourseId).ToHashSet(),
            attempts.Except(known).Where(a => a.IsEarlier && !passed.Contains(a.CourseId))
                .Select(a => a.CourseId).ToHashSet());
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
