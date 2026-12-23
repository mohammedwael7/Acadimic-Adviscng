using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.People;

/// <summary>History of a student's plans: the division plan, then the program plan.</summary>
public sealed class StudentStudyPlan
{
    private StudentStudyPlan() { }

    public StudentStudyPlan(int studentId, int studyPlanId, DateOnly effectiveFrom)
    {
        StudentId = studentId;
        StudyPlanId = studyPlanId;
        EffectiveFrom = effectiveFrom;
    }

    public int StudentStudyPlanId { get; private set; }
    public int StudentId { get; private set; }
    public int StudyPlanId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    /// <summary>Null means the current plan.</summary>
    public DateOnly? EffectiveTo { get; private set; }

    public Student Student { get; private set; } = null!;
    public StudyPlan StudyPlan { get; private set; } = null!;

    public void End(DateOnly date)
    {
        Guard.That(EffectiveTo is null, Guard.InvalidState, "The plan assignment has already ended.");
        Guard.That(date >= EffectiveFrom, Guard.InvalidValue, "The end date is before the start date.");
        EffectiveTo = date;
    }
}
