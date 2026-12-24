using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.Registration.Rules;

/// <summary>The answer of all rules for one list of courses.</summary>
public sealed class RegistrationCheck
{
    private readonly RegistrationChange _change;

    internal RegistrationCheck(RegistrationChange change, IReadOnlyList<RuleFinding> findings) =>
        (_change, Findings) = (change, findings);

    /// <summary>In the order of the rules. A rule without a problem has one Pass.</summary>
    public IReadOnlyList<RuleFinding> Findings { get; }

    /// <summary>The hours of the student's whole semester after the change.</summary>
    public int TotalCredits => _change.TotalCredits;

    /// <summary>Every course of the student's semester after the request.</summary>
    public IReadOnlyList<int> SemesterCourseIds => _change.Semester;

    public IReadOnlyList<int> AddedCourseIds => _change.Added;

    /// <summary>Only the add/drop week drops courses.</summary>
    public IReadOnlyList<int> DroppedCourseIds => _change.Dropped;

    public bool CanConfirm =>
        _change.Requested.Count > 0 && Findings.All(f => f.Severity != ValidationSeverity.Fail);

    /// <summary>The council's exception that this course relies on, or null when it needs none.</summary>
    public RuleOverride? OverrideFor(int courseId) =>
        PrerequisiteSameTermRule.Beside(_change, courseId).Count > 0
            ? _change.Facts.OverrideOf(RegistrationRuleCodes.PrereqSameTerm)
            : ExtraHoursOverride;

    /// <summary>The exception for more hours, when the load is above the normal limit.</summary>
    public RuleOverride? ExtraHoursOverride => _change.TotalCredits > CreditLimits.NormalMax(_change.Facts)
        ? _change.Facts.OverrideOf(RegistrationRuleCodes.CreditMax)
        : null;
}

/// <summary>
/// The Rules Engine of registration (Business Rules, section 4.1). Every rule runs, so the student sees all
/// problems at once. Recommendations use the same rules, so the two never disagree.
/// </summary>
public static class RegistrationRules
{
    private static readonly RegistrationRule[] StudentRules = [new NoAdvisorRule(), new PeriodOpenRule()];

    private static readonly RegistrationRule[] CourseRules =
    [
        new DuplicateRule(), new AwaitedResultRule(), new OfferedRule(), new CapacityRule(), new InCurriculumRule(),
        new LevelRule(), new AlreadyPassedRule(), new PrerequisiteRule(), new PrerequisiteSameTermRule(),
    ];

    private static readonly RegistrationRule[] ChoiceRules = [new ElectiveGroupRule(), new SummerEligibleRule()];

    private static readonly RegistrationRule[] AllRules =
    [
        .. StudentRules, .. CourseRules, new CreditMinRule(), new CreditMaxRule(), new MaxCoursesRule(),
        .. ChoiceRules, new NotRecommendedRule(),
    ];

    /// <summary>The rules that read the student's results.</summary>
    private static readonly string[] AboutResults =
    [
        RegistrationRuleCodes.AlreadyPassed, RegistrationRuleCodes.Prereq, RegistrationRuleCodes.PrereqSameTerm,
        RegistrationRuleCodes.ElectiveGroup, RegistrationRuleCodes.SummerEligible,
    ];

    /// <summary>Checks a list of courses as one request.</summary>
    public static RegistrationCheck Check(RegistrationFacts facts, IEnumerable<int> courseIds)
    {
        var change = new RegistrationChange(facts, courseIds);
        return new(change, WithoutHints(
            AllRules.SelectMany(rule => rule.Check(change)
                .DefaultIfEmpty(new(rule.Code, ValidationSeverity.Pass, "القاعدة متحققة")))));
    }

    /// <summary>What stops the student from registering anything now.</summary>
    public static IReadOnlyList<RuleFinding> CheckStudent(RegistrationFacts facts) => Run(StudentRules, facts, []);

    /// <summary>
    /// Why the student cannot take one course in the semester. Without a Fail it is eligible, but it can
    /// have a Warning. It ignores the period and the total load, which are not about the course.
    /// </summary>
    public static IReadOnlyList<RuleFinding> CheckCourse(RegistrationFacts facts, int courseId) =>
    [
        // Without a period the course is added beside the registered ones, in the add/drop week too.
        .. WithoutHints(Run([.. CourseRules, .. ChoiceRules], facts with { Period = null }, [courseId])
            .Where(f => f.CourseId == courseId)),
    ];

    /// <summary>
    /// With a hidden reason, the list of passed rules would show by its gap which rule refused. So it leaves out
    /// every rule about results, and a course that two of them refuse is named once.
    /// </summary>
    private static List<RuleFinding> WithoutHints(IEnumerable<RuleFinding> findings)
    {
        var all = findings.Distinct().ToList();
        if (all.Exists(f => f.Severity == ValidationSeverity.Fail
            && f.RuleCode is (RegistrationRuleCodes.AlreadyRegistered or RegistrationRuleCodes.NotAvailableNow)))
        {
            all.RemoveAll(f => f.Severity == ValidationSeverity.Pass && AboutResults.Contains(f.RuleCode));
        }

        return all;
    }

    private static IReadOnlyList<RuleFinding> Run(
        RegistrationRule[] rules, RegistrationFacts facts, int[] courseIds)
    {
        var change = new RegistrationChange(facts, courseIds);
        return [.. rules.SelectMany(rule => rule.Check(change))];
    }
}
