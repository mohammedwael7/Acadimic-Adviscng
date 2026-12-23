using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Curriculum;

/// <summary>A course in a plan. Created through <see cref="StudyPlan"/>.</summary>
public sealed class StudyPlanCourse
{
    private readonly List<StudyPlanCoursePrerequisite> _prerequisites = [];

    private StudyPlanCourse() { }

    internal StudyPlanCourse(
        int courseId, int categoryId, PlanElectiveGroup? electiveGroup, byte creditHours, byte? level, byte? term)
    {
        CourseId = courseId;
        CategoryId = categoryId;
        CreditHours = creditHours;
        IsRequired = electiveGroup is null;
        ElectiveGroup = electiveGroup;
        RecommendedLevel = level is null ? null : Guard.InRange<byte>(level.Value, 1, 4, nameof(RecommendedLevel));
        RecommendedTerm = term is null ? null : Guard.InRange<byte>(term.Value, 1, 2, nameof(RecommendedTerm));
    }

    public int StudyPlanId { get; private set; }
    public int CourseId { get; private set; }
    public int CategoryId { get; private set; }

    /// <summary>The hours in this plan. The regulations give some courses other hours in other plans.</summary>
    public byte CreditHours { get; private set; }

    public bool IsRequired { get; private set; }
    public int? ElectiveGroupId { get; private set; }
    public byte? RecommendedLevel { get; private set; }
    public byte? RecommendedTerm { get; private set; }

    /// <summary>
    /// Prerequisite codes that the regulations print but never define, as they are printed. The faculty has to
    /// say what they mean, so they are shown and cannot be checked.
    /// </summary>
    public string? UnknownPrerequisites { get; private set; }

    public Course Course { get; private set; } = null!;
    public RequirementCategory Category { get; private set; } = null!;
    public PlanElectiveGroup? ElectiveGroup { get; private set; }
    public IReadOnlyCollection<StudyPlanCoursePrerequisite> Prerequisites => _prerequisites;

    /// <summary>
    /// The passed courses contain one course of every prerequisite group. It says nothing about
    /// <see cref="UnknownPrerequisites"/>.
    /// </summary>
    public bool HasPrerequisitesIn(IReadOnlySet<int> passedCourseIds) =>
        _prerequisites.GroupBy(p => p.GroupNo)
            .All(oneOf => oneOf.Any(p => passedCourseIds.Contains(p.PrerequisiteCourseId)));

    internal void AddPrerequisite(IReadOnlyCollection<int> oneOf)
    {
        Guard.That(!oneOf.Contains(CourseId), "SELF_PREREQUISITE", "A course cannot require itself.");
        Guard.That(oneOf.Count > 0 && oneOf.Distinct().Count() == oneOf.Count, Guard.InvalidValue,
            "A prerequisite needs one or more different courses.");
        var groupNo = (byte)(_prerequisites.Select(p => (int)p.GroupNo).DefaultIfEmpty().Max() + 1);
        _prerequisites.AddRange(oneOf.Select(id => new StudyPlanCoursePrerequisite(groupNo, id)));
    }

    internal void NoteUnknownPrerequisites(string codes) =>
        UnknownPrerequisites = Guard.Required(codes, 100, nameof(UnknownPrerequisites));
}
