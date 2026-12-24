using System.Linq.Expressions;
using System.Text.Json;
using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Auditing;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class MeetingRepository(AppDbContext context, IRequestContext request, TimeProvider clock)
    : IMeetingRepository
{
    private static readonly Expression<Func<AdvisingMeeting, FoundMeeting>> ToView = m => new FoundMeeting(
        new MeetingView(
            m.MeetingId, m.Status, m.Topic, m.StudentId, m.Student.User.FullNameAr, m.AdvisorId,
            m.Advisor.User.FullNameAr, m.RequestedByUserId == m.Student.UserId, m.RiskId, m.ScheduledAt, m.Location,
            m.MeetingMode, m.CancelReason, m.CompletedAt, m.CreatedAt),
        m.Advisor.UserId);

    public async Task<AdvisingMeeting?> GetForUpdateAsync(
        int meetingId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a row needs a transaction.");
        }

        // The lock comes first and the values second, so nothing changes between reading and saving.
        await context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM [AdvisingMeetings] WITH (UPDLOCK, ROWLOCK) WHERE [MeetingId] = {meetingId}",
            cancellationToken);
        return await context.AdvisingMeetings.Include(m => m.Student).Include(m => m.Advisor)
            .SingleOrDefaultAsync(m => m.MeetingId == meetingId, cancellationToken);
    }

    public Task<FoundMeeting?> FindAsync(int meetingId, CancellationToken cancellationToken = default) =>
        context.AdvisingMeetings.Where(m => m.MeetingId == meetingId).Select(ToView)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<AdvisingPage<MeetingView>> ListAsync(
        MeetingFilter filter, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var meetings = context.AdvisingMeetings.AsQueryable();
        if (filter.StudentId is { } studentId)
        {
            meetings = meetings.Where(m => m.StudentId == studentId);
        }

        if (filter.AdvisorUserId is { } advisorUserId)
        {
            meetings = meetings.Where(m => m.Advisor.UserId == advisorUserId && context.AdvisorAssignments.Any(
                a => a.StudentId == m.StudentId && a.AdvisorId == m.AdvisorId && a.EffectiveTo == null
                    && a.Advisor.IsActive));
        }

        if (filter.Status is { } status)
        {
            meetings = meetings.Where(m => m.Status == status);
        }

        if (filter.From is { } from)
        {
            meetings = meetings.Where(m => m.ScheduledAt >= from);
        }

        var total = await meetings.CountAsync(cancellationToken);
        var ordered = filter.Status == MeetingStatus.Scheduled
            ? meetings.OrderBy(m => m.ScheduledAt).ThenBy(m => m.MeetingId)
            : meetings.OrderByDescending(m => m.MeetingId);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(ToView)
            .ToListAsync(cancellationToken);
        return new([.. items.Select(i => i.Meeting)], page, pageSize, total);
    }

    public Task<MeetingSides?> GetCurrentSidesAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.AdvisorAssignments
            .Where(a => a.StudentId == studentId && a.EffectiveTo == null && a.Advisor.IsActive)
            .Select(a => new MeetingSides(a.AdvisorId, a.Advisor.UserId, a.Student.UserId))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsRiskOfStudentAsync(
        long riskId, int studentId, CancellationToken cancellationToken = default) =>
        context.AcademicRisks.AnyAsync(r => r.RiskId == riskId && r.StudentId == studentId, cancellationToken);

    public Task<int?> GetCurrentSemesterIdAsync(CancellationToken cancellationToken = default) =>
        context.Semesters.Where(s => s.Status == SemesterStatus.InProgress).OrderByDescending(s => s.StartDate)
            .Select(s => (int?)s.SemesterId).FirstOrDefaultAsync(cancellationToken);

    public void Add(AdvisingMeeting meeting) => context.AdvisingMeetings.Add(meeting);

    public void AuditMove(AdvisingMeeting meeting, DateTime previousTime, string? previousLocation) =>
        context.AuditLogs.Add(new AuditLog(
            request.UserId, "MEETING_RESCHEDULED", nameof(AdvisingMeeting), meeting.MeetingId.ToString(),
            AuditCategory.Admin, clock.GetUtcNow().UtcDateTime, meeting.Student.UserId,
            correlationId: request.CorrelationId, ipAddress: request.IpAddress,
            oldValues: Values(previousTime, previousLocation),
            newValues: Values(meeting.ScheduledAt, meeting.Location)));

    private static string Values(DateTime? scheduledAt, string? location) =>
        JsonSerializer.Serialize(new { scheduledAt, location });
}
