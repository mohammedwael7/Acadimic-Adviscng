using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.SeedData.Tests;

/// <summary>
/// The system's plan on the real programs: a student who passed Level 1 takes what is suggested in each of the six
/// terms that follow, and passes it. Every course is offered in the term of the plan only.
/// </summary>
[Trait("Task", "T09.4")]
[Trait("Gate", "T09")]
public sealed class RecommendedPlanTests
{
    /// <summary>
    /// What nobody can register, because the regulations require a course that the plan does not have
    /// (known-issues.csv, PREREQUISITE_NOT_IN_PLAN). When the faculty corrects a plan, its line goes away.
    /// </summary>
    private static readonly Dictionary<string, string[]> Blocked = new()
    {
        ["ج"] = ["ج 419", "ج 412"],
        ["كح"] = ["اختياري المستوى الرابع - الفصل الأول"],
        [@"ك\س"] = ["ك 445"],
        ["تح"] = ["ك 414"],
        [@"ن\ك"] = ["ن 362"],
        ["أم"] = ["ن 389@أم"],
        ["ب"] = ["ن 363"],
        [@"ش\ك"] = ["ح 464"],
    };

    private static readonly RuleSet Rules = new(
    [
        Rule(AcademicRuleCodes.MinCreditLoad, RuleValueType.Int, "14"),
        Rule(AcademicRuleCodes.MaxCreditLoad, RuleValueType.Int, "19"),
        Rule(AcademicRuleCodes.LowCgpaThreshold, RuleValueType.Decimal, "1.00"),
        Rule(AcademicRuleCodes.TotalCredits, RuleValueType.Int, "146"),
    ]);

    private readonly Dictionary<string, int> _ids = [];

    public static TheoryData<string, string> Paths => [.. Curriculum.Paths];

    [Theory]
    [MemberData(nameof(Paths))]
    public void Following_the_plan_completes_every_term_on_time(string division, string program)
    {
        var levelOne = Rows("level1", division);
        var rows = levelOne.Concat(Rows("programs", program)).ToList();
        var groups = Groups("level1", division).Concat(Groups("programs", program)).ToList();
        var curriculum = new CurriculumMap(
            [.. rows.Select(r => new CurriculumCourse(Id(r.Code), r.Level, r.Hours, r.Category, GroupOf(r)?.ElectiveGroupId))],
            [.. groups.Select(g => g.Group)], new Dictionary<string, int>());
        var terms = rows.Where(r => r.Term is not null).ToDictionary(r => Id(r.Code), r => r.Term!.Value);
        var passed = levelOne.Select(r => Id(r.Code)).ToHashSet();
        var missing = new List<string>();

        for (byte level = 2; level <= 4; level++)
        {
            foreach (var term in new[] { Term.First, Term.Second })
            {
                var number = term == Term.First ? 1 : 2;
                var facts = new RegistrationFacts
                {
                    Term = term,
                    Period = new(PeriodType.Regular, IsOpen: true),
                    AcademicLevel = level,
                    HasAdvisor = true,
                    Cgpa = 2.5m,
                    Standing = StandingCode.Good,
                    Rules = Rules,
                    Curriculum = curriculum,
                    Courses = rows.ToDictionary(r => Id(r.Code), r => new CourseFacts(
                        Id(r.Code), r.Code, r.Code, r.Hours,
                        r.Term is null || r.Term == number ? new(Id(r.Code), null, false) : null,
                        [.. r.Prerequisites.Select(oneOf => (int[])[.. oneOf.Select(Id)])], r.Unknown)),
                    PassedCourseIds = passed.ToHashSet(),
                    FailedCourseIds = new HashSet<int>(),
                    RegisteredCredits = new Dictionary<int, byte>(),
                    Overrides = [],
                };

                var plan = RecommendationPlanner.Plan(facts, terms, new HashSet<int>()).Select(c => c.CourseId).ToList();

                var check = RegistrationRules.Check(facts, plan);
                Assert.True(check.CanConfirm, $"Level {level}, {term}: " + string.Join(" | ",
                    check.Findings.Where(f => f.Severity == ValidationSeverity.Fail).Select(f => f.Message)));
                passed.UnionWith(plan);
                var due = rows.Where(r => r.Level == level && r.Term == number).ToList();
                missing.AddRange(due.Where(r => r.Group == "" && !passed.Contains(Id(r.Code))).Select(r => r.Code));
                missing.AddRange(due.Where(r => r.Group != "").GroupBy(r => r.Group)
                    .Where(choice => choice.Where(r => passed.Contains(Id(r.Code))).Sum(r => r.Hours)
                        < GroupOf(choice.First())!.RequiredCredits)
                    .Select(choice => choice.Key));
            }
        }

        Assert.Equal(Blocked.GetValueOrDefault(program, []), missing);

        CurriculumGroup? GroupOf(Row row) =>
            groups.Where(g => (g.Owner, g.Name) == (row.Owner, row.Group)).Select(g => g.Group).SingleOrDefault();
    }

    private sealed record Row(
        string Owner, string Code, string Category, string Group, byte? Level, byte? Term, byte Hours,
        string[][] Prerequisites, string? Unknown);

    private static List<Row> Rows(string folder, string owner) =>
        [.. Curriculum.Loaded(folder, "plan-courses.csv").Where(r => Owner(r) == owner).Select(r => new Row(
            owner, r["CourseCode"], r["Category"], r["Group"], Number(r["Level"]), Number(r["Term"]),
            byte.Parse(r["CreditHours"]), Curriculum.Parse(r["Prerequisites"]),
            r["UnknownPrerequisites"] is { Length: > 0 } unknown ? unknown : null))];

    private List<(string Owner, string Name, CurriculumGroup Group)> Groups(string folder, string owner) =>
        [.. Curriculum.Loaded(folder, "plan-elective-groups.csv").Where(r => Owner(r) == owner).Select(r => (
            owner, r["Group"], new CurriculumGroup(
                Id($"{owner} {r["Group"]}"), byte.Parse(r["RequiredCredits"]), Number(r["RequiredCourses"]))))];

    private static string Owner(Dictionary<string, string> row) => row["Owner"];

    private static byte? Number(string value) => value.Length == 0 ? null : byte.Parse(value);

    private int Id(string name)
    {
        _ids.TryAdd(name, _ids.Count + 1);
        return _ids[name];
    }

    private static AcademicRule Rule(string code, RuleValueType type, string value) => new(code, type, value, false);
}
