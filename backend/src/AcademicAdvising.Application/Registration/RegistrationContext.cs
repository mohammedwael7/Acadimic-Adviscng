using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

/// <summary>
/// Collects what the rules need to know. Registration and recommendations both start here, so they cannot
/// disagree about what a student may take.
/// </summary>
internal sealed class RegistrationContext(
    IRegistrationReader reader, IEnrollmentRepository enrollments, ICurriculumRepository curricula,
    IAcademicRuleRepository rules, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// The period a registration would use now, or null. With two open periods, a student who has courses gets
    /// the add/drop one, and a student without courses gets the other.
    /// </summary>
    public async Task<RegistrationPeriod?> FindOpenPeriodAsync(
        int? studentId, int? semesterId, CancellationToken cancellationToken)
    {
        var open = new List<RegistrationPeriod>();
        foreach (var period in await reader.GetOpenPeriodsAsync(semesterId, Now, cancellationToken))
        {
            if (IsOpen(period, await RulesOfAsync(null, period.SemesterId, cancellationToken)))
            {
                open.Add(period);
            }
        }

        if (open.Count == 0)
        {
            return null;
        }

        var sameSemester = open.Where(p => p.SemesterId == open[0].SemesterId).ToList();
        var hasCourses = studentId is not null
            && (await reader.GetRegisteredCreditsAsync(studentId.Value, open[0].SemesterId, cancellationToken)).Count > 0;
        return sameSemester.Find(p => p.PeriodType == PeriodType.AddDrop == hasCourses) ?? sameSemester[0];
    }

    /// <param name="student">The student.</param>
    /// <param name="semester">The semester to register for.</param>
    /// <param name="period">The period of the request. Null when there is none.</param>
    /// <param name="requestedCourseIds">Courses to know besides those of the plan.</param>
    /// <param name="cancellationToken">Cancels the queries.</param>
    public async Task<RegistrationFacts> ReadAsync(
        Student student, Semester semester, RegistrationPeriod? period, IEnumerable<int> requestedCourseIds,
        CancellationToken cancellationToken)
    {
        var (id, semesterId) = (student.StudentId, semester.SemesterId);
        var active = await RulesOfAsync(student.ProgramId, semesterId, cancellationToken);
        var curriculum = await curricula.GetForStudentAsync(id, cancellationToken);
        var standing = await reader.GetStandingAsync(id, semester, cancellationToken);
        return new()
        {
            Term = semester.Term,
            Period = period is null
                ? null
                : new(period.PeriodType, IsOpen(period, active), period.MinCredits, period.MaxCredits, period.MaxCourses),
            AcademicLevel = student.AcademicLevel,
            HasAdvisor = standing.HasAdvisor,
            Cgpa = standing.Cgpa,
            Standing = standing.Standing,
            Rules = active,
            Curriculum = curriculum,
            Courses = await reader.GetCoursesAsync(
                id, semester, [.. curriculum.Courses.Select(c => c.CourseId).Union(requestedCourseIds)],
                cancellationToken),
            PassedCourseIds = await enrollments.GetPassedCourseIdsAsync(id, cancellationToken),
            FailedCourseIds = await reader.GetFailedCourseIdsAsync(id, cancellationToken),
            AwaitedCourseIds = (await reader.GetKnownResultsAsync(
                id, student.ProgramId, semester, cancellationToken)).Awaited,
            RegisteredCredits = await reader.GetRegisteredCreditsAsync(id, semesterId, cancellationToken),
            Overrides = await reader.GetOverridesAsync(id, semesterId, Now, cancellationToken),
            SuggestedCourseIds = await reader.GetSuggestedCourseIdsAsync(id, semesterId, cancellationToken),
        };
    }

    private async Task<RuleSet> RulesOfAsync(int? programId, int semesterId, CancellationToken cancellationToken) =>
        new(await rules.GetActiveAsync(programId, semesterId, cancellationToken));

    /// <summary>Art. 15-1: whatever dates the period has, add/drop ends with the first week of the semester.</summary>
    private bool IsOpen(RegistrationPeriod period, RuleSet active) =>
        period.IsOpenAt(Now)
        && (period.PeriodType != PeriodType.AddDrop
            || period.Semester.WeekOf(DateOnly.FromDateTime(Now)) <= active.Int(AcademicRuleCodes.AddDropLastWeek));
}
