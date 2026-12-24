using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Domain.Recommendations;

/// <param name="CourseId">The course.</param>
/// <param name="Kind">In the summer it is always Summer, and the reason tells the rest.</param>
/// <param name="ReasonCode">A code of <see cref="RecommendationReasonCodes"/>.</param>
/// <param name="ReasonText">Arabic, for the student.</param>
public sealed record PlannedCourse(int CourseId, RecommendationKind Kind, string ReasonCode, string ReasonText);

/// <summary>
/// Chooses the courses of the system's plan (Business Rules, section 5). It only orders what the registration
/// rules allow, so a course that cannot be registered is never suggested (BR-REC-01). The order is a design
/// choice, not a text of the regulations: retakes, then what holds other courses back, then the required
/// courses, then the choices.
/// </summary>
public static class RecommendationPlanner
{
    private const int NamedCourses = 5;

    /// <summary>These are about the moment of registration or the whole load, not about the chosen courses.</summary>
    private static readonly string[] NotAboutTheChoice =
        [RegistrationRuleCodes.NoAdvisor, RegistrationRuleCodes.PeriodOpen, RegistrationRuleCodes.CreditMin];

    /// <param name="facts">The student in the semester. Only published results belong here.</param>
    /// <param name="terms">The term of a course in the plan, 1 or 2. A course without one is left out.</param>
    /// <param name="awaitedCourseIds">Courses taken before this semester whose result is not known yet.</param>
    /// <returns>The most important course first.</returns>
    public static IReadOnlyList<PlannedCourse> Plan(
        RegistrationFacts facts, IReadOnlyDictionary<int, byte> terms, IReadOnlySet<int> awaitedCourseIds)
    {
        facts = WithoutRegistration(facts);

        // An awaited course may turn out passed, so it already takes its place in a choice.
        var hoped = facts with { PassedCourseIds = facts.PassedCourseIds.Union(awaitedCourseIds).ToHashSet() };
        var planned = facts.Curriculum.Courses.DistinctBy(c => c.CourseId).ToList();
        var eligible = planned
            .Where(c => !awaitedCourseIds.Contains(c.CourseId)
                && RegistrationRules.CheckCourse(facts, c.CourseId).All(f => f.Severity != ValidationSeverity.Fail))
            .ToList();
        var opened = OpenedCourses(hoped, eligible.Select(c => c.CourseId).ToHashSet());
        var candidates = eligible
            .Select(c => (Course: c, Term: terms.GetValueOrDefault(c.CourseId),
                Opens: opened.GetValueOrDefault(c.CourseId) ?? []))
            .Select(c => (c.Course, c.Term, c.Opens, Choice: Describe(facts, c.Course, c.Term, c.Opens)))
            .Where(c => c.Choice is not null)
            .OrderBy(c => c.Choice!.Value.Rank).ThenByDescending(c => c.Opens.Count)
            .ThenBy(c => c.Course.Level ?? byte.MaxValue).ThenBy(c => c.Term)
            .ThenBy(c => facts.CodeOf(c.Course.CourseId), StringComparer.Ordinal)
            .Select(c => c.Choice!.Value.Course).ToList();

        var plan = Fill(hoped, [], candidates.Select(c => c.CourseId));
        var important = planned.Where(c => c.ElectiveGroupId is null).Select(c => c.CourseId).Union(opened.Keys).ToHashSet();
        plan = LongEnough(hoped, plan, [.. candidates.Select(c => c.CourseId)], important) ?? plan;
        return [.. candidates.Where(c => plan.Contains(c.CourseId))];
    }

    /// <summary>Adds every course that still fits, in this order.</summary>
    private static List<int> Fill(RegistrationFacts facts, IEnumerable<int> start, IEnumerable<int> courseIds)
    {
        var plan = start.ToList();
        foreach (var id in courseIds)
        {
            if (!plan.Contains(id) && Fits(facts, [.. plan, id]))
            {
                plan.Add(id);
            }
        }

        return plan;
    }

    /// <summary>
    /// A student with a low average must take exactly 14 hours, and courses of 2 and 3 hours can stop at 13. Then
    /// one course gives way to a longer one, the last of the order first. A choice never takes the place of an
    /// important course, so the hours do not delay what the student must finish.
    /// </summary>
    /// <param name="facts">The student in the semester.</param>
    /// <param name="plan">The plan in the normal order.</param>
    /// <param name="candidates">Every course that has a reason to be taken now, the most important first.</param>
    /// <param name="important">The required courses, and the choices that a required course waits for.</param>
    /// <returns>Null when the plan needs no change or no exchange helps.</returns>
    private static List<int>? LongEnough(
        RegistrationFacts facts, List<int> plan, IReadOnlyList<int> candidates, HashSet<int> important)
    {
        if (plan.Count == 0 || ReachesMinimum(facts, plan))
        {
            return null;
        }

        return (
            from leaving in candidates.Where(plan.Contains).Reverse().OrderBy(important.Contains)
            let rest = plan.Where(id => id != leaving).ToList()
            from entering in candidates.Except(plan)
            where !important.Contains(leaving) || important.Contains(entering)
            where Fits(facts, [.. rest, entering])
            let changed = Fill(facts, [.. rest, entering], candidates.Where(id => id != leaving))
            where ReachesMinimum(facts, changed)
            select changed).FirstOrDefault();
    }

