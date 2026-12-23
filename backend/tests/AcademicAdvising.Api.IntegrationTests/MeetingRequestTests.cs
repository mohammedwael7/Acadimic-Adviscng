using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>Asking for a meeting, reading it and calling it off (docs 5.8).</summary>
[Trait("Task", "T11.1")]
[Trait("Gate", "T11")]
public sealed class MeetingRequestTests(SqlServerFixture sql) : MeetingTest(sql)
{
    [Fact]
    public async Task A_student_asks_with_a_topic_only_and_the_advisor_is_told()
    {
        var pair = await PairAsync();

        var response = await CreateAsync(pair.StudentToken, new { topic = $"  {Topic} " });
        var meeting = await JsonAsync(Task.FromResult(response), 201);

        Assert.Equal(("Requested", Topic), (Text(meeting, "status"), Text(meeting, "topic")));
        Assert.Equal(pair.Student.StudentId, meeting.GetProperty("studentId").GetInt32());
        Assert.Equal(pair.Advisor.AdvisorId, meeting.GetProperty("advisorId").GetInt32());
        Assert.Equal(pair.Student.User.FullNameAr, Text(meeting, "studentName"));
        Assert.Equal(pair.Advisor.User.FullNameAr, Text(meeting, "advisorName"));
        Assert.True(meeting.GetProperty("requestedByStudent").GetBoolean());
        Assert.Null(Text(meeting, "scheduledAt"));
        Assert.EndsWith($"/api/v1/meetings/{meeting.GetProperty("meetingId").GetInt32()}",
            response.Headers.Location!.ToString());
        Assert.Equal(["MEETING_REQUESTED"], await NotificationsAsync(pair.Advisor.User));
        Assert.Empty(await NotificationsAsync(pair.Student.User));
    }

