using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.Curriculum;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class CurriculumRepository(AppDbContext context) : ICurriculumRepository
{
    public async Task<CurriculumMap> GetForStudentAsync(int studentId, CancellationToken cancellationToken = default)
    {
        // Streaming ends the division plan and starts the program plan, but Level 1 still has to be completed.
        // So the latest plan of each kind counts, whether or not it has ended.
        var assigned = await context.StudentStudyPlans.AsNoTracking()
            .Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.EffectiveFrom).ThenByDescending(p => p.StudentStudyPlanId)
            .Select(p => new { p.StudyPlanId, IsProgramPlan = p.StudyPlan.ProgramId != null })
            .ToListAsync(cancellationToken);
        var planIds = assigned.DistinctBy(p => p.IsProgramPlan).Select(p => p.StudyPlanId).ToList();

        var courses = await context.StudyPlanCourses.AsNoTracking()
            .Where(c => planIds.Contains(c.StudyPlanId))
            .Select(c => new CurriculumCourse(
                c.CourseId, c.RecommendedLevel, c.Course.CreditHours, c.Category.Code, c.ElectiveGroupId))
            .ToListAsync(cancellationToken);
        var groups = await context.PlanElectiveGroups.AsNoTracking()
            .Where(g => planIds.Contains(g.StudyPlanId))
            .Select(g => new CurriculumGroup(g.ElectiveGroupId, g.RequiredCredits, g.RequiredCourses))
            .ToListAsync(cancellationToken);
        var requirements = await context.GraduationRequirements.AsNoTracking()
            .Where(r => planIds.Contains(r.StudyPlanId))
            .Select(r => new { r.Category.Code, r.MinCredits })
            .ToListAsync(cancellationToken);
        return new(courses, groups,
            requirements.GroupBy(r => r.Code).ToDictionary(g => g.Key, g => g.Sum(r => r.MinCredits)));
    }
}
