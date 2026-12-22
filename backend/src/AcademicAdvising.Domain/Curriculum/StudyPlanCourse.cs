using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Curriculum;

/// <summary>A course in a plan. Created through <see cref="StudyPlan"/>.</summary>
public sealed class StudyPlanCourse
{
    private StudyPlanCourse() { }

    internal StudyPlanCourse(int courseId, int categoryId, PlanElectiveGroup? electiveGroup, byte? level, byte? term)
    {
        CourseId = courseId;
        CategoryId = categoryId;
        IsRequired = electiveGroup is null;
        ElectiveGroup = electiveGroup;
        RecommendedLevel = level is null ? null : Guard.InRange<byte>(level.Value, 1, 4, nameof(RecommendedLevel));
        RecommendedTerm = term is null ? null : Guard.InRange<byte>(term.Value, 1, 2, nameof(RecommendedTerm));
    }

    public int StudyPlanId { get; private set; }
    public int CourseId { get; private set; }
    public int CategoryId { get; private set; }
    public bool IsRequired { get; private set; }
    public int? ElectiveGroupId { get; private set; }
    public byte? RecommendedLevel { get; private set; }
    public byte? RecommendedTerm { get; private set; }

    public Course Course { get; private set; } = null!;
    public RequirementCategory Category { get; private set; } = null!;
    public PlanElectiveGroup? ElectiveGroup { get; private set; }
}
