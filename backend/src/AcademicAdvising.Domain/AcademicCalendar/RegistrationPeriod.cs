using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicCalendar;

public enum PeriodType
{
    Regular,
    Late,
    AddDrop,
    Summer,
}

public enum PeriodState
{
    Scheduled,
    Open,
    Closed,
}

/// <summary>A registration window. Null limits mean the values in AcademicRules apply.</summary>
public sealed class RegistrationPeriod : ICreatedAt
{
    private RegistrationPeriod() { }

    public RegistrationPeriod(
        int semesterId, PeriodType periodType, DateTime opensAt, DateTime closesAt,
        byte? minCredits = null, byte? maxCredits = null, byte? maxCourses = null)
    {
        Guard.That(Guard.Utc(closesAt, nameof(closesAt)) > Guard.Utc(opensAt, nameof(opensAt)), Guard.InvalidValue,
            "A registration period must close after it opens.");
        Guard.That(minCredits is null || maxCredits is null || minCredits <= maxCredits, Guard.InvalidValue,
            "MinCredits cannot be greater than MaxCredits.");
        SemesterId = semesterId;
        PeriodType = periodType;
        ScheduledOpenAt = opensAt;
        ScheduledCloseAt = closesAt;
        MinCredits = minCredits;
        MaxCredits = maxCredits;
        MaxCourses = maxCourses;
    }

    public int PeriodId { get; private set; }
    public int SemesterId { get; private set; }
    public PeriodType PeriodType { get; private set; }
    public DateTime ScheduledOpenAt { get; private set; }
    public DateTime ScheduledCloseAt { get; private set; }
    public PeriodState State { get; private set; }
    public byte? MinCredits { get; private set; }
    public byte? MaxCredits { get; private set; }
    public byte? MaxCourses { get; private set; }
    public int? OpenedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Semester Semester { get; private set; } = null!;

    /// <summary>
    /// The window of the ordinary registration. It opens a week before the semester (Art. 13-1) and closes a month
    /// after its first day. Art. 13-2 ends it with the first week, but the college decided on a month.
    /// </summary>
    public static (DateTime OpensAt, DateTime ClosesAt) UsualWindow(DateOnly semesterStart) =>
        (AsUtc(semesterStart.AddDays(-7)), AsUtc(semesterStart.AddMonths(1)));

    public void Reschedule(DateTime opensAt, DateTime closesAt)
    {
        Guard.State(State != PeriodState.Closed, State, "move the registration period");
        Guard.That(Guard.Utc(closesAt, nameof(closesAt)) > Guard.Utc(opensAt, nameof(opensAt)), Guard.InvalidValue,
            "A registration period must close after it opens.");
        ScheduledOpenAt = opensAt;
        ScheduledCloseAt = closesAt;
    }

    /// <summary>A null user means the system opened it on schedule.</summary>
    public void Open(int? byUserId)
    {
        Guard.State(State == PeriodState.Scheduled, State, "open the registration period");
        State = PeriodState.Open;
        OpenedByUserId = byUserId;
    }

    public void Close(int? byUserId)
    {
        Guard.State(State == PeriodState.Open, State, "close the registration period");
        State = PeriodState.Closed;
        OpenedByUserId = byUserId;
    }

    /// <summary>Open now means both the state and the scheduled window allow it (Art. 13).</summary>
    public bool IsOpenAt(DateTime now) =>
        State == PeriodState.Open && now >= ScheduledOpenAt && now < ScheduledCloseAt;

    private static DateTime AsUtc(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
