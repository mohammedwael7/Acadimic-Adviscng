using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.Application.Students;

/// <param name="Student">A student id, or "me".</param>
public sealed record GetTranscript(string Student);

/// <param name="CumulativeGpa">The last published one.</param>
/// <param name="Standing">The standing that belongs to it.</param>
/// <param name="EarnedCredits">The hours of all published passes.</param>
/// <param name="Semesters">Oldest first.</param>
public sealed record Transcript(
    decimal? CumulativeGpa, StandingItem? Standing, int EarnedCredits, IReadOnlyList<TranscriptSemester> Semesters);

/// <param name="SemesterId">The semester.</param>
/// <param name="AcademicYear">Such as 2026/2027.</param>
/// <param name="Term">First, Second or Summer.</param>
/// <param name="ResultsPublished">False means that the courses show no result yet.</param>
/// <param name="SemesterGpa">Null until it is published.</param>
/// <param name="CumulativeGpa">Null until it is published.</param>
/// <param name="Standing">Published together with the cumulative average.</param>
/// <param name="RegisteredCredits">The hours of the courses below.</param>
/// <param name="EarnedCredits">The hours passed. Null until the results are published.</param>
/// <param name="Courses">Every attempt.</param>
public sealed record TranscriptSemester(
    int SemesterId, string AcademicYear, Term Term, bool ResultsPublished,
    decimal? SemesterGpa, decimal? CumulativeGpa, StandingItem? Standing, int RegisteredCredits, int? EarnedCredits,
    IReadOnlyList<TranscriptCourse> Courses);

public sealed record TranscriptCourse(
    int CourseId, string CourseCode, string TitleAr, string? TitleEn, byte CreditHours, byte AttemptNo,
    bool IsExempted, CourseStatus Status, string? GradeLetter, string? GradeName, decimal? GradePoints,
    decimal? Percentage);

internal sealed class GetTranscriptHandler(
    IStudentScope scope, IStudentFileRepository files, StudentRecordReader records)
    : IQueryHandler<GetTranscript, Transcript>
{
    public async Task<Result<Transcript>> HandleAsync(GetTranscript request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        var student = await files.GetStudentAsync(allowed.Value, cancellationToken);
        var record = await records.ReadAsync(student, cancellationToken);
        return new Transcript(record.Latest?.CumulativeGpa, record.Latest?.Standing, record.EarnedCredits,
            [.. record.Semesters.Select(ToView)]);
    }

    private static TranscriptSemester ToView(RecordedSemester recorded) => new(
        recorded.Semester.SemesterId, recorded.Semester.AcademicYear, recorded.Semester.Term,
        recorded.ResultsPublished, recorded.SemesterGpa, recorded.CumulativeGpa, recorded.Standing,
        recorded.Attempts.Sum(a => a.CreditHours),
        recorded.ResultsPublished
            ? recorded.Attempts.Where(a => a.Status == CourseStatus.Passed).Sum(a => a.CreditHours)
            : null,
        [.. recorded.Attempts.Select(a => new TranscriptCourse(
            a.Course.CourseId, a.Course.Code, a.Course.TitleAr, a.Course.TitleEn, a.CreditHours, a.AttemptNo,
            a.IsExempted, a.Status, a.Grade?.Letter, a.Grade?.NameAr, a.Grade?.Points, a.Grade?.Percentage))]);
}
