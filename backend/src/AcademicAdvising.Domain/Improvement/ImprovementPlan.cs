using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Improvement;

public enum ImprovementPlanStatus
{
    Active,
    Completed,
    Cancelled,
}

/// <summary>
/// A plan the advisor writes for a struggling student (DEC-20, DEC-23). The system never creates one.
/// It is guidance: it registers nothing and blocks nothing (BR-IMP-05).
/// </summary>
public sealed class ImprovementPlan : IAuditable
{
    private readonly List<ImprovementPlanItem> _items = [];

    private ImprovementPlan() { }

    public ImprovementPlan(
        int studentId, int advisorId, string goals, DateOnly startDate, int? warningId = null, long? riskId = null,
        string? rationale = null, DateOnly? targetDate = null)
    {
        Guard.That(warningId is not null || riskId is not null, "PLAN_NEEDS_CAUSE",
            "An improvement plan must be linked to a risk or a warning.");
        StudentId = studentId;
        AdvisorId = advisorId;
        WarningId = warningId;
        RiskId = riskId;
        SetContent(goals, rationale, startDate, targetDate);
    }

    public int ImprovementPlanId { get; private set; }
    public int StudentId { get; private set; }
    public int? WarningId { get; private set; }
    public long? RiskId { get; private set; }
    public string? Rationale { get; private set; }
    public int AdvisorId { get; private set; }
    public string Goals { get; private set; } = null!;
    public ImprovementPlanStatus Status { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? TargetDate { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public string? OutcomeNote { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public Advisor Advisor { get; private set; } = null!;
    public IReadOnlyCollection<ImprovementPlanItem> Items => _items;

    /// <summary>Changes the text and the dates. The cause and the author stay as they were.</summary>
    public void Revise(string goals, string? rationale, DateOnly startDate, DateOnly? targetDate)
    {
        EnsureActive("edit the plan");
        SetContent(goals, rationale, startDate, targetDate);
    }

    /// <summary>Adds a step that does not change the term's courses.</summary>
    public ImprovementPlanItem AddStep(
        ImprovementAction action, string reasonText, int? courseId = null, int? targetSemesterId = null) =>
        Add(new ImprovementPlanItem(action, reasonText, courseId, targetSemesterId, null));

    /// <summary>
    /// Adds a step that adds or removes a course compared with the system's plan for that semester.
    /// </summary>
    /// <param name="action">The kind of step.</param>
    /// <param name="reasonText">Why, as the student sees it.</param>
    /// <param name="courseId">The course.</param>
    /// <param name="targetSemesterId">The semester whose plan changes.</param>
    /// <param name="change">Added or removed.</param>
    /// <param name="maxPerChange">
    /// The IMPROVEMENT_PLAN_MAX_COURSES rule. It limits additions and removals separately, so a swap counts once
    /// (BR-IMP-06).
    /// </param>
    public ImprovementPlanItem AddCourseChange(
        ImprovementAction action, string reasonText, int courseId, int targetSemesterId, PlanChange change,
        int maxPerChange)
    {
        Guard.That(_items.All(i => i.ChangeType is null || i.CourseId != courseId
                || i.TargetSemesterId != targetSemesterId),
            "DUPLICATE_CHANGE", "The plan already changes this course in this semester.");
        var used = _items.Count(i => i.ChangeType == change && i.TargetSemesterId == targetSemesterId);
        Guard.That(used < maxPerChange, "PLAN_CHANGE_LIMIT",
            $"The plan can have at most {maxPerChange} courses {change} in a semester.");
        return Add(new ImprovementPlanItem(action, reasonText, courseId, targetSemesterId, change));
    }

    public void RemoveItem(ImprovementPlanItem item)
    {
        EnsureActive("edit the plan");
        Guard.That(_items.Remove(item), "ITEM_NOT_FOUND", "The step is not in the plan.");
    }

    public void Complete(string outcomeNote, DateTime now) =>
        Close(ImprovementPlanStatus.Completed, outcomeNote, now);

    public void Cancel(string outcomeNote, DateTime now) =>
        Close(ImprovementPlanStatus.Cancelled, outcomeNote, now);

    /// <summary>Corrects what was written at the closing. The closing time stays, and the plan does not open again.</summary>
    public void CorrectOutcome(ImprovementPlanStatus status, string outcomeNote)
    {
        Guard.State(Status != ImprovementPlanStatus.Active, Status, "correct the outcome");
        Guard.That(status != ImprovementPlanStatus.Active, Guard.InvalidValue, "A closed plan does not open again.");
        OutcomeNote = Guard.Required(outcomeNote, 1000, nameof(OutcomeNote));
        Status = status;
    }

    private void SetContent(string goals, string? rationale, DateOnly startDate, DateOnly? targetDate)
    {
        Guard.That(targetDate is null || targetDate >= startDate, Guard.InvalidValue,
            "The target date is before the start date.");
        Goals = Guard.Required(goals, int.MaxValue, nameof(Goals));
        Rationale = Guard.Optional(rationale, 1000, nameof(Rationale));
        StartDate = startDate;
        TargetDate = targetDate;
    }

    private ImprovementPlanItem Add(ImprovementPlanItem item)
    {
        EnsureActive("edit the plan");
        _items.Add(item);
        return item;
    }

    private void Close(ImprovementPlanStatus status, string outcomeNote, DateTime now)
    {
        EnsureActive("close the plan");
        OutcomeNote = Guard.Required(outcomeNote, 1000, nameof(OutcomeNote));
        ClosedAt = Guard.Utc(now, nameof(now));
        Status = status;
    }

    private void EnsureActive(string action) => Guard.State(Status == ImprovementPlanStatus.Active, Status, action);
}
