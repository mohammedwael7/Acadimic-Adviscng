using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Recommendations;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>
/// Checks the courses of a plan against the student's eligibility and the system's plan (BR-IMP-02, BR-IMP-06).
/// Call it before the transaction, because reading the system's plan may store a newer one.
/// </summary>
internal sealed class PlanStepChecker(
    IRegistrationReader reader, RegistrationContext registration, SystemPlan systemPlan,
    ICurriculumRepository curricula, IRiskRepository risks, IImprovementPlanRepository plans, TimeProvider clock)
{
    /// <param name="student">The student.</param>
    /// <param name="steps">The steps to save.</param>
    /// <param name="stored">
    /// The steps the plan already has. A semester whose courses stay the same is not checked again, because what
    /// was right when it was written may have been registered or passed since.
    /// </param>
    /// <param name="others">The changes in the student's other active plans.</param>
    /// <param name="cancellationToken">Cancels the queries.</param>
    /// <returns>The limit of course changes for each semester.</returns>
    public async Task<Result<IReadOnlyDictionary<int, int>>> CheckAsync(
        Student student, IReadOnlyList<PlanStep> steps, IReadOnlyList<PlanStep> stored,
        IReadOnlyList<PlannedChange> others, CancellationToken cancellationToken)
    {
        var limits = new Dictionary<int, int>();
        var problems = new List<RuleFinding>();
        var (old, wanted) = (Courses(stored), Courses(steps));

        // A semester that loses all its steps changes too.
        var targets = wanted.Select(g => g.Key).Union(old.Select(g => g.Key)).ToList();
        var over = await plans.GetRegistrationOverAsync(
            [.. targets.OfType<int>()], clock.GetUtcNow().UtcDateTime, cancellationToken);
        foreach (var target in targets)
        {
            var courses = wanted[target].ToList();
            var isSame = courses.ToHashSet().SetEquals(old[target]);
            if (target is not { } semesterId)
            {
                problems.AddRange(isSame ? [] : await CheckWithoutSemesterAsync(student, courses, cancellationToken));
                continue;
            }

            limits[semesterId] = int.MaxValue;
            if (isSame)
            {
                continue;
            }

            if (await reader.GetSemesterAsync(semesterId, cancellationToken) is not { } semester)
            {
                return Error.Validation([new("targetSemesterId", "الفصل المستهدف غير موجود")]);
            }

            if (semester.Status == SemesterStatus.Closed)
            {
                problems.Add(new("SEMESTER_CLOSED", ValidationSeverity.Fail, "الفصل المستهدف مغلق"));
                continue;
            }

            if (over.Contains(semesterId))
            {
                problems.Add(new("REGISTRATION_CLOSED", ValidationSeverity.Fail,
                    "انتهى موعد التسجيل للفصل المستهدف، فلا يمكن تغيير مقرراته في الخطة"));
                continue;
            }

            var period = await registration.FindOpenPeriodAsync(student.StudentId, semesterId, cancellationToken);
            var (set, facts) = await systemPlan.RefreshAsync(student, semester, period, cancellationToken);
            var results = await reader.GetKnownResultsAsync(
                student.StudentId, student.ProgramId, semester, cancellationToken);
            limits[semesterId] = facts.Rules.Int(AcademicRuleCodes.ImprovementPlanMaxCourses);
            problems.AddRange(ImprovementPlanCheck.Check(
                facts with { PassedCourseIds = results.Passed, FailedCourseIds = results.Failed },
                [.. (set?.Items ?? []).Select(i => i.CourseId)], courses,
                [.. others.Where(c => c.SemesterId == semesterId).Select(c => new CourseStep(c.CourseId, c.Change))],
                limits[semesterId]));
        }

        return problems.Count == 0
            ? limits
            : Error.RuleViolation("لا يمكن حفظ خطة التحسين",
                [.. problems.Distinct().Select(p => new RuleViolation(p.RuleCode, p.Severity, p.Message))]);
    }

    /// <summary>Without a semester there is no plan to compare with, so only what is always true is checked.</summary>
    private async Task<IEnumerable<RuleFinding>> CheckWithoutSemesterAsync(
        Student student, IEnumerable<CourseStep> steps, CancellationToken cancellationToken)
    {
        var curriculum = (await curricula.GetForStudentAsync(student.StudentId, cancellationToken)).Courses
            .Select(c => c.CourseId).ToHashSet();
        var passed = await risks.GetSemesterToCheckAsync(cancellationToken) is { } semester
            ? (await reader.GetKnownResultsAsync(student.StudentId, student.ProgramId, semester, cancellationToken)).Passed
            : new HashSet<int>();
        return
        [
            .. from step in steps
               let id = step.CourseId
               where !curriculum.Contains(id) || passed.Contains(id)
               select curriculum.Contains(id)
                   ? new RuleFinding(
                       RegistrationRuleCodes.AlreadyPassed, ValidationSeverity.Fail, "الطالب اجتاز مقررًا في الخطوات من قبل", id)
                   : new RuleFinding(RegistrationRuleCodes.InCurriculum, ValidationSeverity.Fail,
                       "مقرر في الخطوات ليس في خطة الطالب الدراسية", id),
        ];
    }

    private static ILookup<int?, CourseStep> Courses(IEnumerable<PlanStep> steps) =>
        steps.Where(s => s.CourseId is not null)
            .ToLookup(s => s.TargetSemesterId, s => new CourseStep(s.CourseId!.Value, s.ChangeType));
}
