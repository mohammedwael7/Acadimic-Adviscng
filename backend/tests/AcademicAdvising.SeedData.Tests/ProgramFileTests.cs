namespace AcademicAdvising.SeedData.Tests;

/// <summary>backend/data/programs says the same as backend/data/curriculum, in the format of the data loader.</summary>
[Trait("Gate", "T28")]
[Trait("Task", "T28.6")]
public sealed class ProgramFileTests
{
    private static readonly IReadOnlyList<PlanRow> Programs = [.. Curriculum.Plans.Where(p => p.Program != "")];

    [Fact]
    public void Courses_are_those_of_levels_2_to_4() =>
        Equal(
            Curriculum.Courses.Where(c => c.Level > 1).Select(c => Row(
                c.Key, c.Title, "", c.Credits, c.Scope, c.Department, c.Level, c.Lecture ?? 0, c.Practical ?? 0, c.TermParity)),
            File("courses.csv", "CourseCode", "TitleAr", "TitleEn", "CreditHours", "Scope", "DepartmentCode", "Level",
                "LectureHours", "PracticalHours", "TermParity"));

    [Fact]
    public void Plans_are_the_28_programs()
    {
        Assert.Equal(28, Programs.Count);
        Equal(Programs.Select(p => Row(p.Program, 1, p.Name, p.OwnCredits)),
            File("plans.csv", "Owner", "Version", "PlanName", "TotalCredits"));
    }

    [Fact]
    public void Requirements_are_equal() =>
        Equal(Curriculum.Requirements.Where(r => IsProgram(r.Plan)).Select(r => Row(r.Plan, 1, r.Category, r.Credits)),
            File("plan-requirements.csv", "Owner", "Version", "Category", "MinCredits"));

    [Fact]
    public void Elective_groups_are_equal_and_have_their_own_names()
    {
        Equal(Curriculum.Groups.Where(g => IsProgram(g.Plan)).Select(g => Row(g.Plan, 1, g.Name, g.Credits, g.Courses)),
            File("plan-elective-groups.csv", "Owner", "Version", "Group", "RequiredCredits", "RequiredCourses"));
        Assert.Equal(Curriculum.Groups.Count, Curriculum.Groups.Select(g => (g.Plan, g.Name)).Distinct().Count());
    }

    [Fact]
    public void Plan_courses_are_equal()
    {
        var names = Curriculum.Groups.ToDictionary(g => (g.Plan, g.Key), g => g.Name);
        Equal(
            Curriculum.PlanCourses.Where(c => IsProgram(c.Plan)).Select(c => Row(
                c.Plan, 1, c.Course, c.Category, c.Group == "" ? "" : names[(c.Plan, c.Group)], c.Level, c.Term, c.Credits,
                string.Join(';', Reachable(c).Select(any => string.Join('|', any))), "")),
            File("plan-courses.csv", "Owner", "Version", "CourseCode", "Category", "Group", "Level", "Term", "CreditHours",
                "Prerequisites", "UnknownPrerequisites"));
    }

    /// <summary>A plan prints the official code. When two courses share it, the plan means its own course.</summary>
    private static string KeyIn(string plan, string code) =>
        Curriculum.ByKey.ContainsKey($"{code}@{plan}") ? $"{code}@{plan}" : code;

    /// <summary>
    /// The prerequisites that count. The project owner decided on 2026-12-24 that one without any course in the
    /// student's plan is cancelled, because the course was probably removed and the old condition stayed behind.
    /// </summary>
    private static IEnumerable<string[]> Reachable(PlanCourseRow course)
    {
        var plans = Curriculum.Paths.Where(p => p.Program == course.Plan).Select(p => p.Division).Append(course.Plan);
        var offered = plans.SelectMany(Curriculum.Of).Select(c => c.Course).ToHashSet();
        return Curriculum.Parse(course.Prerequisites)
            .Select(any => any.Select(code => KeyIn(course.Plan, code)).ToArray()).Where(any => any.Any(offered.Contains));
    }

    /// <summary>Every cancelled prerequisite is on the list of contradictions, and nothing else is cancelled.</summary>
    [Fact]
    [Trait("Task", "T09.5")]
    public void Only_prerequisites_that_no_plan_offers_are_cancelled()
    {
        var cancelled = Curriculum.PlanCourses.Where(c => IsProgram(c.Plan)).SelectMany(c =>
            Curriculum.Parse(c.Prerequisites).Select(any => any.Select(code => KeyIn(c.Plan, code)).ToArray())
                .Where(any => !Reachable(c).Any(any.SequenceEqual))
                .SelectMany(any => any.Select(code => $"{c.Plan},{c.Course},{code}")));
        string[] types = ["PREREQUISITE_NOT_IN_PLAN,", "PREREQUISITE_UNKNOWN,"];

        Equal(
            from issue in Curriculum.KnownIssues
            from type in types
            where issue.StartsWith(type) && !issue.StartsWith(type + ',')
            select issue[type.Length..],
            cancelled);
    }

    private static bool IsProgram(string plan) => Programs.Any(p => p.Code == plan);

    private static string Row(params object?[] cells) => string.Join(',', cells);

    private static IEnumerable<string> File(string name, params string[] columns) =>
        Curriculum.Loaded("programs", name).Select(row => Row([.. columns.Select(c => row[c])]));

    private static void Equal(IEnumerable<string> expected, IEnumerable<string> actual) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
}
