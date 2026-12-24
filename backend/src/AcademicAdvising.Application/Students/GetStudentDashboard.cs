using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Students;

/// <summary>The first page of a student (FR-PROF-01).</summary>
/// <param name="Student">A student id, or "me".</param>
public sealed record GetStudentDashboard(string Student);

/// <param name="StudentId">The student.</param>
/// <param name="FullNameAr">The Arabic name.</param>
/// <param name="Division">The admission division.</param>
/// <param name="Program">Null until streaming (Art. 11).</param>
/// <param name="AcademicLevel">The official level, 1 to 4.</param>
/// <param name="CumulativeGpa">The last published one.</param>
/// <param name="Standing">The standing that belongs to it.</param>
/// <param name="EarnedCredits">The hours of all published passes, also outside the plan.</param>
/// <param name="Progress">The way to graduation.</param>
/// <param name="LastResults">The last semester with published results. Null before the first one.</param>
/// <param name="Advisor">The current advisor, if there is one.</param>
/// <param name="Registration">Null when no semester is open or running.</param>
/// <param name="ActiveRisks">The most severe first.</param>
/// <param name="NextMeeting">The nearest one with a time. An advisor gets their own meetings only.</param>
/// <param name="Notifications">Only for the student. They are personal, so the advisor gets null.</param>
public sealed record StudentDashboard(
    int StudentId, string FullNameAr, ReferenceItem Division, ReferenceItem? Program, byte AcademicLevel,
    decimal? CumulativeGpa, StandingItem? Standing, int EarnedCredits, StudentProgress Progress,
    PublishedSemester? LastResults, AdvisorCard? Advisor, RegistrationOverview? Registration,
    IReadOnlyList<RiskItem> ActiveRisks, MeetingView? NextMeeting, NotificationPage? Notifications);

/// <param name="Semester">The semester.</param>
/// <param name="SemesterGpa">Null until it is published.</param>
/// <param name="EarnedCredits">The hours passed in it.</param>
public sealed record PublishedSemester(SemesterItem Semester, decimal? SemesterGpa, int EarnedCredits);

/// <summary>
/// Asks the parts that already know the answers, so that the first page can never show another number than the
/// page behind it, or something that is not published.
/// </summary>
internal sealed class GetStudentDashboardHandler(
    IStudentScope scope, IRequestContext context, IStudentFileRepository files, StudentRecordReader records,
    ProgressCalculator calculator, RegistrationOverviewReader registration, IMeetingRepository meetings,
    IQueryHandler<GetRisks, IReadOnlyList<RiskItem>> risks,
    IQueryHandler<GetNotifications, NotificationPage> notifications, TimeProvider clock)
    : IQueryHandler<GetStudentDashboard, StudentDashboard>
{
    private const int LatestNotifications = 5;

    public async Task<Result<StudentDashboard>> HandleAsync(
        GetStudentDashboard request, CancellationToken cancellationToken)
    {
        var allowed = await scope.ResolveAsync(request.Student, cancellationToken);
        if (!allowed.IsSuccess)
        {
            return allowed.Error!;
        }

        var isStudent = context.Roles.Contains(RoleName.Student);
        var student = await files.GetStudentAsync(allowed.Value, cancellationToken);
        var record = await records.ReadAsync(student, cancellationToken);
        var advisor = await files.GetAdvisorAsync(student.StudentId, cancellationToken);
        var next = await meetings.ListAsync(
            new(student.StudentId, isStudent ? null : context.RequiredUserId(), MeetingStatus.Scheduled,
                clock.GetUtcNow().UtcDateTime),
            page: 1, pageSize: 1, cancellationToken);
        return new StudentDashboard(
            student.StudentId, student.User.FullNameAr, ReferenceItem.From(student.Division),
            student.Program is null ? null : ReferenceItem.From(student.Program), student.AcademicLevel,
            record.Latest?.CumulativeGpa, record.Latest?.Standing, record.EarnedCredits,
            await calculator.CalculateAsync(student, record, cancellationToken),
            record.Semesters.LastOrDefault(s => s.ResultsPublished) is { } last
                ? new(last.Semester, last.SemesterGpa, last.EarnedCredits!.Value)
                : null,
            advisor is null ? null : AdvisorCard.From(advisor),
            await registration.ReadAsync(student, cancellationToken),
            (await risks.HandleAsync(new($"{student.StudentId}", IsOpen: true), cancellationToken)).Value,
            next.Items.FirstOrDefault(),
            isStudent
                ? (await notifications.HandleAsync(new(PageSize: LatestNotifications), cancellationToken)).Value
                : null);
    }
}
