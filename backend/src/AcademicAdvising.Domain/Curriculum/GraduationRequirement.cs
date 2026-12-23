using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Curriculum;

/// <summary>Minimum credits of one category in one plan (Art. 9). Created through <see cref="StudyPlan"/>.</summary>
public sealed class GraduationRequirement
{
    private GraduationRequirement() { }

    internal GraduationRequirement(int categoryId, short minCredits)
    {
        CategoryId = categoryId;
        MinCredits = Guard.InRange<short>(minCredits, 0, short.MaxValue, nameof(MinCredits));
    }

    public int StudyPlanId { get; private set; }
    public int CategoryId { get; private set; }
    public short MinCredits { get; private set; }

    public RequirementCategory Category { get; private set; } = null!;
}
