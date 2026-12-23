using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Curriculum;

/// <summary>A choice inside a plan, such as "two courses out of six". Created through <see cref="StudyPlan"/>.</summary>
public sealed class PlanElectiveGroup
{
    private PlanElectiveGroup() { }

    internal PlanElectiveGroup(string nameAr, byte requiredCredits, byte? requiredCourses)
    {
        NameAr = Guard.Required(nameAr, 150, nameof(NameAr));
        RequiredCredits = Guard.InRange<byte>(requiredCredits, 1, byte.MaxValue, nameof(RequiredCredits));
        RequiredCourses = requiredCourses;
    }

    public int ElectiveGroupId { get; private set; }
    public int StudyPlanId { get; private set; }
    public string NameAr { get; private set; } = null!;
    public byte RequiredCredits { get; private set; }
    public byte? RequiredCourses { get; private set; }
}
