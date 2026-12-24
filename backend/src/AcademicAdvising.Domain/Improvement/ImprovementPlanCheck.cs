using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Domain.Improvement;

/// <param name="CourseId">The course.</param>
/// <param name="Change">Null for a step about a course that the system already suggests.</param>
public sealed record CourseStep(int CourseId, PlanChange? Change);

/// <summary>
/// Compares the course steps of one semester with the system's plan (Business Rules, section 9.4). The advisor
/// decides what helps the student. This only refuses what the student could not register.
/// </summary>
public static class ImprovementPlanCheck
{
    public const string ChangeLimit = "PLAN_CHANGE_LIMIT";
    public const string DuplicateChange = "DUPLICATE_CHANGE";
    public const string NotInSystemPlan = "NOT_IN_SYSTEM_PLAN";
    public const string AlreadyInSystemPlan = "ALREADY_IN_SYSTEM_PLAN";

    /// <param name="facts">The student in the semester. Only published results belong here.</param>
    /// <param name="systemPlan">The courses that the system suggests for the semester.</param>
    /// <param name="steps">The steps of the semester that name a course.</param>
    /// <param name="others">
    /// The changes of the student's other active plans in the semester. They share the limit, or several plans
    /// together could replace the whole term.
    /// </param>
    /// <param name="maxPerChange">The IMPROVEMENT_PLAN_MAX_COURSES rule, for each kind of change (BR-IMP-06).</param>
    /// <returns>What is wrong, and nothing when all is well.</returns>
    public static IReadOnlyList<RuleFinding> Check(
        RegistrationFacts facts, IReadOnlyCollection<int> systemPlan, IReadOnlyList<CourseStep> steps,
        IReadOnlyList<CourseStep> others, int maxPerChange)
    {
        // Two plans may ask for the same change. It counts once.
        List<CourseStep> together = [.. steps, .. others.Except(steps)];
        facts = RecommendationPlanner.WithoutRegistration(facts);
        List<RuleFinding> problems =
        [
            .. Limits(together, maxPerChange), .. Duplicates(facts, together), .. Differences(facts, systemPlan, steps),
        ];
        return problems.Count > 0 ? problems : [.. Load(facts, Apply(systemPlan, others), Apply(systemPlan, together))];
    }

    private static IEnumerable<RuleFinding> Limits(IReadOnlyList<CourseStep> steps, int max)
    {
        if (Of(steps, PlanChange.Added).Count > max)
        {
            yield return Fail(ChangeLimit, $"خطط التحسين النشطة تضيف {max} مقررات على الأكثر إلى خطة الفصل");
        }

        if (Of(steps, PlanChange.Removed).Count > max)
        {
            yield return Fail(ChangeLimit, $"خطط التحسين النشطة تحذف {max} مقررات على الأكثر من خطة الفصل");
        }
    }

    private static IEnumerable<RuleFinding> Duplicates(RegistrationFacts facts, IReadOnlyList<CourseStep> steps) =>
        steps.Where(s => s.Change is not null).GroupBy(s => s.CourseId).Where(g => g.Count() > 1)
            .Select(g => Fail(DuplicateChange, $"المقرر {facts.CodeOf(g.Key)} له أكثر من تغيير في نفس الفصل", g.Key));

    private static IEnumerable<RuleFinding> Differences(
        RegistrationFacts facts, IReadOnlyCollection<int> systemPlan, IReadOnlyList<CourseStep> steps)
    {
        foreach (var (id, change) in steps.Distinct())
        {
            var isSuggested = systemPlan.Contains(id);
            if (change != PlanChange.Added)
            {
                if (!isSuggested)
                {
                    yield return Fail(NotInSystemPlan,
                        $"المقرر {facts.CodeOf(id)} ليس في خطة النظام لهذا الفصل"
                        + (change is null ? ". حدد أنه مقرر مضاف" : ""), id);
                }
            }
            else if (isSuggested)
            {
                yield return Fail(AlreadyInSystemPlan,
                    $"المقرر {facts.CodeOf(id)} موجود بالفعل في خطة النظام لهذا الفصل", id);
            }
            else if (facts.AwaitedCourseIds.Contains(id))
            {
                yield return Fail(RegistrationRuleCodes.NotAvailableNow,
                    $"نتيجة المقرر {facts.CodeOf(id)} لم تُنشر بعد", id);
            }
            else
            {
                foreach (var problem in RegistrationRules.CheckCourse(facts, id)
                    .Where(f => f.Severity == ValidationSeverity.Fail))
                {
                    yield return problem;
                }
            }
        }
    }

    /// <summary>The whole semester after the changes. What was wrong before them is not new.</summary>
    private static IEnumerable<RuleFinding> Load(
        RegistrationFacts facts, IEnumerable<int> coursesBefore, IEnumerable<int> coursesAfter)
    {
        // An awaited course may turn out passed, so it already takes its place, as in the system's plan.
        var hoped = facts with { PassedCourseIds = facts.PassedCourseIds.Union(facts.AwaitedCourseIds).ToHashSet() };
        var before = RegistrationRules.Check(hoped, coursesBefore);
        var after = RegistrationRules.Check(hoped, coursesAfter);
        return after.Findings.Except(before.Findings).Where(f => f.Severity == ValidationSeverity.Fail
            && f.RuleCode is not (RegistrationRuleCodes.NoAdvisor or RegistrationRuleCodes.PeriodOpen)
            && (f.RuleCode != RegistrationRuleCodes.CreditMin || after.TotalCredits < before.TotalCredits));
    }

    private static IEnumerable<int> Apply(IEnumerable<int> courses, IReadOnlyList<CourseStep> steps) =>
        courses.Except(Of(steps, PlanChange.Removed)).Union(Of(steps, PlanChange.Added));

    private static List<int> Of(IReadOnlyList<CourseStep> steps, PlanChange change) =>
        [.. steps.Where(s => s.Change == change).Select(s => s.CourseId).Distinct()];

    private static RuleFinding Fail(string code, string message, int? courseId = null) =>
        new(code, ValidationSeverity.Fail, message, courseId);
}
