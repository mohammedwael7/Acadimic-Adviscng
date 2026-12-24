using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Students;

public sealed record SemesterItem(int SemesterId, string AcademicYear, Term Term)
{
    public static SemesterItem From(Semester semester) =>
        new(semester.SemesterId, semester.AcademicYear, semester.Term);
}

public sealed record StandingItem(StandingCode Code, string NameAr, string NameEn);

/// <summary>What the student may know about a course. Registered also covers a grade that is not published yet.</summary>
public enum CourseStatus
{
    Remaining,
    Registered,
    Passed,
    Failed,
}

internal sealed record PublishedGrade(string Letter, string NameAr, decimal Points, decimal? Percentage, bool Passed);

/// <param name="Course">The enrollment's course.</param>
/// <param name="CreditHours">The hours it was taken with.</param>
/// <param name="AttemptNo">Which attempt it is (Art. 20-2).</param>
/// <param name="IsExempted">Passed elsewhere: it adds hours and stays out of the average.</param>
/// <param name="Grade">Null when there is no published result.</param>
internal sealed record Attempt(
    AttemptCourse Course, byte CreditHours, byte AttemptNo, bool IsExempted, PublishedGrade? Grade)
{
    public CourseStatus Status => Grade switch
    {
        null => CourseStatus.Registered,
        { Passed: true } => CourseStatus.Passed,
        _ => CourseStatus.Failed,
    };
}

internal sealed record AttemptCourse(int CourseId, string Code, string TitleAr, string? TitleEn);

/// <summary>A semester as the student may see it. A null figure is not published or not calculated.</summary>
internal sealed record RecordedSemester(
    SemesterItem Semester, bool ResultsPublished, IReadOnlyList<Attempt> Attempts, decimal? SemesterGpa,
    decimal? CumulativeGpa, StandingItem? Standing)
{
    /// <summary>The hours passed. Null until the results are published.</summary>
    public int? EarnedCredits => ResultsPublished
        ? Attempts.Where(a => a.Status == CourseStatus.Passed).Sum(a => a.CreditHours)
        : null;
}

/// <summary>A student's record without anything that is not published. Oldest semester first.</summary>
internal sealed record StudentRecord(IReadOnlyList<RecordedSemester> Semesters)
{
    private IEnumerable<Attempt> Attempts => Semesters.SelectMany(s => s.Attempts);

    /// <summary>The last semester whose cumulative average is published.</summary>
    public RecordedSemester? Latest => Semesters.LastOrDefault(s => s.CumulativeGpa is not null);

    public IReadOnlySet<int> PassedCourseIds => Attempts.Where(a => a.Status == CourseStatus.Passed)
        .Select(a => a.Course.CourseId).ToHashSet();

    /// <summary>A course passed twice gives its hours once.</summary>
    public int EarnedCredits => Attempts.Where(a => a.Status == CourseStatus.Passed)
        .DistinctBy(a => a.Course.CourseId).Sum(a => a.CreditHours);

    /// <summary>
    /// The state of every course the student has taken. A pass stays a pass, and a running retake counts more
    /// than the failure before it.
    /// </summary>
    public IReadOnlyDictionary<int, CourseStatus> CourseStatuses => Attempts.GroupBy(a => a.Course.CourseId)
        .ToDictionary(g => g.Key, g =>
            g.Any(a => a.Status == CourseStatus.Passed) ? CourseStatus.Passed
            : g.Any(a => a.Status == CourseStatus.Registered) ? CourseStatus.Registered
            : CourseStatus.Failed);
}

/// <summary>
/// The only way from the stored results to an answer of the API. Whatever is not published is removed here, so
/// no use case can forget it (BR-PUB-02, FR-REC-05).
/// </summary>
internal sealed class StudentRecordReader(IStudentFileRepository files)
{
    public async Task<StudentRecord> ReadAsync(Student student, CancellationToken cancellationToken)
    {
        var visibility = new ResultVisibility(
            await files.GetPublicationsAsync(student.ProgramId, cancellationToken), student.ProgramId);
        var summaries = (await files.GetSummariesAsync(student.StudentId, cancellationToken))
            .ToDictionary(s => s.SemesterId);
        var attempts = await files.GetAttemptsAsync(student.StudentId, cancellationToken);

        // GroupBy keeps the order of the attempts, which is oldest first.
        return new([.. attempts.GroupBy(e => e.SemesterId).Select(enrolled =>
            Read(enrolled.First().Semester, [.. enrolled], summaries.GetValueOrDefault(enrolled.Key), visibility))]);
    }

    private static RecordedSemester Read(
        Semester semester, IReadOnlyList<Enrollment> enrollments, StudentSemesterSummary? summary,
        ResultVisibility visibility)
    {
        var final = visibility.IsPublished(semester.SemesterId, ResultType.Final);
        var term = visibility.IsPublished(semester.SemesterId, ResultType.SemesterGpa);
        var total = visibility.IsPublished(semester.SemesterId, ResultType.CumulativeGpa);
        return new(
            SemesterItem.From(semester), final, [.. enrollments.Select(e => Read(e, final))],
            term ? summary?.SemesterGpa : null, total ? summary?.CumulativeGpa : null,

            // The standing follows from the cumulative average, so it is as secret as the average.
            total && summary is not null
                ? new(summary.StandingCode, summary.Standing.NameAr, summary.Standing.NameEn)
                : null);
    }

    private static Attempt Read(Enrollment enrollment, bool published) => new(
        new(enrollment.CourseId, enrollment.Course.CourseCode, enrollment.Course.TitleAr, enrollment.Course.TitleEn),
        enrollment.CreditHoursAtEnrollment, enrollment.AttemptNo,
        enrollment.RegistrationMode == EnrollmentMode.Exempted,
        published && enrollment.Grade is { } grade
            ? new(grade.GradeLetter, grade.NameAr, enrollment.GradePoints!.Value, enrollment.TotalScorePct,
                grade.IsPassing)
            : null);
}
