using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Curriculum;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Infrastructure.DataLoading.ImportSession;

namespace AcademicAdvising.Infrastructure.DataLoading;

internal sealed class CourseStep : IImportStep
{
    private static readonly CsvFile File = new("courses.csv",
        "CourseCode", "TitleAr", "TitleEn", "CreditHours", "Scope", "DepartmentCode", "Level", "LectureHours",
        "PracticalHours", "TermParity");

    private sealed record Row(
        CsvRow Csv, string Key, string TitleAr, string? TitleEn, byte Credits, CourseScope Scope, string? Department,
        byte Level, byte Lecture, byte Practical, byte? Parity);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].Select(r => new Row(
            r, r.Text("CourseCode"), r.Text("TitleAr"), r.Optional("TitleEn"), r.Number<byte>("CreditHours"),
            r.Choice<CourseScope>("Scope"), r.Optional("DepartmentCode"), r.Number<byte>("Level"),
            r.Number<byte>("LectureHours"), r.Number<byte>("PracticalHours"), r.OptionalNumber<byte>("TermParity")))
            .ToList();
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var departments = await session.Db.Departments.ToDictionaryAsync(d => d.Code, cancellationToken);
        var programs = (await session.Db.Programs.Select(p => p.Code).ToListAsync(cancellationToken)).ToHashSet();
        var existing = await session.Db.Courses.ToDictionaryAsync(c => c.CourseKey, cancellationToken);
        foreach (var row in Unique(rows, r => r.Key, r => r.Csv))
        {
            // "ج 221@ب" is the course that program ب gives the code of another course.
            var (code, variant) = row.Key.Split('@', 2) is [var first, var second] ? (first, second) : (row.Key, null);
            if (variant is not null && !programs.Contains(variant))
            {
                row.Csv.Error(variant.Length == 0
                    ? "The part of the code after '@' is empty."
                    : $"'{variant}' is not the code of a program.");
                continue;
            }

            int? departmentId = null;
            if (row.Department is not null)
            {
                if (Find(row.Csv, departments, row.Department, $"Unknown department '{row.Department}'.") is not
                    { } department)
                {
                    continue;
                }

                departmentId = department.DepartmentId;
            }

            Try(row.Csv, () =>
            {
                if (!existing.TryGetValue(row.Key, out var course))
                {
                    session.Db.Add(new Course(
                        code, row.TitleAr, row.Credits, row.Scope, row.Level, departmentId, row.Lecture,
                        row.Practical, row.Parity, row.TitleEn, variant));
                    session.Report(File.Name).Added++;
                    return;
                }

                if ((course.CourseScope, course.CourseLevel, course.DepartmentId) != (row.Scope, row.Level, departmentId))
                {
                    row.Csv.Error("The scope, level and department of a course cannot change.");
                }
                else
                {
                    course.Correct(
                        row.TitleAr, row.TitleEn, row.Credits, row.Lecture, row.Practical, row.Parity);
                    session.CountExisting(File.Name, course);
                }
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }
}

internal sealed class PrerequisiteStep : IImportStep
{
    private static readonly CsvFile File = new("prerequisites.csv", "CourseCode", "RequiresCode", "EffectiveFrom");

    private sealed record Row(CsvRow Csv, string Course, string Requires, SemesterKey From);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].Select(r => new Row(
            r, r.Text("CourseCode"), r.Text("RequiresCode"), r.Semester("EffectiveFrom"))).ToList();
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var semesters = await session.SemestersAsync(cancellationToken);
        var courses = await session.Db.Courses.ToDictionaryAsync(c => c.CourseKey, cancellationToken);
        var existing = await session.Db.CoursePrerequisites.Where(p => p.IsActive)
            .ToDictionaryAsync(p => (p.CourseId, p.PrerequisiteCourseId), cancellationToken);
        foreach (var row in Unique(rows, r => (r.Course, r.Requires), r => r.Csv))
        {
            var course = Find(row.Csv, courses, row.Course, $"Unknown course '{row.Course}'.");
            var requires = Find(row.Csv, courses, row.Requires, $"Unknown course '{row.Requires}'.");
            var from = Find(row.Csv, semesters, row.From, $"Unknown semester '{row.From}'.");
            if (course is null || requires is null || from is null)
            {
                continue;
            }

            Try(row.Csv, () =>
            {
                if (!existing.TryGetValue((course.CourseId, requires.CourseId), out var prerequisite))
                {
                    session.Db.Add(new CoursePrerequisite(course.CourseId, requires.CourseId, from.SemesterId));
                    session.Report(File.Name).Added++;
                }
                else if (prerequisite.EffectiveFromSemesterId != from.SemesterId)
                {
                    row.Csv.Error("The prerequisite exists with another first semester.");
                }
                else
                {
                    session.Report(File.Name).Unchanged++;
                }
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
        if (PrerequisiteCycle.Find(await PairsAsync(session, cancellationToken)) is { } cycle)
        {
            session.Errors.Add(new(File.Name, null, $"The prerequisites form a circle: {string.Join(" > ", cycle)}."));
        }
    }

    private static async Task<List<(string Course, string Requires)>> PairsAsync(
        ImportSession session, CancellationToken cancellationToken) =>
        (await session.Db.CoursePrerequisites.Include(p => p.Course).Include(p => p.PrerequisiteCourse)
            .Where(p => p.IsActive).ToListAsync(cancellationToken))
        .ConvertAll(p => (p.Course.CourseKey, p.PrerequisiteCourse.CourseKey));
}

/// <summary>
/// A plan is spread over four files and loaded as one: checked as a whole, then activated. An active plan does
/// not change (Art. 29), so a file that differs from it must use a new version number.
/// </summary>
internal sealed class StudyPlanStep : IImportStep
{
    private static readonly CsvFile Plans = new("plans.csv",
        "Owner", "Version", "PlanName", "RegulationRef", "EffectiveFrom", "TotalCredits");

    private static readonly CsvFile Requirements = new("plan-requirements.csv",
        "Owner", "Version", "Category", "MinCredits");

    private static readonly CsvFile Groups = new("plan-elective-groups.csv",
        "Owner", "Version", "Group", "RequiredCredits", "RequiredCourses");

    private static readonly CsvFile Courses = new("plan-courses.csv",
        "Owner", "Version", "CourseCode", "Category", "Group", "Level", "Term", "CreditHours", "Prerequisites",
        "UnknownPrerequisites");

    private sealed record PlanKey(string Owner, short Version);

    private sealed record PlanRow(
        CsvRow Csv, PlanKey Key, string Name, string? Reference, SemesterKey From, short TotalCredits);

    private sealed record RequirementRow(CsvRow Csv, PlanKey Key, string Category, short MinCredits);

    private sealed record GroupRow(CsvRow Csv, PlanKey Key, string Name, byte Credits, byte? Courses);

    private sealed record CourseRow(
        CsvRow Csv, PlanKey Key, string Course, string Category, string? Group, byte? Level, byte? Term, byte Credits,
        List<PlannedPrerequisite> Prerequisites, string? Unknown);

    private sealed record Input(
        List<PlanRow> Plans, List<RequirementRow> Requirements, List<GroupRow> Groups, List<CourseRow> Courses);

    private sealed record Lookups(
        Dictionary<SemesterKey, Domain.AcademicCalendar.Semester> Semesters, Dictionary<string, Course> Courses,
        Dictionary<string, RequirementCategory> Categories, Dictionary<string, int> Divisions,
        Dictionary<string, int> Programs, PlanLimits Limits);

    public IReadOnlyList<CsvFile> Files => [Plans, Requirements, Groups, Courses];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var input = new Input(
            rows[Plans.Name].ConvertAll(r => new PlanRow(
                r, Key(r), r.Text("PlanName"), r.Optional("RegulationRef"), r.Semester("EffectiveFrom"),
                r.Number<short>("TotalCredits"))),
            rows[Requirements.Name].ConvertAll(r => new RequirementRow(
                r, Key(r), r.Text("Category"), r.Number<short>("MinCredits"))),
            rows[Groups.Name].ConvertAll(r => new GroupRow(
                r, Key(r), r.Text("Group"), r.Number<byte>("RequiredCredits"),
                r.OptionalNumber<byte>("RequiredCourses"))),
            rows[Courses.Name].ConvertAll(r => new CourseRow(
                r, Key(r), r.Text("CourseCode"), r.Text("Category"), r.Optional("Group"),
                r.OptionalNumber<byte>("Level"), r.OptionalNumber<byte>("Term"), r.Number<byte>("CreditHours"),
                Prerequisites(r), r.Optional("UnknownPrerequisites"))));
        return cancellationToken => ApplyAsync(session, input, cancellationToken);

        static PlanKey Key(CsvRow row) => new(row.Text("Owner"), row.Number<short>("Version"));
    }

    /// <summary>"a;b" needs both courses, and "a|b" needs one of them.</summary>
    private static List<PlannedPrerequisite> Prerequisites(CsvRow row)
    {
        var needed = (row.Optional("Prerequisites")?.Split(';') ?? [])
            .Select(oneOf => oneOf.Split('|', StringSplitOptions.TrimEntries)).ToList();
        if (needed.Any(oneOf => oneOf.Contains("")))
        {
            row.Error("Prerequisites is not valid. Write 'a;b' for both courses and 'a|b' for one of them.");
        }

        return needed.ConvertAll(oneOf => new PlannedPrerequisite(row.Text("CourseCode"), oneOf));
    }

    private static async Task ApplyAsync(ImportSession session, Input input, CancellationToken cancellationToken)
    {
        if (input.Plans.Count + input.Requirements.Count + input.Groups.Count + input.Courses.Count == 0)
        {
            return;
        }

        var lookups = new Lookups(
            await session.SemestersAsync(cancellationToken),
            await session.Db.Courses.ToDictionaryAsync(c => c.CourseKey, cancellationToken),
            await session.Db.RequirementCategories.ToDictionaryAsync(c => c.Code, cancellationToken),
            await session.Db.Divisions.ToDictionaryAsync(d => d.Code, d => d.DivisionId, cancellationToken),
            await session.Db.Programs.ToDictionaryAsync(p => p.Code, p => p.ProgramId, cancellationToken),
            await PlanLimits.ReadAsync(session.Db, cancellationToken));
        RefuseRowsWithoutPlan(input);
        foreach (var row in Unique(input.Plans, r => r.Key, r => r.Csv))
        {
            await ApplyPlanAsync(session, input, lookups, row, cancellationToken);
        }

        if (session.Errors.Count == 0)
        {
            await session.Db.SaveChangesAsync(cancellationToken);
        }
    }

    private static void RefuseRowsWithoutPlan(Input input)
    {
        var known = input.Plans.Select(p => p.Key).ToHashSet();
        var details = input.Requirements.Select(r => (r.Csv, r.Key))
            .Concat(input.Groups.Select(r => (r.Csv, r.Key)))
            .Concat(input.Courses.Select(r => (r.Csv, r.Key)));
        foreach (var (csv, key) in details.Where(d => !known.Contains(d.Key)))
        {
            csv.Error($"plans.csv has no plan '{key.Owner}' version {key.Version}.");
        }
    }

    private static async Task ApplyPlanAsync(
        ImportSession session, Input input, Lookups lookups, PlanRow row, CancellationToken cancellationToken)
    {
        var isDivision = lookups.Divisions.TryGetValue(row.Key.Owner, out var ownerId);
        if (!isDivision && !lookups.Programs.TryGetValue(row.Key.Owner, out ownerId))
        {
            row.Csv.Error($"'{row.Key.Owner}' is not the code of a division or a program.");
            return;
        }

        var from = Find(row.Csv, lookups.Semesters, row.From, $"Unknown semester '{row.From}'.");
        var requirements = Unique(
            input.Requirements.Where(r => r.Key == row.Key), r => r.Category, r => r.Csv).ToList();
        var groups = Unique(input.Groups.Where(r => r.Key == row.Key), r => r.Name, r => r.Csv).ToList();
        var courses = Unique(input.Courses.Where(r => r.Key == row.Key), r => r.Course, r => r.Csv).ToList();
        foreach (var requirement in requirements)
        {
            Find(requirement.Csv, lookups.Categories, requirement.Category,
                $"Unknown category '{requirement.Category}'.");
        }

        foreach (var course in courses)
        {
            Find(course.Csv, lookups.Courses, course.Course, $"Unknown course '{course.Course}'.");
            Find(course.Csv, lookups.Categories, course.Category, $"Unknown category '{course.Category}'.");
            foreach (var code in course.Prerequisites.SelectMany(p => p.OneOf))
            {
                Find(course.Csv, lookups.Courses, code,
                    $"Unknown course '{code}'. If the regulations never define it, move it to UnknownPrerequisites.");
            }

            foreach (var code in (course.Unknown?.Split([';', '|'], StringSplitOptions.TrimEntries) ?? [])
                .Where(lookups.Courses.ContainsKey))
            {
                course.Csv.Error($"'{code}' is a known course, so it belongs in Prerequisites.");
            }
        }

        if (from is null || session.Errors.Count > 0)
        {
            return;
        }

        var content = new PlanContent(
            courses.ConvertAll(c => new PlannedCourse(
                c.Course, c.Credits, c.Category, c.Level, c.Term, c.Group, c.Unknown)),
            groups.ConvertAll(g => new PlannedGroup(g.Name, g.Credits, g.Courses)),
            requirements.ToDictionary(r => r.Category, r => (int)r.MinCredits),
            row.TotalCredits,
            [.. courses.SelectMany(c => c.Prerequisites)]);
        var problems = PlanCheck.Problems(
            content, isDivision ? lookups.Limits.DivisionCredits : lookups.Limits.ProgramCredits,
            lookups.Limits.MaxTermCredits);
        foreach (var problem in problems)
        {
            row.Csv.Error(problem);
        }

        if (problems.Count > 0)
        {
            return;
        }

        var stored = await session.Db.StudyPlans.AsNoTracking().AsSplitQuery()
            .Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Courses).ThenInclude(c => c.Category)
            .Include(p => p.Courses).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .Include(p => p.ElectiveGroups).Include(p => p.Requirements).ThenInclude(r => r.Category)
            .SingleOrDefaultAsync(
                p => p.VersionNo == row.Key.Version && (isDivision ? p.DivisionId : p.ProgramId) == ownerId,
                cancellationToken);
        if (stored is not null)
        {
            if (IsSame(stored, row, from.SemesterId, content))
            {
                Count(session, content, added: false);
            }
            else
            {
                row.Csv.Error(
                    "The plan is already loaded with other content. An active plan cannot change: use a new version.");
            }

            return;
        }

        Try(row.Csv, () =>
        {
            session.Db.Add(Build(row, content, lookups, isDivision, ownerId, from.SemesterId));
            Count(session, content, added: true);
        });
    }

    private static StudyPlan Build(
        PlanRow row, PlanContent content, Lookups lookups, bool isDivision, int ownerId, int fromSemesterId)
    {
        var plan = isDivision
            ? StudyPlan.ForDivision(
                ownerId, row.Name, row.Key.Version, fromSemesterId, row.TotalCredits, row.Reference)
            : StudyPlan.ForProgram(
                ownerId, row.Name, row.Key.Version, fromSemesterId, row.TotalCredits, row.Reference);
        var groups = content.Groups.ToDictionary(
            g => g.Name, g => plan.AddElectiveGroup(g.Name, g.RequiredCredits, g.RequiredCourses));
        foreach (var (category, credits) in content.Requirements)
        {
            plan.SetRequirement(lookups.Categories[category].CategoryId, (short)credits);
        }

        foreach (var course in content.Courses)
        {
            var (courseId, categoryId) =
                (lookups.Courses[course.Code].CourseId, lookups.Categories[course.Category].CategoryId);
            if (course.Group is null)
            {
                plan.AddRequiredCourse(courseId, categoryId, course.CreditHours, course.Level, course.Term);
            }
            else
            {
                plan.AddElectiveCourse(
                    courseId, categoryId, groups[course.Group], course.CreditHours, course.Level, course.Term);
            }

            if (course.UnknownPrerequisites is not null)
            {
                plan.NoteUnknownPrerequisites(courseId, course.UnknownPrerequisites);
            }
        }

        foreach (var (course, oneOf) in content.Prerequisites)
        {
            plan.AddPrerequisite(
                lookups.Courses[course].CourseId, [.. oneOf.Select(code => lookups.Courses[code].CourseId)]);
        }

        plan.Activate();
        return plan;
    }

    private static bool IsSame(StudyPlan stored, PlanRow row, int fromSemesterId, PlanContent content)
    {
        var groupNames = stored.ElectiveGroups.ToDictionary(g => g.ElectiveGroupId, g => g.NameAr);
        return (stored.PlanName, stored.RegulationRef, stored.EffectiveFromSemesterId, stored.TotalRequiredCredits)
                == (row.Name, row.Reference, fromSemesterId, row.TotalCredits)
            && stored.Courses.Select(c => new PlannedCourse(
                    c.Course.CourseKey, c.CreditHours, c.Category.Code, c.RecommendedLevel, c.RecommendedTerm,
                    c.ElectiveGroupId is { } id ? groupNames[id] : null, c.UnknownPrerequisites))
                .ToHashSet().SetEquals(content.Courses)
            && stored.Courses.SelectMany(c => c.Prerequisites.GroupBy(p => p.GroupNo)
                    .Select(g => Text(c.Course.CourseKey, g.Select(p => p.PrerequisiteCourse.CourseKey))))
                .ToHashSet().SetEquals(content.Prerequisites.Select(p => Text(p.Course, p.OneOf)))
            && stored.ElectiveGroups.Select(g => new PlannedGroup(g.NameAr, g.RequiredCredits, g.RequiredCourses))
                .ToHashSet().SetEquals(content.Groups)
            && stored.Requirements.ToDictionary(r => r.Category.Code, r => (int)r.MinCredits)
                .ToHashSet().SetEquals(content.Requirements);

        static string Text(string course, IEnumerable<string> oneOf) =>
            $"{course}: {string.Join('|', oneOf.Order(StringComparer.Ordinal))}";
    }

    private static void Count(ImportSession session, PlanContent content, bool added)
    {
        Add(Plans, 1);
        Add(Requirements, content.Requirements.Count);
        Add(Groups, content.Groups.Count);
        Add(Courses, content.Courses.Count);

        void Add(CsvFile file, int count)
        {
            var report = session.Report(file.Name);
            (report.Added, report.Unchanged) = added
                ? (report.Added + count, report.Unchanged)
                : (report.Added, report.Unchanged + count);
        }
    }
}
