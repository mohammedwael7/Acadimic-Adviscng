using AcademicAdvising.Application.Advisors;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class AdvisorRepository(AppDbContext context) : IAdvisorRepository
{
    /// <summary>
    /// An active student needs follow-up because of an open risk or an active warning: these two queries are the
    /// whole rule. The risk check reads published results only, so a risk never reveals a hidden grade.
    /// </summary>
    private IQueryable<AcademicRisk> FollowUpRisks => context.AcademicRisks
        .Where(r => r.Status != RiskStatus.Resolved && r.Student.Status == StudentStatus.Active);

    /// <summary>
    /// A low CGPA warning reveals the average of its semester, so it waits for the same publication. The row of the
    /// student's program wins over the row for every program, as in <see cref="ResultVisibility"/>.
    /// </summary>
    private IQueryable<AcademicWarning> FollowUpWarnings => context.AcademicWarnings
        .Where(w => w.Status == WarningStatus.Active && w.Student.Status == StudentStatus.Active
            && (w.ReasonCode != WarningReason.LowCgpa || context.GradePublications
                .Where(p => p.SemesterId == w.SemesterId && p.ResultType == ResultType.CumulativeGpa
                    && (p.ProgramId == null || p.ProgramId == w.Student.ProgramId))
                .OrderBy(p => p.ProgramId == null ? 1 : 0).Select(p => p.IsPublished).FirstOrDefault()));

    public Task<Advisor?> GetAsync(int advisorUserId, CancellationToken cancellationToken = default) =>
        context.Advisors.AsNoTracking().Include(a => a.User).Include(a => a.Department)
            .SingleOrDefaultAsync(a => a.UserId == advisorUserId, cancellationToken);

    public Task<int> CountStudentsAsync(int advisorUserId, CancellationToken cancellationToken = default) =>
        StudentsOf(advisorUserId).CountAsync(cancellationToken);

    public async Task<(IReadOnlyList<AdvisedStudent> Items, int TotalCount)> SearchStudentsAsync(
        int advisorUserId, GetMyStudents filter, CancellationToken cancellationToken = default)
    {
        var students = Filter(StudentsOf(advisorUserId), filter);
        var total = await students.CountAsync(cancellationToken);
        var page = students.OrderBy(s => s.User.FullNameAr).ThenBy(s => s.StudentId)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize);
        return (await ReadAsync(page, cancellationToken), total);
    }

    public async Task<(IReadOnlyList<AdvisedStudent> Items, int TotalCount)> GetStudentsAtRiskAsync(
        int advisorUserId, int take, CancellationToken cancellationToken = default)
    {
        var risks = FollowUpRisks;
        var students = NeedingFollowUp(StudentsOf(advisorUserId), expected: true);
        var total = await students.CountAsync(cancellationToken);

        // The database stores the severity as text, so its order is written out.
        var worst = students
            .OrderByDescending(s => risks.Any(r => r.StudentId == s.StudentId && r.Severity == RiskSeverity.High))
            .ThenByDescending(s => risks.Any(r => r.StudentId == s.StudentId && r.Severity == RiskSeverity.Medium))
            .ThenByDescending(s => risks.Any(r => r.StudentId == s.StudentId))
            .ThenBy(s => s.User.FullNameAr).ThenBy(s => s.StudentId).Take(take);
        return (await ReadAsync(worst, cancellationToken), total);
    }

    public async Task<IReadOnlyList<AcademicProgram>> GetProgramsAsync(
        int advisorUserId, CancellationToken cancellationToken = default)
    {
        var programIds = StudentsOf(advisorUserId).Select(s => s.ProgramId);
        return await context.Programs.AsNoTracking().Where(p => programIds.Contains(p.ProgramId))
            .OrderBy(p => p.NameAr).ThenBy(p => p.ProgramId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentSemesterSummary>> GetSummariesAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default) =>
        await context.StudentSemesterSummaries.AsNoTracking().Include(s => s.Semester).Include(s => s.Standing)
            .Where(s => studentIds.Contains(s.StudentId)).OrderBy(s => s.Semester.StartDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(
        CancellationToken cancellationToken = default) =>
        await context.GradePublications.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Semester?> GetCurrentSemesterAsync(CancellationToken cancellationToken = default) =>
        context.Semesters.AsNoTracking().Where(s => s.Status != SemesterStatus.Planned)
            .OrderByDescending(s => s.Status == SemesterStatus.InProgress).ThenByDescending(s => s.StartDate)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(IReadOnlyList<UpcomingMeeting> Items, int TotalCount)> GetMeetingsAsync(
        int advisorUserId, DateTime from, DateTime to, int take, CancellationToken cancellationToken = default)
    {
        var students = StudentsOf(advisorUserId);
        var meetings = context.AdvisingMeetings.Where(m => m.Advisor.UserId == advisorUserId
            && m.Status == MeetingStatus.Scheduled && m.ScheduledAt >= from && m.ScheduledAt < to
            && students.Any(s => s.StudentId == m.StudentId));
        var total = await meetings.CountAsync(cancellationToken);
        return (await meetings.OrderBy(m => m.ScheduledAt).ThenBy(m => m.MeetingId).Take(take)
            .Select(m => new UpcomingMeeting(
                m.MeetingId, m.StudentId, m.Student.User.FullNameAr, m.Topic, m.Status, m.ScheduledAt!.Value,
                m.Location, m.MeetingMode))
            .ToListAsync(cancellationToken), total);
    }

    public async Task<IReadOnlyList<UnansweredWarning>> GetWarningsWithoutPlanAsync(
        int advisorUserId, CancellationToken cancellationToken = default)
    {
        var students = StudentsOf(advisorUserId);
        return await FollowUpWarnings
            .Where(w => students.Any(s => s.StudentId == w.StudentId)
                && !context.ImprovementPlans.Any(
                    p => p.StudentId == w.StudentId && p.Status == ImprovementPlanStatus.Active))
            .Select(w => new UnansweredWarning(w.StudentId, w.Student.User.FullNameAr, w.WarningNumber))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RecentRegistration>> GetRecentRegistrationsAsync(
        int advisorUserId, int take, CancellationToken cancellationToken = default)
    {
        // Ids grow with time, so the highest id is the student's latest request.
        var latest = RequestsOf(advisorUserId).GroupBy(r => r.StudentId).Select(g => g.Max(r => r.RequestId));
        return await context.RegistrationRequests.Where(r => latest.Contains(r.RequestId))
            .OrderByDescending(r => r.UpdatedAt ?? r.CreatedAt).ThenByDescending(r => r.RequestId).Take(take)
            .Select(r => new RecentRegistration(
                r.RequestId, r.StudentId, r.Student.StudentNumber, r.Student.User.FullNameAr,
                r.Student.Program!.NameAr, r.Student.AcademicLevel, r.SemesterId, r.Status, r.Mode,
                r.UpdatedAt ?? r.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountConfirmedRegistrationsAsync(
        int advisorUserId, DateTime since, CancellationToken cancellationToken = default) =>
        RequestsOf(advisorUserId).CountAsync(
            r => r.Status == RequestStatus.Confirmed && r.ConfirmedAt >= since, cancellationToken);

    /// <summary>The same rule as <see cref="StudentRepository.IsCurrentAdvisorAsync"/>, for all students at once.</summary>
    private IQueryable<Student> StudentsOf(int advisorUserId) => context.Students.Where(
        s => context.AdvisorAssignments.Any(a => a.StudentId == s.StudentId && a.EffectiveTo == null
            && a.Advisor.IsActive && a.Advisor.UserId == advisorUserId));

    private IQueryable<RegistrationRequest> RequestsOf(int advisorUserId)
    {
        var students = StudentsOf(advisorUserId);
        return context.RegistrationRequests.Where(r => students.Any(s => s.StudentId == r.StudentId));
    }

    private IQueryable<Student> NeedingFollowUp(IQueryable<Student> students, bool expected)
    {
        var (risks, warnings) = (FollowUpRisks, FollowUpWarnings);
        return students.Where(s => (risks.Any(r => r.StudentId == s.StudentId)
            || warnings.Any(w => w.StudentId == s.StudentId)) == expected);
    }

    private IQueryable<Student> Filter(IQueryable<Student> students, GetMyStudents filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = filter.Search.Trim();
            students = students.Where(s => s.User.FullNameAr.Contains(text) || s.User.FullNameEn!.Contains(text)
                || s.StudentNumber.Contains(text));
        }

        if (filter.Level is { } level)
        {
            students = students.Where(s => s.AcademicLevel == level);
        }

        if (filter.ProgramId is { } programId)
        {
            students = students.Where(s => s.ProgramId == programId);
        }

        if (filter.IsAtRisk is { } isAtRisk)
        {
            students = NeedingFollowUp(students, isAtRisk);
        }

        if (filter is { RiskType: null, RiskSeverity: null, RiskStatus: null })
        {
            return students;
        }

        var risks = filter.RiskStatus is { } status
            ? context.AcademicRisks.Where(r => r.Status == status)
            : FollowUpRisks;
        if (filter.RiskType is { } type)
        {
            risks = risks.Where(r => r.RiskType == type);
        }

        if (filter.RiskSeverity is { } severity)
        {
            risks = risks.Where(r => r.Severity == severity);
        }

        return students.Where(s => risks.Any(r => r.StudentId == s.StudentId));
    }

    private async Task<IReadOnlyList<AdvisedStudent>> ReadAsync(
        IQueryable<Student> students, CancellationToken cancellationToken)
    {
        var items = await students.AsNoTracking().Include(s => s.User).Include(s => s.Division).Include(s => s.Program)
            .ToListAsync(cancellationToken);
        var ids = items.Select(s => s.StudentId).ToList();
        var atRisk = await FollowUpRisks.Where(r => ids.Contains(r.StudentId)).Select(r => r.StudentId).Distinct()
            .ToListAsync(cancellationToken);
        var warnings = await FollowUpWarnings.Where(w => ids.Contains(w.StudentId)).GroupBy(w => w.StudentId)
            .Select(g => new { StudentId = g.Key, Number = g.Max(w => w.WarningNumber) })
            .ToDictionaryAsync(w => w.StudentId, w => (byte?)w.Number, cancellationToken);
        return
        [
            .. items.Select(s => new AdvisedStudent(
                s, atRisk.Contains(s.StudentId), warnings.GetValueOrDefault(s.StudentId))),
        ];
    }
}
