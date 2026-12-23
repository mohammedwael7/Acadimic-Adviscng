using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The advisor sets the time and place, or refuses (BR-MTG-01).</summary>
[Trait("Task", "T26.1")]
[Trait("Gate", "T26")]
public sealed class MeetingScheduleTests(SqlServerFixture sql) : MeetingTest(sql)
{
    [Fact]
    public async Task The_advisor_sets_the_time_and_place_and_the_student_is_told()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await JsonAsync(ScheduleAsync(pair.AdvisorToken, id, Tomorrow));
        var meeting = await JsonAsync(GetAsync($"meetings/{id}", pair.StudentToken));

        Assert.Equal(("Scheduled", "مكتب 12", "InPerson"),
            (Text(meeting, "status"), Text(meeting, "location"), Text(meeting, "meetingMode")));
        Assert.Equal($"{Tomorrow:yyyy-MM-ddTHH:mm:ss}Z", Text(meeting, "scheduledAt"));
        Assert.Equal(["MEETING_SCHEDULED"], await NotificationsAsync(pair.Student.User));
    }

    [Fact]
    public async Task A_time_with_an_offset_is_saved_as_utc()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        var meeting = await JsonAsync(SendAsync(HttpMethod.Put, $"meetings/{id}/schedule", pair.AdvisorToken,
            new { scheduledAt = $"{Tomorrow:yyyy-MM-dd}T12:00:00+02:00", location = "مكتب" }));

        Assert.Equal($"{Tomorrow:yyyy-MM-dd}T10:00:00Z", Text(meeting, "scheduledAt"));
    }

    [Fact]
    public async Task The_time_and_the_place_are_both_mandatory()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        var problem = await RefusedAsync(
            SendAsync(HttpMethod.Put, $"meetings/{id}/schedule", pair.AdvisorToken, new { }), 400, "INVALID_REQUEST");

        Assert.Equal(["location", "scheduledAt"], Fields(problem).Order());
    }

    [Fact]
    public async Task A_past_time_or_a_time_without_a_zone_is_refused()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await RefusedAsync(ScheduleAsync(pair.AdvisorToken, id, Clock.GetUtcNow().UtcDateTime.AddMinutes(-1)),
            400, "INVALID_REQUEST");
        await RefusedAsync(
            ScheduleAsync(pair.AdvisorToken, id, DateTime.SpecifyKind(Tomorrow, DateTimeKind.Unspecified)),
            400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task An_unknown_kind_of_meeting_is_refused()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await RefusedAsync(SendAsync(HttpMethod.Put, $"meetings/{id}/schedule", pair.AdvisorToken,
            new { scheduledAt = Tomorrow, location = "مكتب", meetingMode = 9 }), 400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task A_refusal_is_a_cancellation_with_a_reason()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await JsonAsync(CancelAsync(pair.AdvisorToken, id, "راجع شؤون الطلاب"));
        var meeting = await JsonAsync(GetAsync($"meetings/{id}", pair.StudentToken));

        Assert.Equal(("Cancelled", "راجع شؤون الطلاب"), (Text(meeting, "status"), Text(meeting, "cancelReason")));
        Assert.Equal(["MEETING_REJECTED"], await NotificationsAsync(pair.Student.User));
    }

    [Fact]
    public async Task Moving_a_meeting_tells_the_student_and_leaves_an_audit_entry()
    {
        var pair = await PairAsync();
        var id = await ScheduledAsync(pair);

        await JsonAsync(ScheduleAsync(pair.AdvisorToken, id, Tomorrow.AddDays(1), "مكتب 20"));

        Assert.Equal(["MEETING_SCHEDULED", "MEETING_RESCHEDULED"], await NotificationsAsync(pair.Student.User));
        var entry = await DbAsync(db => db.AuditLogs.SingleAsync(
            a => a.Action == "MEETING_RESCHEDULED" && a.EntityId == id.ToString(), Token));
        Assert.Equal((pair.Advisor.UserId, pair.Student.UserId), (entry.UserId, entry.AffectedUserId));
        Assert.Contains($"{Tomorrow:yyyy-MM-dd}", entry.OldValues);
        Assert.Contains($"{Tomorrow.AddDays(1):yyyy-MM-dd}", entry.NewValues);
    }

    [Fact]
    public async Task Sending_the_same_time_twice_tells_the_student_once()
    {
        var pair = await PairAsync();
        var id = await ScheduledAsync(pair);

        await JsonAsync(ScheduleAsync(pair.AdvisorToken, id, Tomorrow));

        Assert.Equal(["MEETING_SCHEDULED"], await NotificationsAsync(pair.Student.User));
    }

    [Fact]
    public async Task An_advisor_can_propose_a_meeting_with_its_time_at_once()
    {
        var pair = await PairAsync();

        var meeting = await JsonAsync(CreateAsync(pair.AdvisorToken, new
        {
            studentId = pair.Student.StudentId,
            topic = Topic,
            scheduledAt = Tomorrow,
            location = "https://meet.test/x",
            meetingMode = "Online",
        }), 201);

        Assert.Equal(("Scheduled", "Online"), (Text(meeting, "status"), Text(meeting, "meetingMode")));
        Assert.Equal(["MEETING_SCHEDULED"], await NotificationsAsync(pair.Student.User));
    }

    [Fact]
    public async Task An_advisor_names_the_student_and_gives_the_time_and_place_together()
    {
        var pair = await PairAsync();
        var studentId = pair.Student.StudentId;

        Assert.Equal(["studentId"], Fields(await RefusedAsync(
            CreateAsync(pair.AdvisorToken, new { topic = Topic }), 400, "INVALID_REQUEST")));
        Assert.Equal(["location"], Fields(await RefusedAsync(
            CreateAsync(pair.AdvisorToken, new { studentId, topic = Topic, scheduledAt = Tomorrow }),
            400, "INVALID_REQUEST")));
        Assert.Equal(["scheduledAt"], Fields(await RefusedAsync(
            CreateAsync(pair.AdvisorToken, new { studentId, topic = Topic, location = "مكتب" }),
            400, "INVALID_REQUEST")));
    }

    [Fact]
    public async Task An_advisor_reaches_only_the_meetings_of_current_students()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());
        var (mine, theirs) = (await RequestAsync(pair), await RequestAsync(other));

        Assert.Equal([mine], Ids(await JsonAsync(GetAsync("meetings", pair.AdvisorToken))));
        await RefusedAsync(GetAsync($"meetings/{theirs}", pair.AdvisorToken), 404, "NOT_FOUND");
        await RefusedAsync(ScheduleAsync(pair.AdvisorToken, theirs, Tomorrow), 404, "NOT_FOUND");
        await RefusedAsync(CancelAsync(pair.AdvisorToken, theirs), 404, "NOT_FOUND");
        await RefusedAsync(CreateAsync(pair.AdvisorToken,
            new { topic = Topic, studentId = other.Student.StudentId }), 404, "NOT_FOUND");

        await EndAssignmentAsync(pair.Student);

        Assert.Empty(Ids(await JsonAsync(GetAsync("meetings", pair.AdvisorToken))));
        await RefusedAsync(GetAsync($"meetings/{mine}", pair.AdvisorToken), 404, "NOT_FOUND");
        await RefusedAsync(ScheduleAsync(pair.AdvisorToken, mine, Tomorrow), 404, "NOT_FOUND");
        Assert.Equal([mine], Ids(await JsonAsync(GetAsync("meetings", pair.StudentToken))));
    }

    [Fact]
    public async Task A_new_advisor_does_not_take_over_the_meetings_of_the_former_one()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);
        await EndAssignmentAsync(pair.Student);
        var successor = await AdvisorAsync();
        await AssignAsync(pair.Student, successor);
        var token = await TokenAsync(LoginAsync(successor.User));

        Assert.Empty(Ids(await JsonAsync(GetAsync("meetings", token))));
        await RefusedAsync(ScheduleAsync(token, id, Tomorrow), 404, "NOT_FOUND");
        await JsonAsync(CancelAsync(pair.StudentToken, id));
    }

    [Fact]
    public async Task The_advisor_filters_by_student_and_sees_the_nearest_appointment_first()
    {
        var pair = await PairAsync();
        var second = await StudentAsync();
        await AssignAsync(second, pair.Advisor);
        var (late, soon) = (await RequestAsync(pair), await RequestAsync(pair));
        await JsonAsync(CreateAsync(pair.AdvisorToken, new { topic = Topic, studentId = second.StudentId }), 201);
        await JsonAsync(ScheduleAsync(pair.AdvisorToken, late, Tomorrow.AddDays(3)));
        await JsonAsync(ScheduleAsync(pair.AdvisorToken, soon, Tomorrow));

        Assert.Equal([soon, late], Ids(await JsonAsync(GetAsync("meetings?status=Scheduled", pair.AdvisorToken))));
        Assert.Equal(2, Ids(await JsonAsync(
            GetAsync($"meetings?studentId={pair.Student.StudentId}", pair.AdvisorToken))).Length);
        Assert.Equal(3, Ids(await JsonAsync(GetAsync("meetings", pair.AdvisorToken))).Length);
    }

    [Fact]
    public async Task When_both_sides_act_at_once_one_of_them_wins_whole()
    {
        var pair = await PairAsync();
        for (var round = 0; round < 5; round++)
        {
            var id = await RequestAsync(pair);

            var answers = await Task.WhenAll(
                CancelAsync(pair.StudentToken, id), CancelAsync(pair.AdvisorToken, id));

            Assert.Equal([200, 409], answers.Select(a => (int)a.StatusCode).Order());
        }
    }
}

