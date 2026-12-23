using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Recommendations;

/// <summary>
/// Keeps the stored plan of a student equal to what the rules say now. New results, a changed offering or a
/// closed semester replace it, and the old set stays as history (BR-REC-05).
/// </summary>
internal sealed class SystemPlan(
    RegistrationContext registration, IRegistrationReader reader, IRecommendationRepository recommendations,
    IRegistrationStore store, IUnitOfWork unitOfWork, TimeProvider clock)
{
    /// <returns>The active set, or null when there is nothing to suggest, and the facts behind it.</returns>
    public async Task<(CourseRecommendationSet? Set, RegistrationFacts Facts)> RefreshAsync(
        Student student, Semester semester, RegistrationPeriod? period, CancellationToken cancellationToken)
    {
        var (id, semesterId) = (student.StudentId, semester.SemesterId);
        var active = await recommendations.GetActiveAsync(id, semesterId, cancellationToken);
        var facts = await registration.ReadAsync(
            student, semester, period, active?.Items.Select(i => i.CourseId) ?? [], cancellationToken);

        // A semester that runs or is over is history: its own results must not change what was suggested for it.
        if (student.Status != StudentStatus.Active || (semester.Status != SemesterStatus.Planned && period is null))
        {
            return (active, facts);
        }

        var results = await reader.GetKnownResultsAsync(id, student.ProgramId, semester, cancellationToken);
        var plan = RecommendationPlanner.Plan(
            facts with { PassedCourseIds = results.Passed, FailedCourseIds = results.Failed },
            await recommendations.GetCourseTermsAsync(id, cancellationToken), results.Awaited);
        if (!IsSame(active, plan))
        {
            await unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                // Two requests at the same time must not leave two active sets.
                await store.LockStudentAsync(id, token);
                active = await recommendations.GetActiveAsync(id, semesterId, token);
                if (!IsSame(active, plan))
                {
                    active = Replace(active, plan, id, semesterId);
                    await unitOfWork.SaveChangesAsync(token);
                }
            }, cancellationToken);
        }

        return (active, facts);
    }

    private CourseRecommendationSet? Replace(
        CourseRecommendationSet? active, IReadOnlyList<PlannedCourse> plan, int studentId, int semesterId)
    {
        active?.Supersede();
        if (plan.Count == 0)
        {
            return null;
        }

        var set = new CourseRecommendationSet(studentId, semesterId, clock.GetUtcNow().UtcDateTime);
        for (var i = 0; i < plan.Count; i++)
        {
            set.AddItem(plan[i].CourseId, plan[i].Kind, (byte)(i + 1), plan[i].ReasonCode, plan[i].ReasonText);
        }

        recommendations.Add(set);
        return set;
    }

    private static bool IsSame(CourseRecommendationSet? active, IReadOnlyList<PlannedCourse> plan) =>
        (active?.Items ?? []).OrderBy(i => i.Priority)
            .Select(i => new PlannedCourse(i.CourseId, i.Kind, i.ReasonCode, i.ReasonText ?? "")).SequenceEqual(plan);
}
