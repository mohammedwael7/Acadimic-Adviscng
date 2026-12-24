using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The student's first page (FR-PROF-01).</summary>
[Trait("Task", "T07.5")]
[Trait("Gate", "T07")]
public sealed class StudentDashboardTests(SqlServerFixture sql) : AdvisorTest(sql)
{
    private const string Mine = "students/me/dashboard";

    private static string Of(Student student) => $"students/{student.StudentId}/dashboard";

    private Task MeetAsync(Student student, Advisor advisor, string topic, TimeSpan? startsIn)
    {
        var meeting = new AdvisingMeeting(student.StudentId, advisor.AdvisorId, student.UserId, topic);
        if (startsIn is { } wait)
        {
            // Planned a month ago, so the test can also have a meeting in the past.
            meeting.Schedule(UtcNow + wait, "مكتب 5", UtcNow.AddDays(-30));
        }

        return AddAsync(meeting);
    }

    [Fact]
    public async Task A_new_student_has_an_empty_page_and_no_error()
    {
        var student = await StudentAsync();

        var page = await GetAsync(Mine, await TokenOfAsync(student));

        Assert.Equal(student.StudentId, page.Int("studentId"));
        Assert.Equal(student.User.FullNameAr, page.Text("fullNameAr"));
        Assert.Equal((1, 0), (page.Int("academicLevel"), page.Int("earnedCredits")));
        Assert.Equal("MATH", page.GetProperty("division").Text("code"));
        Assert.Equal(146, page.GetProperty("progress").Int("totalRequired"));
        Assert.All(["program", "cumulativeGpa", "standing", "lastResults", "advisor", "nextMeeting"],
            field => Assert.True(page.IsNull(field), field));
        Assert.Empty(page.List("activeRisks"));
        Assert.Equal(0, page.GetProperty("notifications").Int("unreadCount"));
    }

    [Fact]
    public async Task The_figures_change_only_when_the_results_are_published()
    {
        var student = await StudentAsync();
        var (first, second) = (await SemesterAsync(), await SemesterAsync());
        await ResultAsync(student, first, await CourseAsync(), points: 3m);
        await ResultAsync(student, second, await CourseAsync(), points: 3m);
        await ResultAsync(student, second, await CourseAsync(), "ر", 0m);
        await CloseAsync(student, first, second);
        await PublishAsync(first, Everything);
        var token = await TokenOfAsync(student);

        var before = await GetAsync(Mine, token);
        await PublishAsync(second, Everything);
        var after = await GetAsync(Mine, token);

        Assert.Equal((3.00m, 3), (before.Decimal("cumulativeGpa"), before.Int("earnedCredits")));
        Assert.Equal((first.SemesterId, 3.00m, 3), Last(before));
        Assert.Equal((2.00m, 6), (after.Decimal("cumulativeGpa"), after.Int("earnedCredits")));
        Assert.Equal((second.SemesterId, 1.50m, 3), Last(after));

        static (int, decimal, int) Last(JsonElement page)
        {
            var last = page.GetProperty("lastResults");
            return (last.GetProperty("semester").Int("semesterId"), last.Decimal("semesterGpa"), last.Int("earnedCredits"));
        }
    }

    [Fact]
    public async Task The_open_risks_come_with_the_most_severe_first()
    {
        var student = await StudentAsync();
        await RiskAsync(student, RiskSeverity.Medium);
        await RiskAsync(student, RiskSeverity.High, RiskType.RepeatedFailure);
        await RiskAsync(student, RiskSeverity.High, RiskType.LowCgpa, resolved: true);

        var page = await GetAsync(Mine, await TokenOfAsync(student));

        Assert.Equal(["RepeatedFailure", "BehindPlan"], page.List("activeRisks").Select(r => r.Text("type")));
    }

    [Fact]
    public async Task The_next_meeting_is_the_nearest_one_that_has_not_started()
    {
        var advisor = await AdvisorAsync();
        var student = await StudentOfAsync(advisor);
        await MeetAsync(student, advisor, "بلا موعد", null);
        await MeetAsync(student, advisor, "فات", TimeSpan.FromDays(-1));
        await MeetAsync(student, advisor, "بعيد", TimeSpan.FromDays(9));
        await MeetAsync(student, advisor, "قريب", TimeSpan.FromDays(2));

        var page = await GetAsync(Mine, await TokenOfAsync(student));

        Assert.Equal("قريب", page.GetProperty("nextMeeting").Text("topic"));
        Assert.Equal(advisor.AdvisorId, page.GetProperty("advisor").Int("advisorId"));
    }

    [Fact]
    public async Task Only_the_student_sees_the_notifications()
    {
        var (advisor, advisorToken) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        foreach (var number in Enumerable.Range(1, 6))
        {
            await AddAsync(Notification.InApp(
                student.UserId, new("RISK_NEW", NotificationCategory.Risk, $"{number}", "نص"), UtcNow));
        }

        var own = (await GetAsync(Mine, await TokenOfAsync(student))).GetProperty("notifications");
        var advisors = await GetAsync(Of(student), advisorToken);

        Assert.Equal((6, "6,5,4,3,2"),
            (own.Int("unreadCount"), string.Join(',', own.List("items").Select(n => n.Text("title")))));
        Assert.Equal(student.StudentId, advisors.Int("studentId"));
        Assert.True(advisors.IsNull("notifications"));
    }