    [Fact]
    public async Task The_other_side_is_told_by_email_too()
    {
        var pair = await PairAsync();

        await ScheduledAsync(pair);

        Assert.Equal(["MEETING_REQUESTED"], await EmailsAsync(pair.Advisor.User));
        Assert.Equal(["MEETING_SCHEDULED"], await EmailsAsync(pair.Student.User));

        Task<List<string>> EmailsAsync(User user) => DbAsync(db => db.Notifications
            .Where(n => n.UserId == user.UserId && n.Channel == NotificationChannel.Email)
            .Select(n => n.Type).ToListAsync(Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task The_topic_is_mandatory(string? topic)
    {
        var pair = await PairAsync();

        var problem = await RefusedAsync(CreateAsync(pair.StudentToken, new { topic }), 400, "INVALID_REQUEST");

        Assert.Equal(["topic"], Fields(problem));
    }

    [Fact]
    public async Task A_topic_longer_than_its_column_is_refused()
    {
        var pair = await PairAsync();

        await RefusedAsync(CreateAsync(pair.StudentToken, new { topic = new string('م', 201) }), 400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task A_student_cannot_choose_the_time()
    {
        var pair = await PairAsync();

        var problem = await RefusedAsync(CreateAsync(pair.StudentToken,
            new { topic = Topic, scheduledAt = Tomorrow, location = "مكتب" }), 400, "INVALID_REQUEST");

        Assert.Equal(["scheduledAt"], Fields(problem));
    }

    [Fact]
    public async Task A_student_without_a_current_advisor_is_told_why()
    {
        var pair = await PairAsync();
        await EndAssignmentAsync(pair.Student);

        var problem = await RefusedAsync(CreateAsync(pair.StudentToken, new { topic = Topic }), 422, "RULE_VIOLATION");

        Assert.Equal("NO_CURRENT_ADVISOR", problem.GetProperty("errors")[0].GetProperty("ruleCode").GetString());
    }

    [Fact]
    public async Task A_student_cannot_ask_in_the_name_of_another()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());

        await RefusedAsync(CreateAsync(pair.StudentToken,
            new { topic = Topic, studentId = other.Student.StudentId }), 404, "NOT_FOUND");
    }

    [Fact]
    public async Task Each_student_sees_only_their_own_meetings()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());
        var (mine, theirs) = (await RequestAsync(pair), await RequestAsync(other));

        Assert.Equal([mine], Ids(await JsonAsync(GetAsync("meetings", pair.StudentToken))));
        await JsonAsync(GetAsync($"meetings/{mine}", pair.StudentToken));
        await RefusedAsync(GetAsync($"meetings/{theirs}", pair.StudentToken), 404, "NOT_FOUND");
        await RefusedAsync(CancelAsync(pair.StudentToken, theirs), 404, "NOT_FOUND");
        await RefusedAsync(
            GetAsync($"meetings?studentId={other.Student.StudentId}", pair.StudentToken), 404, "NOT_FOUND");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_student_cancels_with_a_reason_before_or_after_the_time_is_set(bool scheduled)
    {
        var pair = await PairAsync();
        var id = scheduled ? await ScheduledAsync(pair) : await RequestAsync(pair);

        var meeting = await JsonAsync(CancelAsync(pair.StudentToken, id, "حُلت المشكلة"));

        Assert.Equal(("Cancelled", "حُلت المشكلة"), (Text(meeting, "status"), Text(meeting, "cancelReason")));
        Assert.Equal(["MEETING_REQUESTED", "MEETING_CANCELLED"], await NotificationsAsync(pair.Advisor.User));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Nobody_cancels_without_a_reason(string? reason)
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        Assert.Equal(["reason"],
            Fields(await RefusedAsync(CancelAsync(pair.StudentToken, id, reason), 400, "INVALID_REQUEST")));
        Assert.Equal(["reason"],
            Fields(await RefusedAsync(CancelAsync(pair.AdvisorToken, id, reason), 400, "INVALID_REQUEST")));
    }

    [Fact]
    public async Task Only_the_advisor_sets_the_time_and_closes_the_meeting()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await RefusedAsync(ScheduleAsync(pair.StudentToken, id, Tomorrow), 403, "FORBIDDEN");
        await RefusedAsync(CompleteAsync(pair.StudentToken, id), 403, "FORBIDDEN");
        await RefusedAsync(NoShowAsync(pair.StudentToken, id), 403, "FORBIDDEN");
    }

    [Theory]
    [InlineData(RoleName.ProgramCoordinator)]
    [InlineData(RoleName.Admin)]
    public async Task The_roles_of_phase_2_have_no_meetings_yet(RoleName role)
    {
        var token = await TokenAsync(LoginAsync(await StaffAsync(role)));

        await RefusedAsync(GetAsync("meetings", token), 403, "FORBIDDEN");
        await RefusedAsync(CreateAsync(token, new { topic = Topic }), 403, "FORBIDDEN");
        await RefusedAsync(GetAsync("notes?studentId=1", token), 403, "FORBIDDEN");
    }

    [Fact]
    public async Task The_list_is_paged_and_filtered_by_status()
    {
        var pair = await PairAsync();
        var ids = new[] { await RequestAsync(pair), await RequestAsync(pair), await RequestAsync(pair) };
        await JsonAsync(CancelAsync(pair.StudentToken, ids[1]));

        var requested = await JsonAsync(GetAsync("meetings?status=Requested", pair.StudentToken));
        Assert.Equal([ids[2], ids[0]], Ids(requested));

        var second = await JsonAsync(GetAsync("meetings?page=2&pageSize=2", pair.StudentToken));
        Assert.Equal([ids[0]], Ids(second));
        Assert.Equal((2, 2, 3), (second.GetProperty("page").GetInt32(), second.GetProperty("pageSize").GetInt32(),
            second.GetProperty("totalCount").GetInt32()));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("status=Rejected")]
    [InlineData("status=9")]
    public async Task A_wrong_filter_is_refused(string query)
    {
        var pair = await PairAsync();

        await RefusedAsync(GetAsync($"meetings?{query}", pair.StudentToken), 400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task An_advisor_proposes_a_meeting_about_a_risk_of_that_student()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());
        var (own, foreign) = (await RiskAsync(pair), await RiskAsync(other));

        var refused = await RefusedAsync(CreateAsync(pair.AdvisorToken,
            new { topic = Topic, studentId = pair.Student.StudentId, riskId = foreign }), 400, "INVALID_REQUEST");
        var meeting = await JsonAsync(CreateAsync(pair.AdvisorToken,
            new { topic = Topic, studentId = pair.Student.StudentId, riskId = own }), 201);

        Assert.Equal(["riskId"], Fields(refused));
        Assert.Equal(own, meeting.GetProperty("riskId").GetInt64());
        Assert.Equal("Requested", Text(meeting, "status"));
        Assert.False(meeting.GetProperty("requestedByStudent").GetBoolean());
        Assert.Equal(["MEETING_REQUESTED"], await NotificationsAsync(pair.Student.User));
    }

    private Task<long> RiskAsync(Pair pair) => DbAsync(async db =>
    {
        var now = Clock.GetUtcNow().UtcDateTime;
        var semesterId = await db.Semesters.Select(s => s.SemesterId).FirstAsync(Token);
        var run = new RiskDetectionRun(RunTrigger.Manual, semesterId, now);
        var risk = new AcademicRisk(pair.Student.StudentId, semesterId, RiskType.LowCgpa,
            new RiskFinding(RiskSeverity.Medium, "سبب"), run, now);
        db.Add(risk);
        await db.SaveChangesAsync(Token);
        return risk.RiskId;
    });
}
