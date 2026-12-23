using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>A Level 1 plan of six courses of 3 hours fits the 19 hours, and leaves no room for a choice.</summary>
[Trait("Task", "T09.2")]
public sealed class SystemPlanApiTests(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    private string Path(object student) => $"students/{student}/recommendations/system?semesterId={SemesterId}";

    private Task<JsonElement> PlanAsync(Session session) => OkAsync(HttpMethod.Get, Path("me"), session);

    private static int[] Ids(JsonElement plan) =>
        [.. plan.GetProperty("courses").EnumerateArray().Select(c => c.GetProperty("courseId").GetInt32())];

    private static int? SetId(JsonElement plan) =>
        plan.GetProperty("setId") is { ValueKind: JsonValueKind.Number } id ? id.GetInt32() : null;

    private int[] AllCourses => [.. Scenario.Courses.OrderBy(c => c.CourseCode, StringComparer.Ordinal)
        .Select(c => c.CourseId)];

    private Task<List<RecommendationSetStatus>> StoredAsync(Student student) => DbAsync(db =>
        db.CourseRecommendationSets.Where(s => s.StudentId == student.StudentId).OrderBy(s => s.SetId)
            .Select(s => s.Status).ToListAsync(Token));

    private async Task<Semester> PastResultAsync(Student student, Course course, bool passed)
    {
        Semester past = null!;
        await ArrangeAsync(async s => past = await s.AddPastResultAsync(student, course, passed));
        return past;
    }

    private Task PublishAsync(Semester semester, Student student, int? programId = null, bool published = true) =>
        DbAsync(async db =>
        {
            var publication = new GradePublication(semester.SemesterId, ResultType.Final, programId);
            if (published)
            {
                publication.Publish(student.UserId, UtcNow);
            }

            db.Add(publication);
            return await db.SaveChangesAsync(Token);
        });

    [Fact]
    public async Task A_student_sees_the_plan_with_a_reason_for_every_course()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();

        var plan = await PlanAsync(session);

        Assert.Equal(AllCourses, Ids(plan));
        Assert.Equal((18, 14, 19), (plan.GetProperty("totalCredits").GetInt32(),
            plan.GetProperty("minCredits").GetInt32(), plan.GetProperty("maxCredits").GetInt32()));
        var first = plan.GetProperty("courses")[0];
        Assert.Equal(("Mandatory", 1, "PLAN_NEXT"), (first.GetProperty("kind").GetString(),
            first.GetProperty("priority").GetInt32(), first.GetProperty("reasonCode").GetString()));
        Assert.NotEmpty(first.GetProperty("reasonText").GetString()!);
        Assert.True(first.GetProperty("recItemId").GetInt32() > 0);
    }

    [Fact]
    public async Task Reading_twice_keeps_one_set()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();

        var plan = await PlanAsync(session);

        Assert.Equal(plan.GetRawText(), (await PlanAsync(session)).GetRawText());
        Assert.Equal([RecommendationSetStatus.Active], await StoredAsync(student));
    }

    [Fact]
    public async Task Requests_at_the_same_time_keep_one_active_set()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();

        var plans = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => PlanAsync(session)));

        Assert.Single(plans.Select(SetId).Distinct());
        Assert.Equal([RecommendationSetStatus.Active], await StoredAsync(student));
    }

    [Fact]
    public async Task A_published_failure_replaces_the_plan()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var before = await PlanAsync(session);
        var failed = Scenario.Courses[4];
        var past = await PastResultAsync(student, failed, passed: false);
        await PublishAsync(past, student);

        var after = await PlanAsync(session);

        Assert.NotEqual(SetId(before), SetId(after));
        Assert.Equal(failed.CourseId, Ids(after)[0]);
        Assert.Equal("Retake", after.GetProperty("courses")[0].GetProperty("kind").GetString());
        Assert.Equal([RecommendationSetStatus.Superseded, RecommendationSetStatus.Active], await StoredAsync(student));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_unpublished_result_looks_the_same_whether_it_is_a_pass_or_a_failure(bool passed)
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var (taken, next) = (Scenario.Courses[0], Scenario.Courses[1]);
        await PastResultAsync(student, taken, passed);
        await ArrangeAsync(s => s.RequireAsync(next, taken));

        var ids = Ids(await PlanAsync(session));

        Assert.DoesNotContain(taken.CourseId, ids);
        Assert.DoesNotContain(next.CourseId, ids);
    }

    [Fact]
    public async Task A_result_that_is_hidden_for_the_students_program_stays_hidden()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await DbAsync(async db =>
        {
            (await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).AssignProgram(1);
            return await db.SaveChangesAsync(Token);
        });
        var past = await PastResultAsync(student, Scenario.Courses[0], passed: false);
        await PublishAsync(past, student);
        await PublishAsync(past, student, programId: 1, published: false);

        Assert.DoesNotContain(Scenario.Courses[0].CourseId, Ids(await PlanAsync(session)));
    }

    [Fact]
    public async Task Registering_a_course_marks_it_and_keeps_the_plan()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var before = await PlanAsync(session);
        await ArrangeAsync(s => s.RegisterAsync(student, s.Courses[0]));

        var after = await PlanAsync(session);

        Assert.Equal(SetId(before), SetId(after));
        Assert.Equal(Scenario.Courses[0].CourseId, Assert.Single(after.GetProperty("courses").EnumerateArray(),
            c => c.GetProperty("isRegistered").GetBoolean()).GetProperty("courseId").GetInt32());
    }

    [Fact]
    public async Task The_plan_of_a_running_semester_does_not_change_any_more()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var before = await PlanAsync(session);
        await ArrangeAsync(async s =>
        {
            await s.ClosePeriodAsync();
            await s.OfferAsync(s.Courses[0], active: false);
        });
        await DbAsync(async db =>
        {
            (await db.Semesters.SingleAsync(s => s.SemesterId == SemesterId, Token)).Start();
            return await db.SaveChangesAsync(Token);
        });

        Assert.Equal(before.GetRawText(), (await PlanAsync(session)).GetRawText());
    }

    [Fact]
    public async Task With_nothing_to_suggest_there_is_no_set()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await PlanAsync(session);
        await ArrangeAsync(async s =>
        {
            foreach (var course in (Course[])[.. s.Courses, .. s.Choices])
            {
                await s.OfferAsync(course, active: false);
            }
        });

        var plan = await PlanAsync(session);

        Assert.Null(SetId(plan));
        Assert.Empty(Ids(plan));
        Assert.Equal([RecommendationSetStatus.Superseded], await StoredAsync(student));
    }

    [Fact]
    public async Task A_graduate_gets_no_new_plan()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await DbAsync(async db =>
        {
            (await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token))
                .Graduate(DateOnly.FromDateTime(UtcNow));
            return await db.SaveChangesAsync(Token);
        });

        Assert.Null(SetId(await PlanAsync(session)));
        Assert.Empty(await StoredAsync(student));
    }

    [Fact]
    public async Task The_current_advisor_sees_the_same_and_others_see_nothing()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, session) = await JoinedStudentAsync(advisor);
        var mine = await SessionAsync(LoginAsync(advisor.User));
        var (_, classmate) = await JoinedStudentAsync(advisor);
        Session[] strangers =
        [
            classmate, await SessionAsync(LoginAsync((await AdvisorAsync()).User)),
            await SessionAsync(LoginAsync(await StaffAsync(RoleName.Admin))),
            await SessionAsync(LoginAsync(await StaffAsync(RoleName.ProgramCoordinator))),
        ];

        Assert.Equal((await PlanAsync(session)).GetRawText(),
            (await OkAsync(HttpMethod.Get, Path(student.StudentId), mine)).GetRawText());
        foreach (var stranger in strangers)
        {
            await RefusedAsync(HttpMethod.Get, Path(student.StudentId), stranger, 404, "NOT_FOUND");
        }

        Assert.Equal(401, (int)(await SendAsync(HttpMethod.Get, Path(student.StudentId))).StatusCode);
    }

    [Fact]
    public async Task An_unknown_semester_is_not_found_and_none_means_the_coming_one()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();

        await RefusedAsync(
            HttpMethod.Get, "students/me/recommendations/system?semesterId=999999", session, 404, "NOT_FOUND");

        // Other tests have semesters too, so only the shape is certain here.
        var plan = await OkAsync(HttpMethod.Get, "students/me/recommendations/system", session);
        Assert.True(plan.GetProperty("semesterId").GetInt32() > 0);
    }
}
