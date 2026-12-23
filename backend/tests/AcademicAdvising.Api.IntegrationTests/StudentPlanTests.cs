using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The study plan with the state of each course (FR-PLAN-01 to 05).</summary>
[Trait("Task", "T07.2")]
[Trait("Gate", "T07")]
public sealed class StudentPlanTests(SqlServerFixture sql) : RecordTest(sql)
{
    private async Task<JsonElement> PlansAsync(Student student) =>
        await GetAsync("students/me/study-plan", await TokenOfAsync(student));

    private static string? StatusOf(JsonElement plans, Course course) => plans.List("plans")
        .SelectMany(p => p.List("courses")).Single(c => c.Int("courseId") == course.CourseId).Text("status");

    [Fact]
    public async Task Every_course_shows_its_state()
    {
        var student = await StudentAsync();
        var (past, current) = (await SemesterAsync(), await SemesterAsync());
        var (passed, failed, registered, remaining, retaken, repeated) = (await CourseAsync(), await CourseAsync(),
            await CourseAsync(), await CourseAsync(), await CourseAsync(), await CourseAsync());
        await FollowAsync(student, await DivisionPlanAsync(past, plan =>
        {
            foreach (var course in new[] { passed, failed, registered, remaining, retaken, repeated })
            {
                plan.AddRequiredCourse(course.CourseId, College, course.CreditHours, 1, 1);
            }
        }));
        await ResultAsync(student, past, passed);
        await ResultAsync(student, past, failed, "ر", 0m);
        await ResultAsync(student, past, retaken, "غ", 0m);
        await ResultAsync(student, past, repeated, "ر", 0m);
        await EnrollAsync(student, current, registered);
        await EnrollAsync(student, current, retaken, attemptNo: 2);
        await ResultAsync(student, current, repeated, attemptNo: 2);
        await PublishAsync(past, ResultType.Final);

        var plans = await PlansAsync(student);

        Assert.Equal("Passed", StatusOf(plans, passed));
        Assert.Equal("Failed", StatusOf(plans, failed));
        Assert.Equal("Registered", StatusOf(plans, registered));
        Assert.Equal("Remaining", StatusOf(plans, remaining));
        Assert.Equal("Registered", StatusOf(plans, retaken));

        // The second attempt has a grade that is not published, so it looks like any registered course.
        Assert.Equal("Registered", StatusOf(plans, repeated));
        await PublishAsync(current, ResultType.Final);
        Assert.Equal("Passed", StatusOf(await PlansAsync(student), repeated));
    }

    [Fact]
    public async Task After_streaming_both_plans_are_there_and_the_program_plan_is_the_current_one()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        var (first, second) = (await CourseAsync(), await CourseAsync());
        var division = await DivisionPlanAsync(
            semester, p => p.AddRequiredCourse(first.CourseId, College, first.CreditHours, 1, 1));
        var program = await ProgramPlanAsync(
            semester, p => p.AddRequiredCourse(second.CourseId, Major, second.CreditHours, 2, 1));
        await FollowAsync(student, division, ended: true);
        await FollowAsync(student, program);

        var plans = (await PlansAsync(student)).List("plans");

        Assert.Equal([(division.StudyPlanId, false), (program.StudyPlanId, true)],
            plans.Select(p => (p.Int("studyPlanId"), p.GetProperty("isCurrent").GetBoolean())));
        Assert.Equal("MATH", plans[0].GetProperty("division").Text("code"));
        Assert.Equal("علوم حاسب", plans[1].GetProperty("program").Text("nameAr"));
    }

    [Fact]
    public async Task The_plan_tells_required_from_elective()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        var (basis, choice) = (await CourseAsync(), await CourseAsync());
        await FollowAsync(student, await DivisionPlanAsync(semester, plan =>
        {
            plan.AddRequiredCourse(basis.CourseId, College, basis.CreditHours, 1, 1);
            plan.AddElectiveCourse(
                choice.CourseId, College, plan.AddElectiveGroup("اختياري", 3, 1), choice.CreditHours, 1, 2);
            plan.SetRequirement(College, 30);
        }));

        var plan = (await PlansAsync(student)).List("plans").Single();

        var (required, elective) = (plan.List("courses")[0], plan.List("courses")[1]);
        Assert.True(required.GetProperty("isRequired").GetBoolean());
        Assert.True(required.IsNull("electiveGroupId"));
        Assert.Equal((basis.CourseCode, "COLL", 1, 1), (required.Text("courseCode"), required.Text("category"),
            required.Int("level"), required.Int("term")));
        Assert.False(elective.GetProperty("isRequired").GetBoolean());
        var group = plan.List("electiveGroups").Single();
        Assert.Equal(elective.Int("electiveGroupId"), group.Int("electiveGroupId"));
        Assert.Equal((3, 1), (group.Int("requiredCredits"), group.Int("requiredCourses")));
        Assert.Equal(("COLL", 30), (plan.List("requirements").Single().Text("category"),
            plan.List("requirements").Single().Int("minCredits")));
    }

    [Fact]
    public async Task Hours_and_prerequisites_are_those_of_the_plan_and_not_of_the_department()
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        var (course, needed, either, or, ofDepartment) = (await CourseAsync(creditHours: 3), await CourseAsync(),
            await CourseAsync(), await CourseAsync(), await CourseAsync());
        await AddAsync(new CoursePrerequisite(course.CourseId, ofDepartment.CourseId, semester.SemesterId));
        await FollowAsync(student, await DivisionPlanAsync(semester, plan =>
        {
            plan.AddRequiredCourse(course.CourseId, College, 2, 1, 1);
            plan.AddPrerequisite(course.CourseId, [needed.CourseId]);
            plan.AddPrerequisite(course.CourseId, [either.CourseId, or.CourseId]);
            plan.NoteUnknownPrerequisites(course.CourseId, "ك 999");
        }));

        var shown = (await PlansAsync(student)).List("plans").Single().List("courses").Single();

        Assert.Equal(2, shown.Int("creditHours"));
        Assert.Equal([[needed.CourseId], [either.CourseId, or.CourseId]], shown.PrerequisiteIds());
        Assert.Equal("ك 999", shown.Text("unknownPrerequisites"));
    }

    [Fact]
    public async Task A_student_without_a_plan_gets_an_empty_list() =>
        Assert.Empty((await PlansAsync(await StudentAsync())).List("plans"));
}
