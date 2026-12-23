using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.AcademicRecords;

/// <summary>The figures of a semester summary. The calculators of T06 produce them.</summary>
public sealed record SemesterFigures(
    decimal? SemesterGpa,
    decimal? CumulativeGpa,
    short TermAttemptedCredits,
    short TermEarnedCredits,
    short CumulativeAttemptedCredits,
    short CumulativeEarnedCredits,
    byte AcademicLevel,
    StandingCode StandingCode);

/// <summary>Official snapshot of a student at the end of a semester. One row per student and semester.</summary>
public sealed class StudentSemesterSummary
{
    private StudentSemesterSummary() { }

    public StudentSemesterSummary(int studentId, int semesterId, SemesterFigures figures, DateTime now)
    {
        StudentId = studentId;
        SemesterId = semesterId;
        Recalculate(figures, now);
    }

    public int SummaryId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public decimal? SemesterGpa { get; private set; }
    public decimal? CumulativeGpa { get; private set; }
    public short TermAttemptedCredits { get; private set; }
    public short TermEarnedCredits { get; private set; }
    public short CumulativeEarnedCredits { get; private set; }
    public byte AcademicLevel { get; private set; }
    public short CumulativeAttemptedCredits { get; private set; }
    public StandingCode StandingCode { get; private set; }
    public DateTime CalculatedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public Semester Semester { get; private set; } = null!;
    public AcademicStanding Standing { get; private set; } = null!;

    /// <summary>Running semester close again updates the same row instead of adding a second one.</summary>
    public void Recalculate(SemesterFigures figures, DateTime now)
    {
        Guard.InRange<short>(figures.TermEarnedCredits, 0, figures.TermAttemptedCredits, nameof(TermEarnedCredits));
        Guard.InRange<short>(figures.CumulativeEarnedCredits, 0, short.MaxValue, nameof(CumulativeEarnedCredits));
        Guard.InRange<short>(figures.CumulativeAttemptedCredits, 0, short.MaxValue, nameof(CumulativeAttemptedCredits));
        SemesterGpa = Gpa(figures.SemesterGpa, nameof(SemesterGpa));
        CumulativeGpa = Gpa(figures.CumulativeGpa, nameof(CumulativeGpa));
        TermAttemptedCredits = figures.TermAttemptedCredits;
        TermEarnedCredits = figures.TermEarnedCredits;
        CumulativeAttemptedCredits = figures.CumulativeAttemptedCredits;
        CumulativeEarnedCredits = figures.CumulativeEarnedCredits;
        AcademicLevel = Guard.InRange<byte>(figures.AcademicLevel, 1, 4, nameof(AcademicLevel));
        StandingCode = figures.StandingCode;
        CalculatedAt = Guard.Utc(now, nameof(now));
    }

    // The scale of Art. 20 ends at 5.0 points.
    private static decimal? Gpa(decimal? value, string field) =>
        value is null ? null : Guard.InRange(value.Value, 0m, 5m, field);
}
