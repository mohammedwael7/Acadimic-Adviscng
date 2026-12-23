using System.Linq.Expressions;
using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class CatalogRepository(AppDbContext context) : ICatalogRepository
{
    private static readonly Expression<Func<Course, CourseItem>> ToCourseItem = c => new CourseItem(
        c.CourseId, c.CourseCode, c.TitleAr, c.TitleEn, c.CreditHours, c.CourseLevel,
        c.Department == null
            ? null
            : new ReferenceItem(c.Department.DepartmentId, c.Department.Code, c.Department.NameAr, c.Department.NameEn));

    public async Task<IReadOnlyList<ReferenceItem>> GetDepartmentsAsync(CancellationToken cancellationToken = default) =>
        await context.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentId)
            .Select(d => new ReferenceItem(d.DepartmentId, d.Code, d.NameAr, d.NameEn))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ReferenceItem>> GetDivisionsAsync(CancellationToken cancellationToken = default) =>
        await context.Divisions.Where(d => d.IsActive).OrderBy(d => d.DivisionId)
            .Select(d => new ReferenceItem(d.DivisionId, d.Code, d.NameAr, d.NameEn))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ProgramItem>> GetProgramsAsync(
        int? divisionId, CancellationToken cancellationToken = default) =>
        await context.Programs
            .Where(p => p.IsActive && (divisionId == null || p.Divisions.Any(d => d.DivisionId == divisionId)))
            .OrderBy(p => p.ProgramId)
            .Select(p => new ProgramItem(p.ProgramId, p.Code, p.NameAr, p.NameEn, p.ProgramType, new ReferenceItem(
                p.Department.DepartmentId, p.Department.Code, p.Department.NameAr, p.Department.NameEn)))
            .ToListAsync(cancellationToken);

    public async Task<Paged<CourseItem>> SearchCoursesAsync(
        SearchCourses search, CancellationToken cancellationToken = default)
    {
        var courses = context.Courses.Where(c => c.IsActive
            && (search.Level == null || c.CourseLevel == search.Level)
            && (search.DepartmentId == null || c.DepartmentId == search.DepartmentId));
        if (!string.IsNullOrWhiteSpace(search.Search))
        {
            var text = search.Search.Trim();
            var code = text.Replace(" ", "");
            courses = courses.Where(c => c.CourseCode.Replace(" ", "").Contains(code)
                || c.TitleAr.Contains(text) || c.TitleEn!.Contains(text));
        }

        var items = await courses.OrderBy(c => c.CourseCode).ThenBy(c => c.CourseId)
            .Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(ToCourseItem).ToListAsync(cancellationToken);
        return new(items, search.Page, search.PageSize, await courses.CountAsync(cancellationToken));
    }

    public async Task<CourseDetails?> GetCourseAsync(
        int courseId, int? studentId, CancellationToken cancellationToken = default)
    {
        var course = await context.Courses.AsNoTracking().Include(c => c.Department)
            .Include(c => c.Prerequisites.Where(p => p.IsActive)).ThenInclude(p => p.PrerequisiteCourse)
            .SingleOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);
        if (course is null)
        {
            return null;
        }

        var planned = studentId is null ? null : await PlannedAsync(courseId, studentId.Value, cancellationToken);
        var coordinator = course.CoordinatorAdvisorId is null
            ? null
            : await context.Advisors.Where(a => a.AdvisorId == course.CoordinatorAdvisorId)
                .Select(a => a.User.FullNameAr).SingleAsync(cancellationToken);
        return new(course.CourseId, course.CourseCode, course.TitleAr, course.TitleEn,
            planned?.CreditHours ?? course.CreditHours,
            course.LectureHours, course.PracticalHours, course.CourseLevel, course.CourseScope,
            course.Department is null ? null : ReferenceItem.From(course.Department), course.DescriptionAr,
            course.LearningOutcomes, coordinator, course.IsActive, planned?.StudyPlanId,
            planned is null ? Groups(course) : Groups(planned), planned?.UnknownPrerequisites);
    }

    /// <summary>The course in the student's plans. The program plan goes before the division plan.</summary>
    private async Task<StudyPlanCourse?> PlannedAsync(
        int courseId, int studentId, CancellationToken cancellationToken)
    {
        var planIds = (await CurrentPlans.OfAsync(context, [studentId], cancellationToken))[studentId].ToList();
        return await context.StudyPlanCourses.AsNoTracking()
            .Include(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .Where(c => c.CourseId == courseId && planIds.Contains(c.StudyPlanId))
            .OrderByDescending(c => context.StudyPlans.Any(
                p => p.StudyPlanId == c.StudyPlanId && p.ProgramId != null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OfferingItem>> GetOfferingsAsync(
        int semesterId, CancellationToken cancellationToken = default) =>
        await context.CourseOfferings.Where(o => o.SemesterId == semesterId && o.IsActive)
            .OrderBy(o => o.Course.CourseCode).ThenBy(o => o.CourseId)
            .Select(o => new OfferingItem(o.OfferingId, o.SemesterId,
                new CourseItem(o.Course.CourseId, o.Course.CourseCode, o.Course.TitleAr, o.Course.TitleEn,
                    o.Course.CreditHours, o.Course.CourseLevel,
                    o.Course.Department == null
                        ? null
                        : new ReferenceItem(o.Course.Department.DepartmentId, o.Course.Department.Code,
                            o.Course.Department.NameAr, o.Course.Department.NameEn)),
                o.Capacity, o.SummerOnlyForRetake, o.InstructorName))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudyPlanView>> GetStudyPlansAsync(
        IReadOnlyCollection<int> studyPlanIds, CancellationToken cancellationToken = default)
    {
        // One query per collection. A single one would multiply courses by groups by requirements.
        var plans = await context.StudyPlans.AsNoTracking().AsSplitQuery()
            .Include(p => p.Division).Include(p => p.Program)
            .Include(p => p.Requirements).ThenInclude(r => r.Category)
            .Include(p => p.ElectiveGroups)
            .Include(p => p.Courses).ThenInclude(c => c.Category)
            .Include(p => p.Courses).ThenInclude(c => c.Course)
            .Include(p => p.Courses).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .Where(p => studyPlanIds.Contains(p.StudyPlanId) && p.Status != StudyPlanStatus.Draft)
            .ToListAsync(cancellationToken);
        return [.. plans.Select(ToView)];
    }

    private static StudyPlanView ToView(StudyPlan plan) => new(
        plan.StudyPlanId, plan.PlanName, plan.VersionNo, plan.RegulationRef, plan.TotalRequiredCredits, plan.Status,
        plan.Division is null ? null : ReferenceItem.From(plan.Division),
        plan.Program is null ? null : ReferenceItem.From(plan.Program),
        [.. plan.Requirements.OrderBy(r => r.Category.DisplayOrder)
            .Select(r => new PlanRequirementView(r.Category.Code, r.Category.NameAr, r.MinCredits))],
        [.. plan.ElectiveGroups.OrderBy(g => g.ElectiveGroupId)
            .Select(g => new PlanGroupView(g.ElectiveGroupId, g.NameAr, g.RequiredCredits, g.RequiredCourses))],

        // Courses without a level come last.
        [.. plan.Courses.OrderBy(c => c.RecommendedLevel ?? byte.MaxValue).ThenBy(c => c.RecommendedTerm)
            .ThenBy(c => c.Course.CourseCode, StringComparer.Ordinal).ThenBy(c => c.CourseId)
            .Select(c => new PlanCourseView(c.CourseId, c.Course.CourseCode, c.Course.TitleAr, c.Course.TitleEn,
                c.CreditHours, c.Category.Code, c.RecommendedLevel, c.RecommendedTerm, c.IsRequired,
                c.ElectiveGroupId, Groups(c), c.UnknownPrerequisites))]);

    private static PrerequisiteGroup[] Groups(StudyPlanCourse course) =>
    [
        .. course.Prerequisites.GroupBy(p => p.GroupNo).OrderBy(g => g.Key)
            .Select(g => new PrerequisiteGroup([.. Ordered(g.Select(p => p.PrerequisiteCourse)).Select(CourseLink.From)])),
    ];

    /// <summary>The department's table knows no alternatives.</summary>
    private static PrerequisiteGroup[] Groups(Course course) =>
    [
        .. Ordered(course.Prerequisites.Select(p => p.PrerequisiteCourse).DistinctBy(c => c.CourseId))
            .Select(c => new PrerequisiteGroup([CourseLink.From(c)])),
    ];

    private static IEnumerable<Course> Ordered(IEnumerable<Course> courses) =>
        courses.OrderBy(c => c.CourseCode, StringComparer.Ordinal).ThenBy(c => c.CourseId);
}
