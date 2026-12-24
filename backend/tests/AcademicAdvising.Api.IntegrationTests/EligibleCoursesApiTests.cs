using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T08.1")]
public sealed class EligibleCoursesApiTests(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    private string Path(object student) => $"students/{student}/eligible-courses?semesterId={SemesterId}";

    private static string[] Reasons(JsonElement answer, int courseId) =>
        [.. answer.GetProperty("courses").EnumerateArray()
            .Single(c => c.GetProperty("courseId").GetInt32() == courseId)
            .GetProperty("reasons").EnumerateArray().Select(r => r.GetProperty("ruleCode").GetString()!)];

    [Fact]
    public async Task A_student_sees_every_course_of_the_plan_and_why_some_are_closed()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var (passed, needsMore, full, open) =
            (Scenario.Courses[0], Scenario.Courses[1], Scenario.Courses[2], Scenario.Courses[3]);
        await ArrangeAsync(async s =>
        {
            await PublishAsync(await s.AddPastResultAsync(student, passed, passed: true, cgpa: 3m), student);
            await s.RequireAsync(needsMore, open);
            await s.OfferAsync(full, capacity: 1);
            await s.RegisterAsync(await StudentAsync(), full);
        });

        var answer = await OkAsync(HttpMethod.Get, Path("me"), session);

        Assert.Equal(10, answer.GetProperty("courses").GetArrayLength());
        Assert.Equal(["ALREADY_PASSED"], Reasons(answer, passed.CourseId));
        Assert.Equal(["PREREQ"], Reasons(answer, needsMore.CourseId));
        Assert.Equal(["CAPACITY"], Reasons(answer, full.CourseId));
        Assert.Equal(["LEVEL"], Reasons(answer, Scenario.HigherCourse.CourseId));
        Assert.Empty(Reasons(answer, open.CourseId));
        Assert.Empty(answer.GetProperty("blockers").EnumerateArray());
        Assert.Equal((14, 19), (answer.GetProperty("minCredits").GetInt32(), answer.GetProperty("maxCredits").GetInt32()));
    }

    [Fact]
    public async Task A_reason_does_not_reveal_a_result_before_it_is_published()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var (passed, failed, next) = (Scenario.Courses[0], Scenario.Courses[1], Scenario.Courses[2]);
        Semester[] past = [];
        await ArrangeAsync(async s =>
        {
            past = [await s.AddPastResultAsync(student, passed, passed: true),
                await s.AddPastResultAsync(student, failed, passed: false)];
            await s.RequireAsync(next, failed);
        });

        var before = await OkAsync(HttpMethod.Get, Path("me"), session);

        Assert.Equal(["ALREADY_REGISTERED"], Reasons(before, passed.CourseId));
        Assert.Equal(["NOT_AVAILABLE_NOW"], Reasons(before, next.CourseId));

        foreach (var semester in past)
        {
            await PublishAsync(semester, student);
        }

        var after = await OkAsync(HttpMethod.Get, Path("me"), session);

        Assert.Equal(["ALREADY_PASSED"], Reasons(after, passed.CourseId));
        Assert.Equal(["PREREQ"], Reasons(after, next.CourseId));
    }

    private Task PublishAsync(Semester semester, Student student) => DbAsync(async db =>
    {
        var publication = new GradePublication(semester.SemesterId, ResultType.Final);
        publication.Publish(student.UserId, UtcNow);
        db.Add(publication);
        return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    });

    [Fact]
    public async Task An_undefined_prerequisite_warns_and_the_course_stays_eligible()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var id = Scenario.Courses[0].CourseId;
        await ArrangeAsync(s => s.ChangePlanAsync(plan => plan.NoteUnknownPrerequisites(id, "ف999")));

        var course = (await OkAsync(HttpMethod.Get, Path("me"), session)).GetProperty("courses").EnumerateArray()
            .Single(c => c.GetProperty("courseId").GetInt32() == id);

        Assert.True(course.GetProperty("isEligible").GetBoolean());
        Assert.Equal("Warning", course.GetProperty("reasons")[0].GetProperty("severity").GetString());
    }

    [Fact]
    public async Task The_limit_is_the_students_own()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.AddPastResultAsync(student, s.Courses[0], passed: false, cgpa: 0.9m));

        Assert.Equal(14, (await OkAsync(HttpMethod.Get, Path("me"), session)).GetProperty("maxCredits").GetInt32());
    }

    [Fact]
    public async Task Outside_the_period_the_courses_are_shown_with_the_blocker()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());

        var answer = await OkAsync(HttpMethod.Get, Path("me"), session);

        Assert.Equal(["PERIOD_OPEN"], Fails(answer.GetProperty("blockers")));
        Assert.Empty(Reasons(answer, Scenario.Courses[0].CourseId));
    }

    [Fact]
    public async Task The_current_advisor_sees_the_same_and_others_see_nothing()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, session) = await JoinedStudentAsync(advisor);
        var mine = await SessionAsync(LoginAsync(advisor.User));
        var stranger = await SessionAsync(LoginAsync((await AdvisorAsync()).User));
        var (_, classmate) = await JoinedStudentAsync(advisor);

        Assert.Equal((await OkAsync(HttpMethod.Get, Path("me"), session)).GetRawText(),
            (await OkAsync(HttpMethod.Get, Path(student.StudentId), mine)).GetRawText());
        await RefusedAsync(HttpMethod.Get, Path(student.StudentId), stranger, 404, "NOT_FOUND");
        await RefusedAsync(HttpMethod.Get, Path(student.StudentId), classmate, 404, "NOT_FOUND");
    }

    [Fact]
    public async Task An_unknown_semester_is_not_found()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();

        await RefusedAsync(HttpMethod.Get, "students/me/eligible-courses?semesterId=999999", session, 404, "NOT_FOUND");
    }

    [Fact]
    public async Task The_current_period_shows_its_limits_to_students_and_advisors_only()
    {
        await PrepareAsync(Term.Summer, PeriodType.Summer);
        var (_, session) = await JoinedStudentAsync();
        var admin = await SessionAsync(LoginAsync(await StaffAsync(RoleName.Admin)));

        // Other tests have open periods too, so only the shape is certain here.
        var period = await OkAsync(HttpMethod.Get, "registration-periods/current", session);

        Assert.True(period.GetProperty("maxCredits").GetInt32() is 6 or 19);
        await RefusedAsync(HttpMethod.Get, "registration-periods/current", admin, 403, "FORBIDDEN");
    }
}
