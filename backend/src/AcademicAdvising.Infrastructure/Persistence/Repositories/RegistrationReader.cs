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
        int studentId, Semester semester, IReadOnlyCollection<int> courseIds,
        CancellationToken cancellationToken = default)
    {
        // The catalog is only a reference: the regulations give the same course other hours and prerequisites in
        // other plans.
        var planIds = (await CurrentPlans.OfAsync(context, [studentId], cancellationToken))[studentId].ToList();
        var planned = (await context.StudyPlanCourses.AsNoTracking().Include(c => c.Prerequisites)
            .Where(c => planIds.Contains(c.StudyPlanId) && courseIds.Contains(c.CourseId))
            .ToListAsync(cancellationToken)).ToLookup(c => c.CourseId);

        var known = courseIds
            .Union(planned.SelectMany(p => p).SelectMany(c => c.Prerequisites).Select(p => p.PrerequisiteCourseId))
            .ToList();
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
            c.CourseId, c.CourseCode, c.TitleAr, planned[c.CourseId].FirstOrDefault()?.CreditHours ?? c.CreditHours,
            offers.TryGetValue(c.CourseId, out var offer)
                ? new(offer.OfferingId, offer.Capacity is { } seats ? Math.Max(0, seats - offer.Taken) : null,
                    offer.SummerOnlyForRetake)
                : null,
            [
                .. planned[c.CourseId].SelectMany(p => p.Prerequisites.GroupBy(r => r.GroupNo))
                    .Select(oneOf => oneOf.Select(r => r.PrerequisiteCourseId).ToList()),
            ],
            planned[c.CourseId].Select(p => p.UnknownPrerequisites).FirstOrDefault(codes => codes is not null)));
    }

    public async Task<IReadOnlySet<int>> GetFailedCourseIdsAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.Enrollments.Where(e => e.StudentId == studentId && e.Grade != null && !e.Grade.IsPassing)
            .Select(e => e.CourseId).ToHashSetAsync(cancellationToken);

    public async Task<KnownResults> GetKnownResultsAsync(
        int studentId, int? programId, Semester semester, CancellationToken cancellationToken = default)
    {
        var attempts = await context.Enrollments
            .Where(e => e.StudentId == studentId && e.Status != EnrollmentStatus.Dropped)
            .Select(e => new
            {
                e.CourseId,
                IsEarlier = e.Semester.StartDate < semester.StartDate,
                Passed = e.Grade == null ? (bool?)null : e.Grade.IsPassing,

                // A row for the student's own program says more than the row for every program, so it wins.
                IsPublished = context.GradePublications
                    .Where(p => p.SemesterId == e.SemesterId && p.ResultType == ResultType.Final
                        && (p.ProgramId == null || p.ProgramId == programId))
                    .OrderBy(p => p.ProgramId == null ? 1 : 0).Select(p => p.IsPublished).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var known = attempts.Where(a => a.IsPublished && a.Passed is not null).ToList();
        var passed = known.Where(a => a.Passed == true).Select(a => a.CourseId).ToHashSet();
        return new(
            passed, known.Where(a => a.Passed == false).Select(a => a.CourseId).ToHashSet(),
            attempts.Except(known).Where(a => a.IsEarlier && !passed.Contains(a.CourseId))
                .Select(a => a.CourseId).ToHashSet());
    }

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
