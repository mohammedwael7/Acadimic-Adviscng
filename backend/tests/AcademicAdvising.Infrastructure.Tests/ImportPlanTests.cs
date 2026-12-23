using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.2")]
public sealed class ImportPlanTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private const string Plans = "Owner,Version,PlanName,RegulationRef,EffectiveFrom,TotalCredits\n";
    private const string PlanCourses =
        "Owner,Version,CourseCode,Category,Group,Level,Term,CreditHours,Prerequisites,UnknownPrerequisites\n";

    [Fact]
    public async Task The_two_level_1_plans_match_the_regulations()
    {
        await LoadLevel1AndDemoAsync();

        var plans = await ReadAsync(db => db.StudyPlans.Include(p => p.Division).Include(p => p.Courses)
            .ThenInclude(c => c.Course).Include(p => p.Courses).ThenInclude(c => c.Category)
            .Include(p => p.ElectiveGroups).AsSplitQuery().ToListAsync(Token));

        Assert.Equal(["MATH", "SCI"], plans.Select(p => p.Division!.Code).Order());
        Assert.All(plans, plan =>
        {
            Assert.Equal((StudyPlanStatus.Active, 38), (plan.Status, plan.TotalRequiredCredits));
            var college = plan.Courses.Where(c => c.Category.Code == "COLL").ToList();
            Assert.Equal(30, college.Sum(c => c.CreditHours));
            Assert.Equal([15, 15], college.GroupBy(c => c.RecommendedTerm).Select(t => t.Sum(c => c.CreditHours)));
            Assert.Equal((4, (byte?)2), (plan.ElectiveGroups.Single().RequiredCredits, plan.ElectiveGroups.Single().RequiredCourses));
        });
        Assert.Equal(["ر 101", "ر 102", "ر 103", "ر 104", "ف 101", "ف 103", "ف 104", "ف 106", "ك 101", "ك 102"],
            plans.Single(p => p.Division!.Code == "MATH").Courses.Where(c => c.Category.Code == "COLL")
                .Select(c => c.Course.CourseCode).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_loaded_plan_cannot_change_under_its_version()
    {
        await LoadLevel1AndDemoAsync();
        Copy("plans.csv", text => text.Replace("خطة المستوى الأول - شعبة العلوم", "اسم آخر"));
        Copy("plan-requirements.csv");
        Copy("plan-elective-groups.csv");

        AssertRefused(await LoadAsync(Copy("plan-courses.csv")),
            "plans.csv, line 3: The plan is already loaded with other content. An active plan cannot change: use a new version.");
    }

    [Fact]
    public async Task A_forgotten_course_is_found_before_the_plan_is_used()
    {
        await LoadLevel1AndDemoAsync();
        Copy("plans.csv", NewVersion);
        Copy("plan-requirements.csv", NewVersion);
        Copy("plan-elective-groups.csv", NewVersion);
        var folder = Copy("plan-courses.csv",
            text => NewVersion(text).Replace("MATH,2,ر 101,COLL,,1,1,3,,\n", "", StringComparison.Ordinal));

        AssertRefused(await LoadAsync(folder),
            "plans.csv, line 2: COLL: the courses give 27 hours, and the requirement is 30.");

        static string NewVersion(string text) => text.Replace("MATH,1,", "MATH,2,").Replace("SCI,1,", "SCI,2,");
    }

    [Fact]
    public async Task Rows_of_a_plan_that_is_not_in_the_file_are_refused()
    {
        await LoadLevel1AndDemoAsync();
        Write("plans.csv", Plans);

        AssertRefused(await LoadAsync(Write("plan-requirements.csv", "Owner,Version,Category,MinCredits\nس,1,MAJOR,108\n")),
            "plan-requirements.csv, line 2: plans.csv has no plan 'س' version 1.");
    }

    [Fact]
    public async Task A_program_plan_needs_108_hours()
    {
        await LoadLevel1AndDemoAsync();
        Write("plans.csv", Plans + "س,1,خطة,,2025/2026 First,3\n");
        Write("plan-requirements.csv", "Owner,Version,Category,MinCredits\nس,1,MAJOR,3\n");

        AssertRefused(await LoadAsync(Write("plan-courses.csv",
                PlanCourses + "س,1,ر 101,MAJOR,,2,1,3,,\n")),
            "plans.csv, line 2: The plan says 3 hours, and the regulations say 108.",
            "plans.csv, line 2: The requirements add up to 3 hours instead of 108.");
    }

    [Fact]
    public async Task A_circle_of_prerequisites_is_refused()
    {
        await LoadLevel1AndDemoAsync();
        var folder = Write("prerequisites.csv", "CourseCode,RequiresCode,EffectiveFrom\n"
            + "ر 102,ر 101,2025/2026 First\nر 101,ر 102,2025/2026 First\n");

        Assert.StartsWith("prerequisites.csv: The prerequisites form a circle:",
            Assert.Single((await LoadAsync(folder)).Errors).ToString());
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public async Task Correcting_the_hours_of_a_course_leaves_the_plans_alone()
    {
        await LoadLevel1AndDemoAsync();

        AssertSaved(await LoadAsync(
            Copy("courses.csv", t => t.Replace("تفاضل وتكامل (1),,3", "تفاضل وتكامل (1),,4"))));

        Assert.Equal((4, 3), await ReadAsync(db => db.StudyPlanCourses.Where(c => c.Course.CourseCode == "ر 101")
            .Select(c => ValueTuple.Create((int)c.Course.CreditHours, (int)c.CreditHours)).SingleAsync(Token)));
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public async Task A_program_plan_keeps_its_own_hours_and_prerequisites()
    {
        await LoadLevel1AndDemoAsync();
        var folder = WriteProgramPlan();

        AssertSaved(await LoadAsync(folder));

        var plan = await ReadAsync(db => db.StudyPlans.Include(p => p.Courses).ThenInclude(c => c.Course)
            .Include(p => p.Courses).ThenInclude(c => c.Prerequisites).ThenInclude(p => p.PrerequisiteCourse)
            .SingleAsync(p => p.ProgramId != null, Token));
        Assert.Equal(108, plan.Courses.Sum(c => c.CreditHours));
        var course = plan.Courses.Single(c => c.Course.CourseKey == "X 7@ب");
        Assert.Equal((3, 2, "X 7", "ج 223"),
            (course.Course.CreditHours, course.CreditHours, course.Course.CourseCode, course.UnknownPrerequisites));
        Assert.Equal(["1 X 7", "2 X 1", "2 ر 101"], course.Prerequisites
            .Select(p => $"{p.GroupNo} {p.PrerequisiteCourse.CourseCode}").Order(StringComparer.Ordinal));

        var again = await LoadAsync(folder);
        AssertSaved(again);
        Assert.All(again.Files, f => Assert.Equal((f.File, 0, 0), (f.File, f.Added, f.Updated)));
    }

    [Theory]
    [Trait("Task", "T04.7")]
    [InlineData("X 7;X 1|ر 101", "X 7;X 1")]
    [InlineData("X 7;X 1|ر 101", "X 7;X 1;ر 101")]
    [InlineData(",ج 223", ",")]
    [InlineData("MAJOR,,4,1,2,", "MAJOR,,4,1,3,")]
    public async Task A_plan_with_other_hours_or_prerequisites_needs_a_new_version(string before, string after)
    {
        await LoadLevel1AndDemoAsync();
        AssertSaved(await LoadAsync(WriteProgramPlan()));

        // The last case would also break the total, so another course of that term gives the hour back.
        var folder = WriteProgramPlan(text => text.Replace(before, after)
            .Replace("X 40,MAJOR,,4,1,4,", after.EndsWith("3,", StringComparison.Ordinal) ? "X 40,MAJOR,,4,1,3," : "X 40,MAJOR,,4,1,4,"));

        AssertRefused(await LoadAsync(folder),
            "plans.csv, line 2: The plan is already loaded with other content. An active plan cannot change: use a new version.");
    }

    [Theory]
    [Trait("Task", "T04.7")]
    [InlineData("X 7;X 1|ر 101", "X 7;X 99", "Unknown course 'X 99'. If the regulations never define it, move it to UnknownPrerequisites.")]
    [InlineData("X 7;X 1|ر 101", "X 7;|X 1", "Prerequisites is not valid. Write 'a;b' for both courses and 'a|b' for one of them.")]
    [InlineData(",ج 223", ",ر 101", "'ر 101' is a known course, so it belongs in Prerequisites.")]
    [InlineData("X 7;X 1|ر 101", "X 7@ب", "Course X 7@ب comes before or together with its prerequisite X 7@ب.")]
    public async Task Wrong_prerequisites_of_a_plan_are_refused(string before, string after, string error)
    {
        await LoadLevel1AndDemoAsync();

        var report = await LoadAsync(WriteProgramPlan(text => text.Replace(before, after)));

        Assert.False(report.Saved);
        Assert.Equal(error, Assert.Single(report.Errors).Message);
    }

    [Theory]
    [Trait("Task", "T04.7")]
    [InlineData("X 1@لا", "'لا' is not the code of a program.")]
    [InlineData("X 1@", "The part of the code after '@' is empty.")]
    public async Task The_second_course_of_a_code_names_its_program(string key, string error)
    {
        await LoadLevel1AndDemoAsync();

        AssertRefused(await LoadAsync(Write("courses.csv", CourseHeader + $"{key},مقرر,,3,Department,ر,2,0,0,1\n")),
            $"courses.csv, line 2: {error}");
    }

    private const string CourseHeader =
        "CourseCode,TitleAr,TitleEn,CreditHours,Scope,DepartmentCode,Level,LectureHours,PracticalHours,TermParity\n";

    /// <summary>
    /// A made-up plan of 36 courses, 6 in each term. All have 3 hours, except that "X 7@ب" has 2 in the plan and
    /// "X 40" makes up for it with 4.
    /// </summary>
    private string WriteProgramPlan(Func<string, string>? change = null)
    {
        var courses = new List<string>();
        var rows = new List<string>();
        for (var i = 0; i < 36; i++)
        {
            var (level, term) = (2 + (i / 12), 1 + (i / 6 % 2));
            var (key, hours, prerequisites) = i switch
            {
                24 => ("X 7@ب", 2, "X 7;X 1|ر 101,ج 223"),
                25 => ("X 40", 4, ","),
                _ => ($"X {i + 1}", 3, ","),
            };
            courses.Add($"{key},مقرر {i},,3,Department,ر,{level},2,0,{term}\n");
            rows.Add($"س,1,{key},MAJOR,,{level},{term},{hours},{prerequisites}\n");
        }

        Write("courses.csv", CourseHeader + string.Concat(courses));
        Write("plans.csv", Plans + "س,1,خطة,,2025/2026 First,108\n");
        Write("plan-requirements.csv", "Owner,Version,Category,MinCredits\nس,1,MAJOR,108\n");
        var text = PlanCourses + string.Concat(rows);
        return Write("plan-courses.csv", change is null ? text : change(text));
    }

    private string Copy(string file, Func<string, string>? change = null)
    {
        var text = File.ReadAllText(Path.Combine(Level1, file));
        return Write(file, change is null ? text : change(text));
    }
}
