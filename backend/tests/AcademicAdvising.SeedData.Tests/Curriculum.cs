namespace AcademicAdvising.SeedData.Tests;

internal sealed record CourseRow(
    string Key, string Code, string Title, int Credits, string Scope, int? Lecture, int? Practical, int? Training,
    int Level, int? TermParity, string Department, string Prerequisites, bool InDepartmentTable);

internal sealed record PlanRow(string Code, string Division, string Program, string Name, int OwnCredits, int TotalCredits);

internal sealed record PlanCourseRow(
    string Plan, string Course, int? Level, int? Term, string Category, string Group, int Credits, string Prerequisites);

internal sealed record GroupRow(string Plan, string Key, string Name, int? Level, int? Term, int Credits, int Courses);

internal sealed record RequirementRow(string Plan, string Category, int Credits);

/// <summary>The seed files of backend/data/curriculum. No value contains a comma, so a line is split on commas.</summary>
internal static class Curriculum
{
    public static readonly IReadOnlyList<CourseRow> Courses = Read("courses.csv",
        "CourseKey,CourseCode,TitleAr,CreditHours,CourseScope,LectureHours,PracticalHours,TrainingHours,CourseLevel," +
        "TermParity,DepartmentCode,Prerequisites,InDepartmentTable,SourcePage",
        c => new CourseRow(c[0], c[1], c[2], int.Parse(c[3]), c[4], Number(c[5]), Number(c[6]), Number(c[7]),
            int.Parse(c[8]), Number(c[9]), c[10], c[11], c[12] == "1"));

    public static readonly IReadOnlyList<PlanRow> Plans = Read("study-plans.csv",
        "PlanCode,DivisionCode,ProgramCode,PlanName,OwnCredits,TotalRequiredCredits,SourcePages",
        c => new PlanRow(c[0], c[1], c[2], c[3], int.Parse(c[4]), int.Parse(c[5])));

    public static readonly IReadOnlyList<PlanCourseRow> PlanCourses = Read("study-plan-courses.csv",
        "PlanCode,CourseKey,RecommendedLevel,RecommendedTerm,CategoryCode,ElectiveGroup,CreditHours,Prerequisites," +
        "TitleInPlan,SourcePage",
        c => new PlanCourseRow(c[0], c[1], Number(c[2]), Number(c[3]), c[4], c[5], int.Parse(c[6]), c[7]));

    public static readonly IReadOnlyList<GroupRow> Groups = Read("plan-elective-groups.csv",
        "PlanCode,GroupKey,NameAr,RecommendedLevel,RecommendedTerm,RequiredCredits,RequiredCourses",
        c => new GroupRow(c[0], c[1], c[2], Number(c[3]), Number(c[4]), int.Parse(c[5]), int.Parse(c[6])));

    public static readonly IReadOnlyList<RequirementRow> Requirements = Read("graduation-requirements.csv",
        "PlanCode,CategoryCode,MinCredits", c => new RequirementRow(c[0], c[1], int.Parse(c[2])));

    /// <summary>Type, plan, course, detail.</summary>
    public static readonly IReadOnlyList<string> KnownIssues = Read("known-issues.csv",
        "Type,PlanCode,CourseKey,Detail,SourcePage", c => string.Join(',', c[..4]));

    public static readonly IReadOnlyDictionary<string, CourseRow> ByKey = Courses.ToDictionary(c => c.Key);

    /// <summary>Art. 11-4: the plans a student goes through, first the division, then the program.</summary>
    public static readonly IReadOnlyList<(string Division, string Program)> Paths =
    [
        .. @"ر,س,ر\ص,ر\س,ر\ف,ف,ف\فح,ف\س,ف\ك,ك,ك\س".Split(',').Select(p => ("MATH", p)),
        .. @"ك,كح,ك\كح,ك\س,ن,م,تح,ن\ك,م\ك,ح,ش,أم,ب,ح\ك,ش\ك,ج,جف,بم,ج\ك".Split(',').Select(p => ("SCI", p)),
    ];

    public static IEnumerable<PlanCourseRow> Of(string plan) => PlanCourses.Where(c => c.Plan == plan);

    /// <summary>"a;b" needs both courses. "a|b" needs one of them.</summary>
    public static string[][] Parse(string prerequisites) =>
        [.. prerequisites.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(all => all.Split('|'))];

    /// <summary>A file that the data loader reads, in backend/data. Each row maps a column name to its value.</summary>
    public static IEnumerable<Dictionary<string, string>> Loaded(string folder, string file)
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, folder, file));
        var header = lines[0].Split(',');
        return lines.Skip(1).Select(line => header.Zip(line.Split(',')).ToDictionary(c => c.First, c => c.Second));
    }

    private static int? Number(string value) => value.Length == 0 ? null : int.Parse(value);

    private static List<T> Read<T>(string file, string header, Func<string[], T> map)
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "curriculum", file));
        Assert.Equal(header, lines[0]);
        var columns = header.Split(',').Length;
        return [.. lines.Skip(1).Select(line =>
        {
            var cells = line.Split(',');
            Assert.True(cells.Length == columns, $"{file}: wrong number of columns in \"{line}\".");
            return map(cells);
        })];
    }
}
