using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Streaming;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class StreamingRepository(AppDbContext context) : IStreamingRepository
{
    public Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default) =>
        context.Semesters.SingleOrDefaultAsync(s => s.SemesterId == semesterId, cancellationToken);

    public Task<Semester?> GetSummerAsync(string academicYear, CancellationToken cancellationToken = default) =>
        context.Semesters.SingleOrDefaultAsync(
            s => s.AcademicYear == academicYear && s.Term == Term.Summer, cancellationToken);

    public async Task<Semester?> GetCurrentRoundAsync(CancellationToken cancellationToken = default)
    {
        var year = await context.Semesters.Where(s => s.Status != SemesterStatus.Planned)
            .OrderByDescending(s => s.StartDate).Select(s => s.AcademicYear).FirstOrDefaultAsync(cancellationToken);
        return year is null ? null : await GetSummerAsync(year, cancellationToken);
    }

    public Task<Semester?> GetSemesterAfterAsync(Semester round, CancellationToken cancellationToken = default) =>
        context.Semesters.Where(s => s.Term == Term.First && s.StartDate > round.StartDate)
            .OrderBy(s => s.StartDate).FirstOrDefaultAsync(cancellationToken);

    public async Task LockRoundAsync(int roundSemesterId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a row needs a transaction.");
        }

        await context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM [Semesters] WITH (UPDLOCK, ROWLOCK) WHERE [SemesterId] = {roundSemesterId}",
            cancellationToken);
    }

    public Task<bool> IsDecidedAsync(int roundSemesterId, CancellationToken cancellationToken = default) =>
        context.StudentProgramChoices.AnyAsync(
            c => c.RoundSemesterId == roundSemesterId && c.DecidedAt != null, cancellationToken);

    public async Task<IReadOnlyList<StudentProgramChoice>> GetRoundChoicesAsync(
        int roundSemesterId, CancellationToken cancellationToken = default) =>
        await context.StudentProgramChoices.Include(c => c.Student)
            .Where(c => c.RoundSemesterId == roundSemesterId)
            .OrderBy(c => c.StudentId).ThenBy(c => c.PreferenceOrder).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StreamingCandidate>> GetCandidatesAsync(
        Semester round, CancellationToken cancellationToken = default)
    {
        var students = await context.Students
            .Where(s => s.Status == StudentStatus.Active && s.ProgramId == null)
            .Select(s => new
            {
                s.StudentId,
                Cgpa = context.StudentSemesterSummaries
                    .Where(m => m.StudentId == s.StudentId && m.Semester.StartDate <= round.StartDate)
                    .OrderByDescending(m => m.Semester.StartDate).Select(m => m.CumulativeGpa).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var passed = context.Enrollments.Where(e =>
            e.Semester.Status == SemesterStatus.Closed && e.Semester.StartDate <= round.StartDate
            && e.Student.Status == StudentStatus.Active && e.Student.ProgramId == null);
        var progress = await ProgressAsync(passed, cancellationToken);
        return [.. students.Select(s => new StreamingCandidate(
            s.StudentId, s.Cgpa, progress.GetValueOrDefault(s.StudentId, Level1Progress.None)))];
    }

    public async Task<IReadOnlyList<StreamingProgram>> GetProgramsAsync(CancellationToken cancellationToken = default) =>
        await context.Programs.OrderBy(p => p.ProgramId)
            .Select(p => new StreamingProgram(p.ProgramId, p.Code, p.NameAr, p.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> CountStartedAsync(
        DateOnly programStart, CancellationToken cancellationToken = default) =>
        await context.StudentStudyPlans
            .Where(p => p.EffectiveFrom == programStart && p.StudyPlan.ProgramId != null)
            .GroupBy(p => p.StudyPlan.ProgramId!.Value).Select(g => new { ProgramId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.ProgramId, g => g.Count, cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> GetProgramPlansAsync(
        DateOnly date, CancellationToken cancellationToken = default)
    {
        var plans = await (
            from plan in context.StudyPlans
            join semester in context.Semesters on plan.EffectiveFromSemesterId equals semester.SemesterId
            where plan.Status == StudyPlanStatus.Active && plan.ProgramId != null && semester.StartDate <= date
            orderby semester.StartDate descending, plan.VersionNo descending
            select new { ProgramId = plan.ProgramId!.Value, plan.StudyPlanId }).ToListAsync(cancellationToken);
        return plans.DistinctBy(p => p.ProgramId).ToDictionary(p => p.ProgramId, p => p.StudyPlanId);
    }

    public async Task<IReadOnlyList<StudentStudyPlan>> GetCurrentPlansAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default) =>
        await context.StudentStudyPlans.Where(p => studentIds.Contains(p.StudentId) && p.EffectiveTo == null)
            .ToListAsync(cancellationToken);

    public void Add(StudentStudyPlan plan) => context.StudentStudyPlans.Add(plan);

    public async Task<IReadOnlyList<StreamingProgram>> GetProgramsOfDivisionAsync(
        int divisionId, CancellationToken cancellationToken = default) =>
        await context.ProgramDivisions.Where(d => d.DivisionId == divisionId && d.Program.IsActive)
            .OrderBy(d => d.ProgramId)
            .Select(d => new StreamingProgram(d.ProgramId, d.Program.Code, d.Program.NameAr, d.Program.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<Level1Progress> GetPublishedProgressAsync(
        int studentId, CancellationToken cancellationToken = default)
    {
        var published = context.Enrollments.Where(e => e.StudentId == studentId
            && context.GradePublications.Any(p => p.SemesterId == e.SemesterId && p.IsPublished
                && p.ResultType == ResultType.Final
                && (p.ProgramId == null || p.ProgramId == e.Student.ProgramId)));
        return (await ProgressAsync(published, cancellationToken)).GetValueOrDefault(studentId, Level1Progress.None);
    }

    public async Task<IReadOnlyList<StudentProgramChoice>> GetChoicesAsync(
        int studentId, int roundSemesterId, CancellationToken cancellationToken = default) =>
        await context.StudentProgramChoices
            .Where(c => c.StudentId == studentId && c.RoundSemesterId == roundSemesterId)
            .OrderBy(c => c.PreferenceOrder).ToListAsync(cancellationToken);

    public Task<Semester?> GetLatestRoundAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.Semesters
            .Where(s => context.StudentProgramChoices.Any(
                c => c.StudentId == studentId && c.RoundSemesterId == s.SemesterId))
            .OrderByDescending(s => s.StartDate).FirstOrDefaultAsync(cancellationToken);

    public void Add(StudentProgramChoice choice) => context.StudentProgramChoices.Add(choice);

    public void Remove(StudentProgramChoice choice) => context.StudentProgramChoices.Remove(choice);

    public async Task<IReadOnlyList<DecidedChoice>> GetUnresolvedAsync(
        int advisorUserId, CancellationToken cancellationToken = default) => await (
            from choice in context.StudentProgramChoices.AsNoTracking()
            join round in context.Semesters on choice.RoundSemesterId equals round.SemesterId
            where choice.Student.ProgramId == null && choice.Student.Status == StudentStatus.Active
            where context.AdvisorAssignments.Any(a => a.StudentId == choice.StudentId && a.EffectiveTo == null
                && a.Advisor.IsActive && a.Advisor.UserId == advisorUserId)

            // Untouched choices alone mean that the round waits, or that the student was not eligible.
            where context.StudentProgramChoices.Any(c => c.StudentId == choice.StudentId
                && c.RoundSemesterId == choice.RoundSemesterId && c.DecidedAt != null)
            orderby choice.PreferenceOrder
            select new DecidedChoice(
                choice, choice.Student.UserId, choice.Student.User.FullNameAr, choice.Program.NameAr,
                round.AcademicYear, round.StartDate)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, DateTime>> GetNoticeTimesAsync(
        IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken = default) =>
        await context.Notifications
            .Where(n => n.Channel == NotificationChannel.InApp && dedupKeys.Contains(n.DedupKey!))
            .ToDictionaryAsync(n => n.DedupKey!, n => n.CreatedAt, cancellationToken);

    /// <summary>The passed Level 1 courses of each student's division plan. A retaken course counts once.</summary>
    private async Task<Dictionary<int, Level1Progress>> ProgressAsync(
        IQueryable<Enrollment> enrollments, CancellationToken cancellationToken)
    {
        var passed = await (
            from enrollment in enrollments
            where enrollment.Status == EnrollmentStatus.Completed && enrollment.Grade!.IsPassing
            join assigned in context.StudentStudyPlans on enrollment.StudentId equals assigned.StudentId
            where assigned.StudyPlan.DivisionId != null
            join course in context.StudyPlanCourses
                on new { assigned.StudyPlanId, enrollment.CourseId } equals new { course.StudyPlanId, course.CourseId }
            where course.RecommendedLevel == 1 && course.Category.Code != CurriculumMap.UniversityCategory
            select new { enrollment.StudentId, enrollment.CourseId, course.Course.CreditHours })
            .Distinct().ToListAsync(cancellationToken);
        return passed.GroupBy(p => p.StudentId)
            .ToDictionary(g => g.Key, g => new Level1Progress(g.Count(), g.Sum(p => p.CreditHours)));
    }
}
