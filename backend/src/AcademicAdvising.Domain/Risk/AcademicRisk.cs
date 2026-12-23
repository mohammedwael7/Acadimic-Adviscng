using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Risk;

public enum RiskType
{
    LowCgpa,
    WarningStatus,
    RepeatedFailure,
    MissingPrereq,
    BehindPlan,
    LowMidterm,
    HighAbsence,
    DismissalRisk,
}

/// <summary>Declared from lowest to highest, because <see cref="AcademicRisk.Observe"/> compares them.</summary>
public enum RiskSeverity
{
    Low,
    Medium,
    High,
}

public enum RiskStatus
{
    New,
    Ongoing,
    Escalated,
    Resolved,
}

/// <summary>What one check found for one student.</summary>
public sealed record RiskFinding(
    RiskSeverity Severity,
    string ReasonText,
    string? RecommendedNextStep = null,
    string? MetricName = null,
    decimal? MetricValue = null);

/// <summary>
/// An academic risk: New, then Ongoing while it lasts, Escalated when it gets worse, and Resolved when it ends
/// (BR-RSK-01). Only one open risk exists per student, type and scope.
/// </summary>
public sealed class AcademicRisk
{
    private AcademicRisk() { }

    /// <param name="studentId">The student.</param>
    /// <param name="semesterId">The semester of the check.</param>
    /// <param name="riskType">The type of risk.</param>
    /// <param name="finding">What the check found.</param>
    /// <param name="run">The check that found it.</param>
    /// <param name="now">The time of the check, in UTC.</param>
    /// <param name="scopeKey">What the risk is about, such as a course id. Empty means the student as a whole.</param>
    public AcademicRisk(
        int studentId, int semesterId, RiskType riskType, RiskFinding finding, RiskDetectionRun run, DateTime now,
        string scopeKey = "")
    {
        StudentId = studentId;
        SemesterId = semesterId;
        RiskType = riskType;
        ScopeKey = Guard.Optional(scopeKey, 50, nameof(ScopeKey)) ?? "";
        DetectedAt = Guard.Utc(now, nameof(now));
        FirstDetectedRun = run;
        LastEvaluatedRun = run;
        Apply(finding);
    }

    public long RiskId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public RiskType RiskType { get; private set; }
    public string ScopeKey { get; private set; } = "";
    public RiskSeverity Severity { get; private set; }
    public RiskStatus Status { get; private set; }
    public string? MetricName { get; private set; }
    public decimal? MetricValue { get; private set; }
    public string ReasonText { get; private set; } = null!;
    public string? RecommendedNextStep { get; private set; }
    public long FirstDetectedRunId { get; private set; }
    public long LastEvaluatedRunId { get; private set; }
    public byte OccurrenceCount { get; private set; } = 1;
    public DateTime DetectedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public RiskDetectionRun FirstDetectedRun { get; private set; } = null!;
    public RiskDetectionRun LastEvaluatedRun { get; private set; } = null!;

    public bool IsOpen => Status != RiskStatus.Resolved;

    /// <summary>
    /// Records that a later check still finds the risk. Returns true when the severity or the status
    /// changed, which is when a notification is due (BR-NOT-01).
    /// </summary>
    public bool Observe(RiskFinding finding, RiskDetectionRun run)
    {
        Guard.State(IsOpen, Status, "observe the risk again");
        var previousStatus = Status;
        var worse = finding.Severity > Severity;
        if (worse)
        {
            Status = RiskStatus.Escalated;
        }
        else if (Status == RiskStatus.New)
        {
            Status = RiskStatus.Ongoing;
        }

        var severityChanged = finding.Severity != Severity;
        Apply(finding);
        LastEvaluatedRun = run;
        if (OccurrenceCount < byte.MaxValue)
        {
            OccurrenceCount++;
        }

        return severityChanged || Status != previousStatus;
    }

    public void Resolve(RiskDetectionRun run, DateTime now)
    {
        Guard.State(IsOpen, Status, "resolve the risk");
        Status = RiskStatus.Resolved;
        LastEvaluatedRun = run;
        ResolvedAt = Guard.Utc(now, nameof(now));
    }

    private void Apply(RiskFinding finding)
    {
        Severity = finding.Severity;
        ReasonText = Guard.Required(finding.ReasonText, 500, nameof(ReasonText));
        RecommendedNextStep = Guard.Optional(finding.RecommendedNextStep, 300, nameof(RecommendedNextStep));
        MetricName = Guard.Optional(finding.MetricName, 30, nameof(MetricName));
        MetricValue = finding.MetricValue;
    }
}
