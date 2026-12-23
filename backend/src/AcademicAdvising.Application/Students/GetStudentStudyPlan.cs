using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;

namespace AcademicAdvising.Application.Students;

/// <param name="Student">A student id, or "me".</param>
public sealed record GetStudentStudyPlan(string Student);

/// <param name="Plans">The division plan, then the program plan once there is one. Empty when none is assigned.</param>
public sealed record StudentStudyPlans(IReadOnlyList<StudentPlanView> Plans);

/// <param name="StudyPlanId">The version the student started with (Art. 29).</param>
/// <param name="Name">The name of the plan.</param>
/// <param name="VersionNo">Its version.</param>
/// <param name="TotalCredits">The hours of this plan.</param>
/// <param name="IsCurrent">False for the division plan after streaming. Its courses still count.</param>
/// <param name="Division">Set for a division plan.</param>
/// <param name="Program">Set for a program plan.</param>
/// <param name="Requirements">The minimum hours of each category.</param>
/// <param name="ElectiveGroups">The choices inside the plan.</param>
/// <param name="Courses">Ordered by level and term.</param>
public sealed record StudentPlanView(
    int StudyPlanId, string Name, short VersionNo, short TotalCredits, bool IsCurrent, ReferenceItem? Division,
    ReferenceItem? Program, IReadOnlyList<PlanRequirementView> Requirements,
    IReadOnlyList<PlanGroupView> ElectiveGroups, IReadOnlyList<StudentPlanCourse> Courses);

/// <summary>A course of the plan with the state it has for this student (FR-PLAN-03).</summary>
public sealed record StudentPlanCourse(
    int CourseId, string CourseCode, string TitleAr, string? TitleEn, byte CreditHours, string Category, byte? Level,
    byte? Term, bool IsRequired, int? ElectiveGroupId, CourseStatus Status,
    IReadOnlyList<PrerequisiteGroup> Prerequisites, string? UnknownPrerequisites);

internal sealed class GetStudentStudyPlanHandler(
    IStudentScope scope, IStudentFileRepository files, ICatalogRepository catalog, StudentRecordReader records)
    : IQueryHandler<GetStudentStudyPlan, StudentStudyPlans>
{
    public async Task<Result<StudentStudyPlans>> HandleAsync(
        GetStudentStudyPlan request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        var student = await files.GetStudentAsync(allowed.Value, cancellationToken);
        var assigned = await files.GetPlansAsync(student.StudentId, cancellationToken);
        var plans = (await catalog.GetStudyPlansAsync([.. assigned.Select(p => p.StudyPlanId)], cancellationToken))
            .ToDictionary(p => p.StudyPlanId);
        var statuses = (await records.ReadAsync(student, cancellationToken)).CourseStatuses;
        return new StudentStudyPlans([.. assigned.Where(p => plans.ContainsKey(p.StudyPlanId))
            .Select(p => ToView(plans[p.StudyPlanId], p.IsCurrent, statuses))]);
    }

    private static StudentPlanView ToView(
        StudyPlanView plan, bool isCurrent, IReadOnlyDictionary<int, CourseStatus> statuses) => new(
        plan.StudyPlanId, plan.Name, plan.VersionNo, plan.TotalCredits, isCurrent, plan.Division, plan.Program,
        plan.Requirements, plan.ElectiveGroups,
        [.. plan.Courses.Select(c => new StudentPlanCourse(
            c.CourseId, c.CourseCode, c.TitleAr, c.TitleEn, c.CreditHours, c.Category, c.Level, c.Term, c.IsRequired,
            c.ElectiveGroupId, statuses.GetValueOrDefault(c.CourseId, CourseStatus.Remaining), c.Prerequisites,
            c.UnknownPrerequisites))]);
}
