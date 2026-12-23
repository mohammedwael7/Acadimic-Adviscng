namespace AcademicAdvising.Domain.Curriculum;

/// <summary>
/// A prerequisite of a course in one plan. The regulations give the same course other prerequisites in other
/// plans. Rows with the same <see cref="GroupNo"/> are alternatives, and every group is needed.
/// </summary>
public sealed class StudyPlanCoursePrerequisite
{
    private StudyPlanCoursePrerequisite() { }

    internal StudyPlanCoursePrerequisite(byte groupNo, int prerequisiteCourseId)
    {
        GroupNo = groupNo;
        PrerequisiteCourseId = prerequisiteCourseId;
    }

    public int StudyPlanId { get; private set; }
    public int CourseId { get; private set; }
    public byte GroupNo { get; private set; }
    public int PrerequisiteCourseId { get; private set; }

    public Catalog.Course PrerequisiteCourse { get; private set; } = null!;
}
