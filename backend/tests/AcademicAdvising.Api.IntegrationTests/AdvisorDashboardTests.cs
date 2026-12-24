using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The advisor's first page: who needs follow-up, meetings and recent registrations (UC 5.5).</summary>
[Trait("Task", "T18.1")]
[Trait("Gate", "T18")]
public sealed class AdvisorDashboardTests(SqlServerFixture sql) : AdvisorTest(sql)
{
    private Task<JsonElement> DashboardAsync(string token) => GetAsync("advisor/dashboard", token);

    private Task<AdvisingMeeting> MeetingAsync(Student student, Advisor advisor, TimeSpan? startsIn = null)
    {
        var meeting = new AdvisingMeeting(student.StudentId, advisor.AdvisorId, student.UserId, "مراجعة");
        if (startsIn is { } wait)
        {
            // Planned a month ago, so the test can also have a meeting in the past.
            meeting.Schedule(UtcNow + wait, "مكتب 5", UtcNow.AddDays(-30));
        }

        return AddAsync(meeting);
    }

    private async Task<RegistrationPeriod> PeriodAsync()
    {
        var semester = await SemesterAsync();
        return await AddAsync(new RegistrationPeriod(
            semester.SemesterId, PeriodType.Regular, UtcNow.AddDays(-30), UtcNow.AddDays(30)));
    }

    private Task<RegistrationRequest> RequestAsync(
        Student student, RegistrationPeriod period, DateTime? confirmedAt = null, bool cancelled = false)
    {
        var request = RegistrationRequest.StartSelf(
            student.StudentId, period.SemesterId, period.PeriodId, student.UserId);
        return SaveAsync();

        async Task<RegistrationRequest> SaveAsync()
        {
            if (confirmedAt is { } at)
            {
                request.AddCourse((await CourseAsync()).CourseId);
                request.RecordValidation([new("CREDIT_MAX", ValidationSeverity.Pass, "مقبول", at)]);
                request.Confirm(3, null, at);
            }

            if (cancelled)
            {
                request.Cancel();
            }

            return await AddAsync(request);
        }
    }

    private static string[] Alerts(JsonElement dashboard, string type) =>
        [.. dashboard.List("alerts").Where(a => a.Text("type") == type).Select(a => a.Text("text")!)];

    [Fact]
    public async Task A_new_advisor_gets_an_empty_page()
    {
        var (_, token) = await SignedInAdvisorAsync();

        var page = await DashboardAsync(token);

        var stats = page.GetProperty("stats");
        Assert.All(["students", "newRegistrations", "atRisk", "upcomingMeetings"], s => Assert.Equal(0, stats.Int(s)));
        Assert.All(["upcomingMeetings", "alerts", "followUp", "recentRegistrations"],
            list => Assert.Empty(page.List(list)));
    }

