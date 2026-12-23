using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Risk;

public enum RunTrigger
{
    Scheduled,
    GradePosted,
    SemesterClose,
    Manual,
}

/// <summary>One execution of the automatic risk check.</summary>
public sealed class RiskDetectionRun
{
    private RiskDetectionRun() { }

    public RiskDetectionRun(RunTrigger triggerType, int semesterId, DateTime now)
    {
        TriggerType = triggerType;
        SemesterId = semesterId;
        StartedAt = Guard.Utc(now, nameof(now));
    }

    public long RunId { get; private set; }
    public RunTrigger TriggerType { get; private set; }
    public int SemesterId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public int StudentsEvaluated { get; private set; }
    public int RisksCreated { get; private set; }
    public int RisksResolved { get; private set; }

    public void Finish(int studentsEvaluated, int risksCreated, int risksResolved, DateTime now)
    {
        Guard.That(FinishedAt is null, Guard.InvalidState, "The run has already finished.");
        StudentsEvaluated = Guard.InRange(studentsEvaluated, 0, int.MaxValue, nameof(StudentsEvaluated));
        RisksCreated = Guard.InRange(risksCreated, 0, int.MaxValue, nameof(RisksCreated));
        RisksResolved = Guard.InRange(risksResolved, 0, int.MaxValue, nameof(RisksResolved));
        FinishedAt = Guard.Utc(now, nameof(now));
    }
}
