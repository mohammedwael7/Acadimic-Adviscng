using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Curriculum;
using static AcademicAdvising.Domain.AcademicPolicy.AcademicRuleCodes;

namespace AcademicAdvising.Domain.UnitTests;

/// <summary>Builds the inputs of the calculators, with the values of the regulations.</summary>
internal static class AcademicCalculations
{
    public static readonly IReadOnlyList<GradeScale> Scale =
    [
        Support.Grade("أ", 3.5m, 5.0m, 85, 100),
        Support.Grade("ب", 2.5m, 3.4m, 75, 84),
        Support.Grade("ج", 1.5m, 2.4m, 65, 74),
        Support.Grade("د", 1.0m, 1.4m, 60, 64),
        Support.Grade(GradeScale.Failed),
        Support.Grade(GradeScale.Absent),
        Support.Grade(GradeScale.Deprived),
    ];

    public static readonly RuleSet Rules = RulesWith();

    public static RuleSet RulesWith(params AcademicRule[] extra) => new(
    [
        Int(MinPassTotalPct, 60), Int(MinPassFinalTheoryPct, 30),
        Int(FinalTheoryMax, 70), Int(FinalTheoryMaxWithPractical, 60),
        Int(Level2MinCourses, 8), Int(Level2MinCredits, 24),
        Int(Level3MinCourses, 10), Int(Level3MinCredits, 30),
        Int(Level4MinCourses, 10), Int(Level4MinCredits, 30),
        Int(TotalCredits, 146),
        new(LowCgpaThreshold, RuleValueType.Decimal, "1.0", true, "Art.22"),
        new(CgpaFailCountMode, RuleValueType.String, "FailOnce_PlusPass", false, "Art.20-2"),
        .. extra,
    ]);

    public static AcademicRule Int(string code, int value) =>
        new(code, RuleValueType.Int, $"{value}", true, "Art.");

    public static CourseResult Passed(int course, double points, byte credits = 3) =>
        new(course, credits, (decimal)points, Passed: true, CountsInGpa: true);

    public static CourseResult Failed(int course, byte credits = 3) =>
        new(course, credits, 0, Passed: false, CountsInGpa: true);

    public static CourseResult Exempted(int course, byte credits = 3) =>
        new(course, credits, 0, Passed: true, CountsInGpa: false);

    /// <summary>Ten courses of 3 hours for each level, numbered 101 to 110, 201 to 210 and so on.</summary>
    public static CurriculumMap Plan(int levels = 4, IEnumerable<CurriculumCourse>? extra = null,
        IReadOnlyList<CurriculumGroup>? groups = null) => new(
        [
            .. from level in Enumerable.Range(1, levels)
               from number in Enumerable.Range(1, 10)
               select new CurriculumCourse((level * 100) + number, (byte)level, 3, level == 1 ? "COLL" : "MAJOR", null),
            .. extra ?? [],
        ],
        groups ?? [],
        new Dictionary<string, int> { ["UNIV"] = 8, ["COLL"] = 30, ["MAJOR"] = 108 });

    public static HashSet<int> Courses(int first, int count) => [.. Enumerable.Range(first, count)];
}
