using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Recommendations;

public enum RecommendationKind
{
    Mandatory,
    Elective,
    Retake,
    Prerequisite,
    Summer,
    Improvement,
}

/// <summary>A recommended course. Created through <see cref="CourseRecommendationSet"/>.</summary>
public sealed class CourseRecommendationItem
{
    private CourseRecommendationItem() { }

    internal CourseRecommendationItem(
        int courseId, RecommendationKind kind, byte priority, string reasonCode, string? reasonText)
    {
        CourseId = courseId;
        Kind = kind;
        Priority = Guard.InRange<byte>(priority, 1, byte.MaxValue, nameof(Priority));
        ReasonCode = Guard.Required(reasonCode, 30, nameof(ReasonCode));
        ReasonText = Guard.Optional(reasonText, 300, nameof(ReasonText));
    }

    public int RecItemId { get; private set; }
    public int SetId { get; private set; }
    public int CourseId { get; private set; }
    public RecommendationKind Kind { get; private set; }

    /// <summary>1 is the highest priority.</summary>
    public byte Priority { get; private set; }

    public string ReasonCode { get; private set; } = null!;
    public string? ReasonText { get; private set; }

    public Course Course { get; private set; } = null!;
}
