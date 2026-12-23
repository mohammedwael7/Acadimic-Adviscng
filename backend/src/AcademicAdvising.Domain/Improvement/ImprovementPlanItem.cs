using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Improvement;

public enum ImprovementAction
{
    RepeatCourse,
    PrioritizePrereq,
    SummerCourse,
    AdjustLoad,
    OptionalMeeting,
    Other,
}

public enum PlanChange
{
    Added,
    Removed,
}

/// <summary>A step of an improvement plan. Created through <see cref="ImprovementPlan"/>.</summary>
public sealed class ImprovementPlanItem
{
    private ImprovementPlanItem() { }

    internal ImprovementPlanItem(
        ImprovementAction action, string reasonText, int? courseId, int? targetSemesterId, PlanChange? change)
    {
        ActionType = action;
        ReasonText = Guard.Required(reasonText, 300, nameof(ReasonText));
        CourseId = courseId;
        TargetSemesterId = targetSemesterId;
        ChangeType = change;
    }

    public int PlanItemId { get; private set; }
    public int ImprovementPlanId { get; private set; }
    public ImprovementAction ActionType { get; private set; }
    public int? CourseId { get; private set; }
    public int? TargetSemesterId { get; private set; }
    public string ReasonText { get; private set; } = null!;

    /// <summary>The difference from the system's plan. Null for a step that changes no course.</summary>
    public PlanChange? ChangeType { get; private set; }

    public Course? Course { get; private set; }
}
