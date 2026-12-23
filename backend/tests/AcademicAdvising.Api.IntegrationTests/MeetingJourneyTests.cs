using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The gate of T11 and T26: scenario 13 of the SRS, from the request to the shared note.</summary>
[Trait("Gate", "T11")]
[Trait("Gate", "T26")]
public sealed class MeetingJourneyTests(SqlServerFixture sql) : MeetingTest(sql)
{
    [Fact]
    public async Task One_request_is_met_and_another_is_refused()
    {
        var pair = await PairAsync();
        var (accepted, refused) = (await RequestAsync(pair), await RequestAsync(pair));

        // The advisor finds both, answers each one, and moves the first.
        Assert.Equal([refused, accepted],
            Ids(await JsonAsync(GetAsync("meetings?status=Requested", pair.AdvisorToken))));
        await JsonAsync(ScheduleAsync(pair.AdvisorToken, accepted, Tomorrow));
        await JsonAsync(CancelAsync(pair.AdvisorToken, refused, "الموضوع يخص شؤون الطلاب"));
        await JsonAsync(ScheduleAsync(pair.AdvisorToken, accepted, Tomorrow.AddDays(1), "مكتب 20"));

        // The student sees the new time and the reason, and was told each time.
        var first = await JsonAsync(GetAsync($"meetings/{accepted}", pair.StudentToken));
        Assert.Equal(("Scheduled", "مكتب 20"), (Text(first, "status"), Text(first, "location")));
        var second = await JsonAsync(GetAsync($"meetings/{refused}", pair.StudentToken));
        Assert.Equal(("Cancelled", "الموضوع يخص شؤون الطلاب"), (Text(second, "status"), Text(second, "cancelReason")));
        Assert.Equal(["MEETING_SCHEDULED", "MEETING_REJECTED", "MEETING_RESCHEDULED"],
            await NotificationsAsync(pair.Student.User));

        // The meeting takes place. The row moves instead of the clock, because the tokens live for 15 minutes.
        await DbAsync(db => db.AdvisingMeetings.Where(m => m.MeetingId == accepted).ExecuteUpdateAsync(
            m => m.SetProperty(x => x.ScheduledAt, Clock.GetUtcNow().UtcDateTime.AddHours(-1)), Token));
        await JsonAsync(CompleteAsync(pair.AdvisorToken, accepted));
        await JsonAsync(NoteAsync(pair.AdvisorToken, new
        {
            studentId = pair.Student.StudentId,
            meetingId = accepted,
            noteText = "ابدأ بمقررات المستوى",
            isVisibleToStudent = true,
        }), 201);

        Assert.Equal("Completed", Text(await JsonAsync(GetAsync($"meetings/{accepted}", pair.StudentToken)), "status"));
        var notes = await JsonAsync(GetAsync($"notes?meetingId={accepted}", pair.StudentToken));
        Assert.Equal("ابدأ بمقررات المستوى", Text(notes.GetProperty("items")[0], "noteText"));
    }
}
