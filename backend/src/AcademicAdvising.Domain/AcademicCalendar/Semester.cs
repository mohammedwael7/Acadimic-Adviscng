using System.Text.RegularExpressions;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicCalendar;

public enum Term
{
    First,
    Second,
    Summer,
}

public enum SemesterStatus
{
    Planned,
    InProgress,
    Closed,
}

public sealed partial class Semester : IAuditable
{
    private Semester() { }

    public Semester(string academicYear, Term term, DateOnly startDate, DateOnly endDate)
    {
        AcademicYear = Guard.Required(academicYear, 9, nameof(AcademicYear));
        var years = AcademicYearFormat().Match(AcademicYear);
        Guard.That(years.Success && int.Parse(years.Groups[2].Value) == int.Parse(years.Groups[1].Value) + 1,
            Guard.InvalidValue, "AcademicYear must be two consecutive years, such as 2026/2027.");
        Guard.That(endDate > startDate, Guard.InvalidValue, "A semester must end after it starts.");
        Term = term;
        StartDate = startDate;
        EndDate = endDate;
    }

    public int SemesterId { get; private set; }
    public string AcademicYear { get; private set; } = null!;
    public Term Term { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public SemesterStatus Status { get; private set; }

    /// <summary>After this, only an Admin may correct a result, with an audit entry (BR-PUB-03).</summary>
    public bool ResultsLocked { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public void Start()
    {
        Guard.State(Status == SemesterStatus.Planned, Status, "start the semester");
        Status = SemesterStatus.InProgress;
    }

    /// <summary>Closes the semester and locks its results.</summary>
    public void Close()
    {
        Guard.State(Status == SemesterStatus.InProgress, Status, "close the semester");
        Status = SemesterStatus.Closed;
        ResultsLocked = true;
    }

    /// <summary>Corrects the dates. The history of a closed semester does not change.</summary>
    public void Reschedule(DateOnly startDate, DateOnly endDate)
    {
        Guard.State(Status != SemesterStatus.Closed, Status, "move the semester");
        Guard.That(endDate > startDate, Guard.InvalidValue, "A semester must end after it starts.");
        StartDate = startDate;
        EndDate = endDate;
    }

    /// <summary>The study week of a date, starting at 1. Dates before the semester give 0 or less.</summary>
    public int WeekOf(DateOnly date)
    {
        var days = date.DayNumber - StartDate.DayNumber;
        return (int)Math.Floor(days / 7.0) + 1;
    }

    [GeneratedRegex(@"^(\d{4})/(\d{4})$")]
    private static partial Regex AcademicYearFormat();
}