/// <summary>After the meeting: completed or no-show, and nothing afterwards.</summary>
[Trait("Task", "T26.2")]
[Trait("Gate", "T26")]
public sealed class MeetingOutcomeTests(SqlServerFixture sql) : MeetingTest(sql)
{
    [Theory]
    [InlineData("complete", "Completed")]
    [InlineData("no-show", "NoShow")]
    public async Task The_advisor_records_what_happened(string action, string status)
    {
        var pair = await PairAsync();
        var id = await ScheduledAsync(pair);
        var early = await RefusedAsync(
            SendAsync(HttpMethod.Put, $"meetings/{id}/{action}", pair.AdvisorToken), 422, "RULE_VIOLATION");
        Assert.Equal("MEETING_NOT_STARTED", early.GetProperty("errors")[0].GetProperty("ruleCode").GetString());
        await MoveTimeToAsync(id);

        var meeting = await JsonAsync(SendAsync(HttpMethod.Put, $"meetings/{id}/{action}", pair.AdvisorToken));

        Assert.Equal(status, Text(meeting, "status"));
        Assert.Equal(status == "Completed", Text(meeting, "completedAt") is not null);
    }

    [Fact]
    public async Task A_request_without_a_time_cannot_be_completed()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);

        await RefusedAsync(CompleteAsync(pair.AdvisorToken, id), 409, "MEETING_NOT_SCHEDULED");
        await RefusedAsync(NoShowAsync(pair.AdvisorToken, id), 409, "MEETING_NOT_SCHEDULED");
    }

    [Fact]
    public async Task A_closed_meeting_does_not_change()
    {
        var pair = await PairAsync();
        var id = await RequestAsync(pair);
        await JsonAsync(CancelAsync(pair.AdvisorToken, id));

        await RefusedAsync(ScheduleAsync(pair.AdvisorToken, id, Tomorrow), 409, "MEETING_CLOSED");
        await RefusedAsync(CancelAsync(pair.StudentToken, id), 409, "MEETING_CLOSED");
        await RefusedAsync(CompleteAsync(pair.AdvisorToken, id), 409, "MEETING_NOT_SCHEDULED");
        Assert.Equal(["MEETING_REJECTED"], await NotificationsAsync(pair.Student.User));
    }

    /// <summary>The meeting is over, without moving the clock past the life of the access token.</summary>
    private Task<int> MoveTimeToAsync(int meetingId) => DbAsync(db => db.AdvisingMeetings
        .Where(m => m.MeetingId == meetingId)
        .ExecuteUpdateAsync(m => m.SetProperty(x => x.ScheduledAt, Clock.GetUtcNow().UtcDateTime.AddHours(-1)), Token));
}
