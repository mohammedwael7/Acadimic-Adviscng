using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration.Rules;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class RegistrationReader(AppDbContext context) : IRegistrationReader
{
    public async Task<IReadOnlyList<RegistrationPeriod>> GetOpenPeriodsAsync(
        int? semesterId, DateTime now, CancellationToken cancellationToken = default) =>
        await context.RegistrationPeriods.AsNoTracking().Include(p => p.Semester)
            .Where(p => p.State == PeriodState.Open && p.ScheduledOpenAt <= now && p.ScheduledCloseAt > now
                && (semesterId == null || p.SemesterId == semesterId))
            .OrderBy(p => p.ScheduledOpenAt).ThenBy(p => p.PeriodId)
            .ToListAsync(cancellationToken);

    public Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default) =>
        context.Semesters.AsNoTracking().SingleOrDefaultAsync(s => s.SemesterId == semesterId, cancellationToken);

    public Task<Semester?> GetRunningSemesterAsync(CancellationToken cancellationToken = default) =>
        context.Semesters.AsNoTracking().Where(s => s.Status == SemesterStatus.InProgress)
            .OrderByDescending(s => s.StartDate).FirstOrDefaultAsync(cancellationToken);

    public async Task<StudentStandingFacts> GetStandingAsync(
        int studentId, Semester semester, CancellationToken cancellationToken = default)
    {
        var last = await context.StudentSemesterSummaries.AsNoTracking()
            .Where(s => s.StudentId == studentId && s.Semester.StartDate < semester.StartDate)
            .OrderByDescending(s => s.Semester.StartDate)
            .Select(s => new { s.CumulativeGpa, s.StandingCode })
            .FirstOrDefaultAsync(cancellationToken);
        var hasAdvisor = await context.AdvisorAssignments
            .AnyAsync(a => a.StudentId == studentId && a.EffectiveTo == null, cancellationToken);
        return new(hasAdvisor, last?.CumulativeGpa, last?.StandingCode);
    }

    public async Task<IReadOnlyDictionary<int, CourseFacts>> GetCoursesAsync(
        Semester semester, IReadOnlyCollection<int> courseIds, CancellationToken cancellationToken = default)
    {
        // The dates decide, because an ended prerequisite still applies up to its last semester.
        var prerequisites = await (
            from required in context.CoursePrerequisites
            join start in context.Semesters on required.EffectiveFromSemesterId equals start.SemesterId
            join end in context.Semesters on required.EffectiveToSemesterId equals end.SemesterId into ends
            from last in ends.DefaultIfEmpty()
            where courseIds.Contains(required.CourseId) && start.StartDate <= semester.StartDate
                && (last == null || last.StartDate >= semester.StartDate)
            select new { required.CourseId, required.PrerequisiteCourseId }).ToListAsync(cancellationToken);
        var requires = prerequisites.ToLookup(p => p.CourseId, p => p.PrerequisiteCourseId);

        var known = courseIds.Union(prerequisites.Select(p => p.PrerequisiteCourseId)).ToList();
        var courses = await context.Courses.AsNoTracking().Where(c => known.Contains(c.CourseId))
            .Select(c => new { c.CourseId, c.CourseCode, c.TitleAr, c.CreditHours }).ToListAsync(cancellationToken);
        var offers = await context.CourseOfferings.AsNoTracking()
            .Where(o => o.SemesterId == semester.SemesterId && o.IsActive && known.Contains(o.CourseId))
            .Select(o => new
            {
                o.CourseId,
                o.OfferingId,
                o.Capacity,
                o.SummerOnlyForRetake,
                Taken = context.Enrollments.Count(
                    e => e.OfferingId == o.OfferingId && e.Status != EnrollmentStatus.Dropped),
            })
            .ToDictionaryAsync(o => o.CourseId, cancellationToken);
        return courses.ToDictionary(c => c.CourseId, c => new CourseFacts(
            c.CourseId, c.CourseCode, c.TitleAr, c.CreditHours,
            offers.TryGetValue(c.CourseId, out var offer)
                ? new(offer.OfferingId, offer.Capacity is { } seats ? Math.Max(0, seats - offer.Taken) : null,
                    offer.SummerOnlyForRetake)
                : null,
            [.. requires[c.CourseId].Distinct()]));
    }

    public async Task<IReadOnlySet<int>> GetFailedCourseIdsAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.Enrollments.Where(e => e.StudentId == studentId && e.Grade != null && !e.Grade.IsPassing)
            .Select(e => e.CourseId).ToHashSetAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<int, byte>> GetRegisteredCreditsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        await Registered(studentId, semesterId)
            .ToDictionaryAsync(e => e.CourseId, e => e.CreditHoursAtEnrollment, cancellationToken);

    public async Task<IReadOnlyList<RegisteredCourse>> GetRegisteredCoursesAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        await Registered(studentId, semesterId).OrderBy(e => e.Course.CourseCode)
            .Select(e => new RegisteredCourse(
                e.CourseId, e.Course.CourseCode, e.Course.TitleAr, e.CreditHoursAtEnrollment,
                e.Offering == null ? null : e.Offering.InstructorName, e.SectionCode))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RuleOverride>> GetOverridesAsync(
        int studentId, int semesterId, DateTime now, CancellationToken cancellationToken = default) =>
        await context.RuleOverrides
            .Where(o => o.StudentId == studentId && o.SemesterId == semesterId)
            .Where(o => (o.Status == OverrideStatus.Active && (o.ExpiresAt == null || o.ExpiresAt > now))
                || (o.Status == OverrideStatus.Used
                    && Registered(studentId, semesterId).Any(e => e.OverrideId == o.OverrideId)))

            // An exception already in use comes first, so that a new one is not spent on the same courses.
            .OrderBy(o => o.Status == OverrideStatus.Used ? 0 : 1).ThenBy(o => o.OverrideId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<int>?> GetSuggestedCourseIdsAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default)
    {
        var plan = await context.CourseRecommendationSets.AsNoTracking().Include(s => s.Items)
            .Where(s => s.StudentId == studentId && s.SemesterId == semesterId
                && s.Status == RecommendationSetStatus.Active)
            .OrderByDescending(s => s.GeneratedAt).FirstOrDefaultAsync(cancellationToken);
        if (plan is null)
        {
            return null;
        }

        var improvement = await (
            from own in context.ImprovementPlans
            join step in context.ImprovementPlanItems on own.ImprovementPlanId equals step.ImprovementPlanId
            where own.StudentId == studentId && own.Status == ImprovementPlanStatus.Active && step.CourseId != null
                && step.ChangeType != PlanChange.Removed
                && (step.TargetSemesterId == null || step.TargetSemesterId == semesterId)
            select step.CourseId!.Value).ToListAsync(cancellationToken);
        return plan.Items.Select(i => i.CourseId).Concat(improvement).ToHashSet();
    }

    private IQueryable<Enrollment> Registered(int studentId, int semesterId) => context.Enrollments.Where(
        e => e.StudentId == studentId && e.SemesterId == semesterId && e.Status != EnrollmentStatus.Dropped);
}
