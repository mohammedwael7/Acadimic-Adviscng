using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Recommendations;

public enum RecommendationSetStatus
{
    Active,
    Superseded,
    Cancelled,
}

/// <summary>The system's suggested courses for a student in a semester. Advisors do not create sets (DEC-19).</summary>
public sealed class CourseRecommendationSet
{
    private readonly List<CourseRecommendationItem> _items = [];

    private CourseRecommendationSet() { }

    /// <param name="studentId">The student.</param>
    /// <param name="semesterId">The semester the courses are for.</param>
    /// <param name="now">The time of generation, in UTC.</param>
    /// <param name="createdByUserId">Who asked for it. Null means the system.</param>
    public CourseRecommendationSet(int studentId, int semesterId, DateTime now, int? createdByUserId = null)
    {
        StudentId = studentId;
        SemesterId = semesterId;
        GeneratedAt = Guard.Utc(now, nameof(now));
        CreatedByUserId = createdByUserId;
    }

    public int SetId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public int? CreatedByUserId { get; private set; }
    public RecommendationSetStatus Status { get; private set; }
    public DateTime GeneratedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public IReadOnlyCollection<CourseRecommendationItem> Items => _items;

    public CourseRecommendationItem AddItem(
        int courseId, RecommendationKind kind, byte priority, string reasonCode, string? reasonText = null)
    {
        Guard.State(Status == RecommendationSetStatus.Active, Status, "add a recommended course");
        Guard.That(_items.All(i => i.CourseId != courseId), "DUPLICATE", "The course is already recommended.");
        var item = new CourseRecommendationItem(courseId, kind, priority, reasonCode, reasonText);
        _items.Add(item);
        return item;
    }

    /// <summary>A newer set replaces this one (BR-REC-05).</summary>
    public void Supersede() => Leave(RecommendationSetStatus.Superseded);

    public void Cancel() => Leave(RecommendationSetStatus.Cancelled);

    private void Leave(RecommendationSetStatus next)
    {
        Guard.State(Status == RecommendationSetStatus.Active, Status, "replace the recommendations");
        Status = next;
    }
}
