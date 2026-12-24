using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Advisors;

/// <param name="Student">With the account, the division and the program.</param>
/// <param name="HasOpenRisk">Whether an open risk needs follow-up.</param>
/// <param name="ActiveWarning">1 or 2 when an active warning needs follow-up. Null without one.</param>
public sealed record AdvisedStudent(Student Student, bool HasOpenRisk, byte? ActiveWarning);

/// <summary>An active warning of a student who has no active improvement plan.</summary>
public sealed record UnansweredWarning(int StudentId, string StudentNameAr, byte Number);

/// <summary>
/// Reads across the students of one advisor. Every method that takes the advisor's user id sees current students
/// only (Art. 12), and that id comes from the token, never from the request.
/// </summary>
public interface IAdvisorRepository
{
    /// <summary>The advisor with the account and the department. Null when the account has no advisor file.</summary>
    Task<Advisor?> GetAsync(int advisorUserId, CancellationToken cancellationToken = default);

    Task<int> CountStudentsAsync(int advisorUserId, CancellationToken cancellationToken = default);

    /// <summary>One page, ordered by name, with the number of students on all pages.</summary>
    Task<(IReadOnlyList<AdvisedStudent> Items, int TotalCount)> SearchStudentsAsync(
        int advisorUserId, GetMyStudents filter, CancellationToken cancellationToken = default);

    /// <summary>The students who need follow-up, the most severe risk first and those with a warning only last,
    /// with the number of all of them.</summary>
    Task<(IReadOnlyList<AdvisedStudent> Items, int TotalCount)> GetStudentsAtRiskAsync(
        int advisorUserId, int take, CancellationToken cancellationToken = default);

    /// <summary>The programs that the advisor's students are in.</summary>
    Task<IReadOnlyList<AcademicProgram>> GetProgramsAsync(
        int advisorUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The raw figures, with semester and standing, oldest semester first. Only <see cref="StudentRowReader"/> may
    /// turn them into an answer, because it removes what is not published.
    /// </summary>
    Task<IReadOnlyList<StudentSemesterSummary>> GetSummariesAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(CancellationToken cancellationToken = default);

    /// <summary>The running semester, or the last closed one between two semesters.</summary>
    Task<Semester?> GetCurrentSemesterAsync(CancellationToken cancellationToken = default);

    /// <summary>Scheduled meetings of this advisor in the period, the nearest first, with the number of all of them.</summary>
    Task<(IReadOnlyList<UpcomingMeeting> Items, int TotalCount)> GetMeetingsAsync(
        int advisorUserId, DateTime from, DateTime to, int take, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UnansweredWarning>> GetWarningsWithoutPlanAsync(
        int advisorUserId, CancellationToken cancellationToken = default);

    /// <summary>The latest request of each student, the last changed first.</summary>
    Task<IReadOnlyList<RecentRegistration>> GetRecentRegistrationsAsync(
        int advisorUserId, int take, CancellationToken cancellationToken = default);

    /// <summary>How many requests were confirmed since then.</summary>
    Task<int> CountConfirmedRegistrationsAsync(
        int advisorUserId, DateTime since, CancellationToken cancellationToken = default);
}