    [Fact]
    public async Task A_new_advisor_does_not_see_the_meeting_with_the_former_one()
    {
        var former = await AdvisorAsync();
        var student = await StudentOfAsync(former);
        await MeetAsync(student, former, "مع المرشد السابق", TimeSpan.FromDays(2));
        await EndAssignmentAsync(student);

        var page = await GetAsync(Of(student), await AdvisorTokenOfAsync(student));

        Assert.True(page.IsNull("nextMeeting"));
    }

    [Fact]
    public async Task Nobody_else_reaches_the_page()
    {
        var student = await StudentAsync();
        var (_, otherAdvisor) = await SignedInAdvisorAsync();

        await RefusedAsync(SendAsync(HttpMethod.Get, Of(student), await TokenOfAsync(await StudentAsync())), 404, "NOT_FOUND");
        await RefusedAsync(SendAsync(HttpMethod.Get, Of(student), otherAdvisor), 404, "NOT_FOUND");
        Assert.Equal(401, (int)(await SendAsync(HttpMethod.Get, Of(student))).StatusCode);
    }
}

/// <summary>A database of its own, because the page names no semester and shows whatever is open.</summary>
public sealed class DashboardDatabase(SqlServerFixture sql) : IAsyncLifetime
{
    private ServiceProvider _services = null!;

    public string ConnectionString { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        _services = await sql.CreateApplicationAsync();
        await using var scope = _services.CreateAsyncScope();
        ConnectionString = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!;
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}

[Trait("Task", "T07.5")]
[Trait("Gate", "T07")]
public sealed class StudentDashboardRegistrationTests(DashboardDatabase database)
    : RegistrationApiTest(database.ConnectionString), IClassFixture<DashboardDatabase>
{
    private async Task<JsonElement> RegistrationAsync(Session session) =>
        (await OkAsync(HttpMethod.Get, "students/me/dashboard", session)).GetProperty("registration");

    private static (string? State, int Total, int Courses, int Registered) Summary(JsonElement registration) => (
        registration.Text("state"), registration.Int("totalCredits"), registration.List("courses").Count,
        registration.List("courses").Count(c => c.GetProperty("isRegistered").GetBoolean()));

    private async Task<(string Path, object Version)> DraftAsync(Session session, params int[] courseIds)
    {
        var draft = await OkAsync(HttpMethod.Post, "registration-requests", session, new { semesterId = SemesterId });
        var path = $"registration-requests/{draft.Int("requestId")}";
        draft = await OkAsync(HttpMethod.Put, $"{path}/items", session,
            new { courseIds, rowVersion = draft.Text("rowVersion") });
        return (path, new { rowVersion = draft.Text("rowVersion") });
    }

    /// <summary>One test, because each step needs the one before it.</summary>
    [Fact]
    public async Task The_registration_is_followed_from_before_it_opens_until_after_it_closes()
    {
        var early = await StudentAsync();
        Assert.Equal(JsonValueKind.Null, (await RegistrationAsync(await SessionAsync(LoginAsync(early)))).ValueKind);

        await PrepareAsync();
        var (_, session) = await JoinedStudentAsync();
        var open = await RegistrationAsync(session);
        Assert.Equal(("NotStarted", 0, 0, 0), Summary(open));
        Assert.Equal((SemesterId, "Regular", 14, 19), (open.GetProperty("semester").Int("semesterId"),
            open.Text("periodType"), open.Int("minCredits"), open.Int("maxCredits")));

        var (path, version) = await DraftAsync(session, Scenario.FifteenHours);
        Assert.Equal(("Draft", 15, 5, 0), Summary(await RegistrationAsync(session)));

        await OkAsync(HttpMethod.Post, $"{path}/confirm", session, version);
        Assert.Equal(("Registered", 15, 5, 5), Summary(await RegistrationAsync(session)));

        // A second request adds to the semester.
        await DraftAsync(session, Scenario.Courses[5].CourseId);
        Assert.Equal(("Draft", 18, 6, 5), Summary(await RegistrationAsync(session)));

        var addDropId = 0;

        // In the add/drop week a new request holds the whole semester. The old draft still only adds.
        await ArrangeAsync(async s =>
        {
            await s.MoveToPeriodAsync(PeriodType.AddDrop);
            addDropId = s.Period.PeriodId;
        });
        Assert.Equal(("Draft", 18, 6, 5), Summary(await RegistrationAsync(session)));
        await DraftAsync(session, [.. Scenario.FifteenHours.Take(4)]);
        Assert.Equal(("Draft", 12, 4, 4), Summary(await RegistrationAsync(session)));

        // A low average lowers the student's own limit.
        var (weak, weakSession) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.AddPastResultAsync(weak, Scenario.Courses[0], passed: false, cgpa: 0.8m));
        Assert.Equal(14, (await RegistrationAsync(weakSession)).Int("maxCredits"));

        await DbAsync(async db =>
        {
            (await db.Students.SingleAsync(s => s.StudentId == weak.StudentId, Token)).Graduate(new(2026, 9, 1));
            (await db.Semesters.SingleAsync(s => s.SemesterId == SemesterId, Token)).Start();
            return await db.SaveChangesAsync(Token);
        });
        Assert.Equal("Closed", (await RegistrationAsync(weakSession)).Text("state"));

        await DbAsync(async db =>
        {
            (await db.RegistrationPeriods.SingleAsync(p => p.PeriodId == addDropId, Token)).Close(null);
            return await db.SaveChangesAsync(Token);
        });
        var closed = await RegistrationAsync(session);
        Assert.Equal(("Closed", 15, 5, 5), Summary(closed));
        Assert.True(closed.IsNull("closesAt") && closed.IsNull("maxCredits"));
    }
}
