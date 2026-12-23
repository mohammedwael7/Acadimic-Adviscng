using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Application.Catalog;

/// <summary>A department, a division or a program, wherever only its name is needed.</summary>
public sealed record ReferenceItem(int Id, string Code, string NameAr, string? NameEn)
{
    public static ReferenceItem From(Department department) =>
        new(department.DepartmentId, department.Code, department.NameAr, department.NameEn);

    public static ReferenceItem From(Division division) =>
        new(division.DivisionId, division.Code, division.NameAr, division.NameEn);

    public static ReferenceItem From(AcademicProgram program) =>
        new(program.ProgramId, program.Code, program.NameAr, program.NameEn);
}

public sealed record ProgramItem(
    int Id, string Code, string NameAr, string? NameEn, ProgramType Type, ReferenceItem Department);

/// <param name="CourseId">The course.</param>
/// <param name="CourseCode">The code of Art. 24.</param>
/// <param name="TitleAr">The Arabic title.</param>
/// <param name="TitleEn">The English title, if it is known.</param>
/// <param name="CreditHours">The hours in the table of its department. A plan can give it other hours.</param>
/// <param name="Level">The level of the course.</param>
/// <param name="Department">Null for a university requirement.</param>
public sealed record CourseItem(
    int CourseId, string CourseCode, string TitleAr, string? TitleEn, byte CreditHours, byte Level,
    ReferenceItem? Department);

/// <summary>A course that another one requires. Link by the id: two courses can share one code.</summary>
public sealed record CourseLink(int CourseId, string CourseCode, string TitleAr)
{
    public static CourseLink From(Course course) => new(course.CourseId, course.CourseCode, course.TitleAr);
}

/// <summary>One of these courses is enough. A course needs every one of its groups.</summary>
public sealed record PrerequisiteGroup(IReadOnlyList<CourseLink> OneOf);

/// <summary>
/// The course page. The regulations give a course other hours and prerequisites in other plans, so they come from
/// the student's plan when it has the course.
/// </summary>
/// <param name="CourseId">The course.</param>
/// <param name="CourseCode">The code of Art. 24.</param>
/// <param name="TitleAr">The Arabic title.</param>
/// <param name="TitleEn">The English title, if it is known.</param>
/// <param name="CreditHours">The hours in the plan.</param>
/// <param name="LectureHours">For display.</param>
/// <param name="PracticalHours">For display.</param>
/// <param name="Level">The level of the course.</param>
/// <param name="Scope">Who requires it.</param>
/// <param name="Department">Null for a university requirement.</param>
/// <param name="DescriptionAr">For display.</param>
/// <param name="LearningOutcomes">For display.</param>
/// <param name="CoordinatorName">For display.</param>
/// <param name="IsActive">False for a course that is no longer taught.</param>
/// <param name="StudyPlanId">
/// The plan that the hours and prerequisites come from. Null means that they are those of the department's table,
/// where a missing prerequisite does not mean that the course has none.
/// </param>
/// <param name="Prerequisites">Every group is needed.</param>
/// <param name="UnknownPrerequisites">Codes that the regulations print but never define. Nobody can check them.</param>
public sealed record CourseDetails(
    int CourseId, string CourseCode, string TitleAr, string? TitleEn, byte CreditHours, byte LectureHours,
    byte PracticalHours, byte Level, CourseScope Scope, ReferenceItem? Department, string? DescriptionAr,
    string? LearningOutcomes, string? CoordinatorName, bool IsActive, int? StudyPlanId,
    IReadOnlyList<PrerequisiteGroup> Prerequisites, string? UnknownPrerequisites);

/// <summary>The part of <see cref="CourseDetails"/> about prerequisites.</summary>
public sealed record CoursePrerequisites(
    int? StudyPlanId, IReadOnlyList<PrerequisiteGroup> Prerequisites, string? UnknownPrerequisites);

/// <param name="OfferingId">The offering.</param>
/// <param name="SemesterId">Its semester.</param>
/// <param name="Course">The course.</param>
/// <param name="Capacity">Null means no limit.</param>
/// <param name="SummerOnlyForRetake">Only for students who failed the course.</param>
/// <param name="InstructorName">For display.</param>
public sealed record OfferingItem(
    int OfferingId, int SemesterId, CourseItem Course, int? Capacity, bool SummerOnlyForRetake, string? InstructorName);

/// <summary>A version of a study plan with everything in it. It belongs to a division or to a program.</summary>
public sealed record StudyPlanView(
    int StudyPlanId, string Name, short VersionNo, string? RegulationRef, short TotalCredits, StudyPlanStatus Status,
    ReferenceItem? Division, ReferenceItem? Program, IReadOnlyList<PlanRequirementView> Requirements,
    IReadOnlyList<PlanGroupView> ElectiveGroups, IReadOnlyList<PlanCourseView> Courses);

public sealed record PlanRequirementView(string Category, string NameAr, short MinCredits);

public sealed record PlanGroupView(int ElectiveGroupId, string NameAr, byte RequiredCredits, byte? RequiredCourses);

/// <param name="CourseId">The course.</param>
/// <param name="CourseCode">The code of Art. 24.</param>
/// <param name="TitleAr">The Arabic title.</param>
/// <param name="TitleEn">The English title, if it is known.</param>
/// <param name="CreditHours">The hours in this plan.</param>
/// <param name="Category">The code of its requirement category.</param>
/// <param name="Level">Null for a university requirement, which can be taken at any level.</param>
/// <param name="Term">1 or 2, or null together with the level.</param>
/// <param name="IsRequired">False for a course of an elective group.</param>
/// <param name="ElectiveGroupId">Null for a required course.</param>
/// <param name="Prerequisites">Those of this plan. Every group is needed.</param>
/// <param name="UnknownPrerequisites">Codes that the regulations print but never define.</param>
public sealed record PlanCourseView(
    int CourseId, string CourseCode, string TitleAr, string? TitleEn, byte CreditHours, string Category, byte? Level,
    byte? Term, bool IsRequired, int? ElectiveGroupId, IReadOnlyList<PrerequisiteGroup> Prerequisites,
    string? UnknownPrerequisites);