    [Fact]
    public async Task Students_who_need_follow_up_are_listed_with_the_worst_first()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (low, high, medium, _) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor),
            await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await RiskAsync(low, RiskSeverity.Low);
        await RiskAsync(high, RiskSeverity.High);
        await RiskAsync(high, RiskSeverity.Low, RiskType.LowCgpa);
        await RiskAsync(medium);

        var page = await DashboardAsync(token);

        Assert.Equal((4, 3), (page.GetProperty("stats").Int("students"), page.GetProperty("stats").Int("atRisk")));
        Assert.Equal([high.StudentId, medium.StudentId, low.StudentId], StudentIds(page.List("followUp")));
        Assert.Equal(["High", "Low"], page.List("followUp")[0].List("risks").Select(r => r.Text("severity")));
    }

    [Fact]
    public async Task A_student_with_a_warning_and_no_risk_needs_follow_up_too()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (warned, risky) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await WarningAsync(warned, warned.AdmissionSemesterId);
        await RiskAsync(risky, RiskSeverity.Low);

        var page = await DashboardAsync(token);

        Assert.Equal(2, page.GetProperty("stats").Int("atRisk"));
        Assert.Equal([risky.StudentId, warned.StudentId], StudentIds(page.List("followUp")));
    }

    [Fact]
    public async Task The_follow_up_list_is_short_and_the_count_is_complete()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        for (var i = 0; i < 6; i++)
        {
            await RiskAsync(await StudentOfAsync(advisor));
        }

        var page = await DashboardAsync(token);

        Assert.Equal((5, 6), (page.List("followUp").Count, page.GetProperty("stats").Int("atRisk")));
    }

    [Fact]
    public async Task Upcoming_meetings_are_those_of_the_next_seven_days_nearest_first()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (student, former) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        var later = await MeetingAsync(student, advisor, TimeSpan.FromDays(6));
        var sooner = await MeetingAsync(student, advisor, TimeSpan.FromHours(3));
        await MeetingAsync(student, advisor, TimeSpan.FromDays(8));
        await MeetingAsync(student, advisor, TimeSpan.FromDays(-1));
        await MeetingAsync(former, advisor, TimeSpan.FromDays(1));
        await EndAssignmentAsync(former);

        var page = await DashboardAsync(token);

        Assert.Equal([sooner.MeetingId, later.MeetingId],
            page.List("upcomingMeetings").Select(m => m.Int("meetingId")));
        Assert.Equal((student.User.FullNameAr, "مكتب 5"),
            (page.List("upcomingMeetings")[0].Text("studentNameAr"), page.List("upcomingMeetings")[0].Text("location")));
        Assert.Equal(2, page.GetProperty("stats").Int("upcomingMeetings"));
    }

    [Fact]
    public async Task A_meeting_request_is_an_alert_until_the_advisor_answers()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        var request = await MeetingAsync(student, advisor);
        await MeetingAsync(student, advisor, TimeSpan.FromDays(1));

        var alert = Assert.Single((await DashboardAsync(token)).List("alerts"));

        Assert.Equal(("Meeting", request.MeetingId, student.StudentId),
            (alert.Text("type"), alert.Int("meetingId"), alert.Int("studentId")));
        Assert.Contains(student.User.FullNameAr, alert.Text("text"));
    }

    [Fact]
    public async Task An_active_warning_is_an_alert_until_the_student_has_an_improvement_plan()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        var first = await WarningAsync(student, student.AdmissionSemesterId);
        await WarningAsync(student, student.AdmissionSemesterId, number: 2);

        Assert.Contains("إنذار ثانٍ", Assert.Single(Alerts(await DashboardAsync(token), "Warning")));

        await AddAsync(new ImprovementPlan(
            student.StudentId, advisor.AdvisorId, "رفع المعدل", Today, warningId: first.WarningId));
        Assert.Empty(Alerts(await DashboardAsync(token), "Warning"));
    }

    [Fact]
    public async Task A_low_cgpa_warning_waits_for_the_publication_of_the_cgpa()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        var semester = await SemesterAsync();
        await WarningAsync(student, semester.SemesterId, WarningReason.LowCgpa);

        Assert.Empty(Alerts(await DashboardAsync(token), "Warning"));
        await PublishAsync(semester, ResultType.CumulativeGpa);
        Assert.Single(Alerts(await DashboardAsync(token), "Warning"));
    }

    [Fact]
    public async Task A_streaming_case_is_an_alert_until_the_student_is_told()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        var round = await SemesterAsync();
        var choice = new StudentProgramChoice(student.StudentId, 2, 1, round.SemesterId);
        choice.Decide(assigned: false, UtcNow);
        await AddAsync(choice);

        var alert = Assert.Single((await DashboardAsync(token)).List("alerts"));
        Assert.Equal(("Streaming", student.StudentId), (alert.Text("type"), alert.Int("studentId")));

        await SendAsync(HttpMethod.Post, $"advisor/streaming-cases/{student.StudentId}/notify", token);
        Assert.Empty((await DashboardAsync(token)).List("alerts"));
    }

    [Fact]
    public async Task Recent_registrations_show_the_latest_request_of_each_student()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (first, second, former) =
            (await StudentOfAsync(advisor), await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        var (period, next) = (await PeriodAsync(), await PeriodAsync());
        await RequestAsync(first, period, UtcNow.AddDays(-8));
        await RequestAsync(second, period, UtcNow.AddDays(-2));
        Clock.Advance(TimeSpan.FromMinutes(1));
        var draft = await RequestAsync(first, next);
        await RequestAsync(former, period, UtcNow);
        await EndAssignmentAsync(former);

        var page = await DashboardAsync(token);

        var rows = page.List("recentRegistrations");
        Assert.Equal([(first.StudentId, "Draft"), (second.StudentId, "Confirmed")],
            rows.Select(r => (r.Int("studentId"), r.Text("status")!)));
        Assert.Equal((draft.RequestId, next.SemesterId), (rows[0].Int("requestId"), rows[0].Int("semesterId")));

        // One was confirmed eight days ago, and the draft is not a registration yet.
        Assert.Equal(1, page.GetProperty("stats").Int("newRegistrations"));
    }
}
