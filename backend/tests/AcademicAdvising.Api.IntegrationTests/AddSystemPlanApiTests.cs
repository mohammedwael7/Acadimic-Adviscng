using System.Text.Json;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Infrastructure.Tests.Support;
using AcademicAdvising.Api.IntegrationTests.Support;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The button that puts the whole plan into the draft.</summary>
[Trait("Task", "T09.3")]
public sealed class AddSystemPlanApiTests(SqlServerFixture sql) : RegistrationRequestTest(sql)
{
    private const string Button = "items/from-recommendation";

    private int[] AllCourses => [.. Scenario.Courses.Select(c => c.CourseId).Order()];

    private async Task<int> PlanIdAsync(Session session) => (await OkAsync(HttpMethod.Get,
        $"students/me/recommendations/system?semesterId={SemesterId}", session)).GetProperty("setId").GetInt32();

    private static object Body(int setId, JsonElement request) =>
        new { recommendationSetId = setId, rowVersion = Version(request) };

    private async Task<JsonElement> PressAsync(Session session, JsonElement request) => await OkAsync(
        HttpMethod.Post, Path(request, Button), session, Body(await PlanIdAsync(session), request));

    private static string[] Codes(JsonElement answer) =>
        [.. answer.GetProperty("skipped").EnumerateArray().Select(s => s.GetProperty("courseCode").GetString()!)];

    [Fact]
    public async Task The_button_fills_the_draft_and_confirms_nothing()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();

        var answer = await PressAsync(session, await StartAsync(session));

        Assert.Equal(AllCourses, Items(answer));
        Assert.Equal(Scenario.Courses.Select(c => c.CourseCode).Order(StringComparer.Ordinal),
            answer.GetProperty("added").EnumerateArray().Select(c => c.GetString()));
        Assert.Empty(Codes(answer));
        Assert.All(answer.GetProperty("items").EnumerateArray(),
            i => Assert.True(i.GetProperty("fromRecommendation").GetBoolean()));
        Assert.Equal(("Draft", 18), (answer.GetProperty("status").GetString(),
            answer.GetProperty("totalCredits").GetInt32()));
        Assert.True(answer.GetProperty("validation").GetProperty("canConfirm").GetBoolean());
        Assert.Empty(await EnrollmentsAsync(student));
    }

    [Fact]
    public async Task The_student_can_change_a_course_and_confirm()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        var filled = await PressAsync(session, await StartAsync(session));

        await ConfirmAsync(session, await ChooseAsync(session, filled, Scenario.FifteenHours));

        Assert.Equal(Scenario.FifteenHours.Order(), (await EnrollmentsAsync(student)).Select(e => e.CourseId));
    }

    [Fact]
    public async Task What_is_in_the_draft_or_registered_is_skipped_with_a_reason()
    {
        await PrepareAsync();
        var (student, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.RegisterAsync(student, s.Courses[0]));
        var draft = await ChooseAsync(
            session, await StartAsync(session), Scenario.Courses[1].CourseId, Scenario.Choices[0].CourseId);

        var answer = await PressAsync(session, draft);

        Assert.Equal(new[] { Scenario.Courses[0].CourseCode, Scenario.Courses[1].CourseCode }
            .Order(StringComparer.Ordinal), Codes(answer).Order(StringComparer.Ordinal));
        Assert.Equal(2, answer.GetProperty("skipped").EnumerateArray()
            .Select(s => s.GetProperty("reason").GetString()).Distinct().Count());
        Assert.Equal([.. Scenario.Courses.Skip(1).Append(Scenario.Choices[0]).Select(c => c.CourseId).Order()],
            Items(answer));
        Assert.Equal(["CREDIT_MAX"], Fails(Results(answer)));
    }

    [Fact]
    public async Task Pressing_twice_adds_nothing_new()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var first = await PressAsync(session, await StartAsync(session));

        var second = await PressAsync(session, first);

        Assert.Empty(second.GetProperty("added").EnumerateArray());
        Assert.Equal(6, Codes(second).Length);
        Assert.Equal(AllCourses, Items(second));
    }

    [Fact]
    public async Task In_the_add_drop_week_the_registered_courses_stay_in_the_list()
    {
        await PrepareAsync(period: PeriodType.AddDrop);
        var (student, session) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.RegisterAsync(student, s.Courses[0]));

        var answer = await PressAsync(session, await StartAsync(session));

        Assert.Equal(AllCourses, Items(answer));
        Assert.Equal([Scenario.Courses[0].CourseCode], Codes(answer));
        Assert.True(answer.GetProperty("validation").GetProperty("canConfirm").GetBoolean());
    }

    [Fact]
    public async Task A_plan_that_was_replaced_or_belongs_to_someone_else_is_refused()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var (_, classmate) = await JoinedStudentAsync();
        var draft = await StartAsync(session);
        var old = await PlanIdAsync(session);
        await ArrangeAsync(s => s.OfferAsync(s.Courses[0], active: false));
        await PlanIdAsync(session);

        foreach (var setId in new[] { old, await PlanIdAsync(classmate), 999999 })
        {
            await RefusedAsync(HttpMethod.Post, Path(draft, Button), session, 409, "PLAN_CHANGED", Body(setId, draft));
        }

        Assert.Empty(Items(await StartAsync(session)));
    }

    [Fact]
    public async Task The_button_follows_the_rules_of_every_change_of_a_draft()
    {
        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var (_, classmate) = await JoinedStudentAsync();
        var draft = await StartAsync(session);
        var setId = await PlanIdAsync(session);

        await RefusedAsync(HttpMethod.Post, Path(draft, Button), classmate, 404, "NOT_FOUND", Body(setId, draft));
        await RefusedAsync(HttpMethod.Post, Path(draft, Button), session, 400, "INVALID_REQUEST", new { });
        await ChooseAsync(session, draft, Scenario.Courses[0].CourseId);
        await RefusedAsync(HttpMethod.Post, Path(draft, Button), session, 409, "CONFLICT", Body(setId, draft));
    }

    [Fact]
    public async Task The_advisor_can_press_it_for_a_student()
    {
        await PrepareAsync();
        var advisor = await AdvisorAsync();
        var (student, session) = await JoinedStudentAsync(advisor);
        var setId = await PlanIdAsync(session);
        var mine = await SessionAsync(LoginAsync(advisor.User));
        var draft = await StartAsync(mine, student, "طلب الطالب");

        var answer = await OkAsync(HttpMethod.Post, Path(draft, Button), mine, Body(setId, draft));

        Assert.Equal(AllCourses, Items(answer));
    }
}
