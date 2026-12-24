using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Streaming;

namespace AcademicAdvising.Application.Advisors;

/// <summary>The first page of the signed-in advisor (UC 5.5).</summary>
public sealed record GetAdvisorDashboard;

/// <param name="Semester">The running semester, or the last closed one. Null in an empty calendar.</param>
/// <param name="Stats">The complete numbers. The lists below are short.</param>
/// <param name="UpcomingMeetings">The nearest of the next seven days.</param>
/// <param name="Alerts">Everything that waits for the advisor.</param>
/// <param name="FollowUp">The students who need follow-up, the most severe risk first.</param>
/// <param name="RecentRegistrations">The latest request of each student, the last changed first.</param>
public sealed record AdvisorDashboard(
    SemesterItem? Semester, AdvisorStats Stats, IReadOnlyList<UpcomingMeeting> UpcomingMeetings,
    IReadOnlyList<AdvisorAlert> Alerts, IReadOnlyList<AdvisorStudentRow> FollowUp,
    IReadOnlyList<RecentRegistration> RecentRegistrations);

/// <param name="Students">The current students.</param>
/// <param name="NewRegistrations">Requests confirmed in the last seven days.</param>
/// <param name="AtRisk">The students who need follow-up.</param>
/// <param name="UpcomingMeetings">Meetings scheduled in the next seven days.</param>
public sealed record AdvisorStats(int Students, int NewRegistrations, int AtRisk, int UpcomingMeetings);

public sealed record UpcomingMeeting(
    int MeetingId, int StudentId, string StudentNameAr, string Topic, MeetingStatus Status, DateTime ScheduledAt,
    string? Location, MeetingMode? MeetingMode);

public sealed record RecentRegistration(
    int RequestId, int StudentId, string StudentNumber, string StudentNameAr, string? ProgramNameAr, byte AcademicLevel,
    int SemesterId, RequestStatus Status, RequestMode Mode, DateTime UpdatedAt);

public enum AdvisorAlertType
{
    /// <summary>An active warning, and no active improvement plan.</summary>
    Warning,

    /// <summary>The distribution left the student to the faculty, and nobody has told the student yet.</summary>
    Streaming,

    /// <summary>A meeting request without an answer.</summary>
    Meeting,
}

/// <param name="Type">What the advisor should open.</param>
/// <param name="StudentId">The student.</param>
/// <param name="MeetingId">Only for a meeting request.</param>
/// <param name="Title">What it is, in Arabic.</param>
/// <param name="Text">The student's name and the details.</param>
public sealed record AdvisorAlert(AdvisorAlertType Type, int StudentId, int? MeetingId, string Title, string Text);

internal sealed class GetAdvisorDashboardHandler(
    IRequestContext context, IAdvisorRepository advisors, IMeetingRepository meetings, StudentRowReader rows,
    IQueryHandler<GetStreamingCases, IReadOnlyList<StreamingCase>> streamingCases, TimeProvider clock)
    : IQueryHandler<GetAdvisorDashboard, AdvisorDashboard>
{
    private const int ListSize = 5;
    private const int MaxRequests = 100;
    private static readonly TimeSpan Week = TimeSpan.FromDays(7);

    public async Task<Result<AdvisorDashboard>> HandleAsync(
        GetAdvisorDashboard request, CancellationToken cancellationToken)
    {
        var userId = context.RequiredUserId();
        var now = clock.GetUtcNow().UtcDateTime;
        var semester = await advisors.GetCurrentSemesterAsync(cancellationToken);
        var (upcoming, upcomingCount) =
            await advisors.GetMeetingsAsync(userId, now, now + Week, ListSize, cancellationToken);
        var (atRisk, atRiskCount) = await advisors.GetStudentsAtRiskAsync(userId, ListSize, cancellationToken);
        var stats = new AdvisorStats(
            await advisors.CountStudentsAsync(userId, cancellationToken),
            await advisors.CountConfirmedRegistrationsAsync(userId, now - Week, cancellationToken),
            atRiskCount, upcomingCount);
        return new AdvisorDashboard(
            semester is null ? null : SemesterItem.From(semester), stats, upcoming,
            [
                .. await GetWarningAlertsAsync(userId, cancellationToken),
                .. await GetStreamingAlertsAsync(cancellationToken),
                .. await GetMeetingAlertsAsync(userId, cancellationToken),
            ],
            await rows.ReadAsync(atRisk, cancellationToken),
            await advisors.GetRecentRegistrationsAsync(userId, ListSize, cancellationToken));
    }

    private async Task<IEnumerable<AdvisorAlert>> GetWarningAlertsAsync(int userId, CancellationToken cancellationToken)
    {
        var warnings = await advisors.GetWarningsWithoutPlanAsync(userId, cancellationToken);
        return warnings.GroupBy(w => w.StudentId).Select(g => g.MaxBy(w => w.Number)!)
            .OrderByDescending(w => w.Number).ThenBy(w => w.StudentNameAr)
            .Select(w => new AdvisorAlert(
                AdvisorAlertType.Warning, w.StudentId, null, "إنذار أكاديمي بدون خطة تحسين",
                $"{w.StudentNameAr} · {(w.Number == 1 ? "إنذار أول" : "إنذار ثانٍ")}"));
    }

    private async Task<IEnumerable<AdvisorAlert>> GetStreamingAlertsAsync(CancellationToken cancellationToken)
    {
        var cases = await streamingCases.HandleAsync(new(), cancellationToken);
        return cases.Value.Where(c => c.NotifiedAt is null).Select(c => new AdvisorAlert(
            AdvisorAlertType.Streaming, c.StudentId, null, "حالة تشعيب تحتاج إلى توجيه",
            c.StudentNameAr + (c.Reason == StreamingResult.Tied
                ? $" · تساوى مع طلاب آخرين على آخر مقعد في برنامج {c.TiedProgramNameAr}"
                : " · لم يتوفر مكان في رغباته المسجلة")));
    }

    private async Task<IEnumerable<AdvisorAlert>> GetMeetingAlertsAsync(int userId, CancellationToken cancellationToken)
    {
        var requests = await meetings.ListAsync(
            new(null, userId, MeetingStatus.Requested), page: 1, MaxRequests, cancellationToken);
        return requests.Items.Select(m => new AdvisorAlert(
            AdvisorAlertType.Meeting, m.StudentId, m.MeetingId, "طلب لقاء جديد",
            $"{m.StudentName} · بانتظار تحديد الموعد أو الرفض"));
    }
}