    private static bool ReachesMinimum(RegistrationFacts facts, IReadOnlyList<int> courseIds) =>
        RegistrationRules.Check(facts, courseIds).Findings
            .All(f => f.RuleCode != RegistrationRuleCodes.CreditMin || f.Severity != ValidationSeverity.Fail);

    /// <summary>
    /// The plan covers the whole semester. Without this it would lose each course as soon as the student
    /// registers it.
    /// </summary>
    internal static RegistrationFacts WithoutRegistration(RegistrationFacts facts) => facts with
    {
        RegisteredCredits = new Dictionary<int, byte>(),
        Courses = facts.Courses.ToDictionary(c => c.Key, c =>
            c.Value.Offer is { } offer && facts.RegisteredCredits.ContainsKey(c.Key)
                ? c.Value with { Offer = offer with { SeatsLeft = null } }
                : c.Value),
    };

    private static bool Fits(RegistrationFacts facts, IReadOnlyList<int> courseIds) =>
        RegistrationRules.Check(facts, courseIds).Findings
            .All(f => f.Severity != ValidationSeverity.Fail || NotAboutTheChoice.Contains(f.RuleCode));

    /// <summary>Null when the course has no reason to be taken now.</summary>
    private static (int Rank, PlannedCourse Course)? Describe(
        RegistrationFacts facts, CurriculumCourse course, byte courseTerm, IReadOnlyList<int> opens)
    {
        var isSummer = facts.Term == Term.Summer;
        var currentTerm = facts.Term == Term.First ? 1 : 2;
        var isThisLevel = course.Level == facts.AcademicLevel;
        var isLate = course.Level < facts.AcademicLevel || (!isSummer && isThisLevel && courseTerm != 0
            && courseTerm < currentTerm);
        var isDue = isSummer || !isThisLevel || courseTerm <= currentTerm;

        if (facts.FailedCourseIds.Contains(course.CourseId))
        {
            return As(1, RecommendationKind.Retake, RecommendationReasonCodes.FailedRetake,
                "لم تجتز هذا المقرر من قبل، وإعادته لها الأولوية");
        }

        if (!isDue)
        {
            return null;
        }

        if (opens.Count > 0)
        {
            return As(2, RecommendationKind.Prerequisite, RecommendationReasonCodes.PrerequisiteFirst,
                $"متطلب سابق لمقررات إجبارية في خطتك: {Names(facts, opens)}");
        }

        if (course.ElectiveGroupId is null && isLate)
        {
            return As(3, RecommendationKind.Mandatory, RecommendationReasonCodes.GraduationDelay,
                "مقرر إجباري متأخر من فصل سابق في خطتك");
        }

        // Studying in the summer is for catching up, not for starting the next year (section 5.22).
        if (isSummer)
        {
            return null;
        }

        return course.ElectiveGroupId is null
            ? As(4, RecommendationKind.Mandatory, RecommendationReasonCodes.PlanNext, "مقرر إجباري في خطتك لهذا الفصل")
            : As(5, RecommendationKind.Elective, RecommendationReasonCodes.Elective,
                "مقرر اختياري من خطتك، ويمكنك استبداله بمقرر آخر من نفس المجموعة");

        (int, PlannedCourse) As(int rank, RecommendationKind kind, string code, string text) =>
            (rank, new(course.CourseId, isSummer ? RecommendationKind.Summer : kind, code, text));
    }

    private static string Names(RegistrationFacts facts, IReadOnlyList<int> courseIds)
    {
        var names = string.Join("، ", courseIds.Take(NamedCourses).Select(facts.CodeOf));
        return courseIds.Count > NamedCourses ? $"{names} وغيرها" : names;
    }

    /// <summary>
    /// For each course, the required courses that wait for it, directly or through another one. A choice does
    /// not count, because the student can choose something else.
    /// </summary>
    private static Dictionary<int, List<int>> OpenedCourses(RegistrationFacts facts, HashSet<int> eligible)
    {
        var opened = new Dictionary<int, List<int>>();
        var planned = facts.Curriculum.Courses.DistinctBy(c => c.CourseId).ToDictionary(c => c.CourseId);
        var required = planned.Values
            .Where(c => c.ElectiveGroupId is null && !facts.PassedCourseIds.Contains(c.CourseId))
            .OrderBy(c => c.Level).ThenBy(c => facts.CodeOf(c.CourseId), StringComparer.Ordinal);
        foreach (var target in required.Select(c => c.CourseId))
        {
            var seen = new HashSet<int> { target };
            var next = new Queue<int>([target]);
            while (next.TryDequeue(out var id))
            {
                foreach (var needed in (facts.Courses.GetValueOrDefault(id)?.Prerequisites ?? [])
                    .Where(oneOf => !oneOf.Any(facts.PassedCourseIds.Contains)).Select(ShortestWay))
                {
                    if (needed is { } course && seen.Add(course))
                    {
                        opened.TryAdd(course, []);
                        opened[course].Add(target);
                        next.Enqueue(course);
                    }
                }
            }
        }

        return opened;

        // One course of the group is enough: one that is required anyway, or else one that is open now.
        int? ShortestWay(IReadOnlyList<int> oneOf) => oneOf.Where(planned.ContainsKey)
            .OrderBy(id => planned[id].ElectiveGroupId is null ? 0 : 1).ThenBy(id => eligible.Contains(id) ? 0 : 1)
            .ThenBy(id => planned[id].Level ?? byte.MaxValue).ThenBy(facts.CodeOf, StringComparer.Ordinal)
            .Select(id => (int?)id).FirstOrDefault();
    }
}
