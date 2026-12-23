using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Advising;

public enum MeetingStatus
{
    Requested,
    Scheduled,
    Completed,
    Cancelled,
    NoShow,
}

public enum MeetingMode
{
    InPerson,
    Online,
}

/// <summary>
/// An optional meeting. The advisor alone sets the time (DEC-16), so there is no proposed or alternative time.
/// Rejecting a request is a cancellation with a reason.
/// </summary>
public sealed class AdvisingMeeting : IAuditable
{
    private AdvisingMeeting() { }

    public AdvisingMeeting(
        int studentId, int advisorId, int requestedByUserId, string topic, int? semesterId = null,
        MeetingMode? meetingMode = null, long? riskId = null)
    {
        StudentId = studentId;
        AdvisorId = advisorId;
        RequestedByUserId = requestedByUserId;
        Topic = Guard.Required(topic, 200, nameof(Topic));
        SemesterId = semesterId;
        MeetingMode = meetingMode;
        RiskId = riskId;
    }

    public int MeetingId { get; private set; }
    public int StudentId { get; private set; }
    public int AdvisorId { get; private set; }
    public int? SemesterId { get; private set; }
    public int RequestedByUserId { get; private set; }
    public string Topic { get; private set; } = null!;
    public long? RiskId { get; private set; }
    public string? CancelReason { get; private set; }
    public MeetingStatus Status { get; private set; }
    public DateTime? ScheduledAt { get; private set; }

    /// <summary>A room or an online link.</summary>
    public string? Location { get; private set; }

    public DateTime? CompletedAt { get; private set; }
    public MeetingMode? MeetingMode { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public Advisor Advisor { get; private set; } = null!;

    /// <summary>Requested or scheduled. Every other status is final.</summary>
    public bool IsOpen => Status is MeetingStatus.Requested or MeetingStatus.Scheduled;

    /// <summary>Sets the time and place. Calling it again on a scheduled meeting moves the meeting.</summary>
    public void Schedule(DateTime scheduledAt, string location, DateTime now, MeetingMode? meetingMode = null)
    {
        Guard.State(IsOpen, Status, "schedule the meeting");
        Guard.That(Guard.Utc(scheduledAt, nameof(scheduledAt)) > Guard.Utc(now, nameof(now)), Guard.InvalidValue,
            "A meeting must be scheduled in the future.");
        Location = Guard.Required(location, 200, nameof(Location));
        ScheduledAt = scheduledAt;
        MeetingMode = meetingMode ?? MeetingMode;
        Status = MeetingStatus.Scheduled;
    }

    public void Cancel(string reason)
    {
        Guard.State(IsOpen, Status, "cancel the meeting");
        CancelReason = Guard.Required(reason, 300, nameof(CancelReason));
        Status = MeetingStatus.Cancelled;
    }

    public void Complete(DateTime now)
    {
        EnsureHasStarted(now, "complete the meeting");
        CompletedAt = now;
        Status = MeetingStatus.Completed;
    }

    public void MarkNoShow(DateTime now)
    {
        EnsureHasStarted(now, "record a no-show");
        Status = MeetingStatus.NoShow;
    }

    private void EnsureHasStarted(DateTime now, string action)
    {
        Guard.State(Status == MeetingStatus.Scheduled, Status, action);
        Guard.That(ScheduledAt <= Guard.Utc(now, nameof(now)), Guard.InvalidState,
            $"Cannot {action} before its scheduled time.");
    }
}
