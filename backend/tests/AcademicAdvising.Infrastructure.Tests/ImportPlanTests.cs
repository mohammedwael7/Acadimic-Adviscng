using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.2")]
public sealed class ImportPlanTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private const string Plans = "Owner,Version,PlanName,RegulationRef,EffectiveFrom,TotalCredits\n";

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
            Assert.Equal(30, college.Sum(c => c.Course.CreditHours));
            Assert.Equal([15, 15], college.GroupBy(c => c.RecommendedTerm).Select(t => t.Sum(c => c.Course.CreditHours)));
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
            text => NewVersion(text).Replace("MATH,2,ر 101,COLL,,1,1\n", "", StringComparison.Ordinal));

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
                "Owner,Version,CourseCode,Category,Group,Level,Term\nس,1,ر 101,MAJOR,,2,1\n")),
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
    public async Task The_hours_of_a_course_in_a_plan_are_frozen()
    {
        await LoadLevel1AndDemoAsync();

        AssertRefused(await LoadAsync(Copy("courses.csv", t => t.Replace("تفاضل وتكامل (1),,3", "تفاضل وتكامل (1),,4"))),
            "courses.csv, line 2: The hours of a course cannot change while a study plan counts them.");
    }

    private string Copy(string file, Func<string, string>? change = null)
    {
        var text = File.ReadAllText(Path.Combine(Level1, file));
        return Write(file, change is null ? text : change(text));
    }
}
