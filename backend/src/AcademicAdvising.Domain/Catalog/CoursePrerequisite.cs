using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Catalog;

/// <summary>
/// A prerequisite in the course's department table, with the semesters it applies to. It is catalog information:
/// what a student needs is in the plan, <see cref="Curriculum.StudyPlanCoursePrerequisite"/>.
/// </summary>
public sealed class CoursePrerequisite
{
    private CoursePrerequisite() { }

    public CoursePrerequisite(int courseId, int prerequisiteCourseId, int effectiveFromSemesterId)
    {
        Guard.That(courseId != prerequisiteCourseId, "SELF_PREREQUISITE", "A course cannot require itself.");
        CourseId = courseId;
        PrerequisiteCourseId = prerequisiteCourseId;
        EffectiveFromSemesterId = effectiveFromSemesterId;
    }

    public int PrerequisiteId { get; private set; }
    public int CourseId { get; private set; }
    public int PrerequisiteCourseId { get; private set; }
    public int EffectiveFromSemesterId { get; private set; }

    /// <summary>Null means still in force.</summary>
    public int? EffectiveToSemesterId { get; private set; }

    public bool IsActive { get; private set; } = true;

    public Course Course { get; private set; } = null!;
    public Course PrerequisiteCourse { get; private set; } = null!;

    public void End(int lastSemesterId)
    {
        Guard.That(EffectiveToSemesterId is null, Guard.InvalidState, "The prerequisite has already ended.");
        EffectiveToSemesterId = lastSemesterId;
        IsActive = false;
    }
}
