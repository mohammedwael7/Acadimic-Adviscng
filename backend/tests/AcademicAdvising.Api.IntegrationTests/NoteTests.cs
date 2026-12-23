using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>Notes are added and never changed. The student sees the shared ones only (FR-ADV-07).</summary>
[Trait("Task", "T11.2")]
[Trait("Task", "T26.3")]
[Trait("Gate", "T26")]
public sealed class NoteTests(SqlServerFixture sql) : MeetingTest(sql)
{
    [Fact]
    public async Task The_student_sees_shared_notes_and_the_advisor_sees_all()
    {
        var pair = await PairAsync();
        var studentId = pair.Student.StudentId;
        var hidden = await AddAsync(pair, new { studentId, noteText = "ملاحظة داخلية" });
        var shared = await AddAsync(pair, new { studentId, noteText = "راجع خطتك", isVisibleToStudent = true });

        var forStudent = await JsonAsync(GetAsync("notes?studentId=me", pair.StudentToken));
        Assert.Equal([shared], Ids(forStudent, "noteId"));
        Assert.Equal(1, forStudent.GetProperty("totalCount").GetInt32());
        var note = forStudent.GetProperty("items")[0];
        Assert.Equal(("راجع خطتك", pair.Advisor.User.FullNameAr), (Text(note, "noteText"), Text(note, "advisorName")));
        Assert.Equal([shared], Ids(await JsonAsync(GetAsync("notes", pair.StudentToken)), "noteId"));
        Assert.Equal([shared, hidden],
            Ids(await JsonAsync(GetAsync($"notes?studentId={studentId}", pair.AdvisorToken)), "noteId"));
    }

    [Fact]
    public async Task A_note_can_belong_to_a_meeting_of_the_same_student_only()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());
        var (mine, theirs) = (await RequestAsync(pair), await RequestAsync(other));
        var studentId = pair.Student.StudentId;

        await AddAsync(pair, new { studentId, noteText = "خارج اللقاء" });
        var linked = await AddAsync(pair, new { studentId, noteText = "في اللقاء", meetingId = mine });

        Assert.Equal([linked], Ids(await JsonAsync(
            GetAsync($"notes?studentId={studentId}&meetingId={mine}", pair.AdvisorToken)), "noteId"));
        Assert.Equal(["meetingId"], Fields(await RefusedAsync(NoteAsync(pair.AdvisorToken,
            new { studentId, noteText = "x", meetingId = theirs }), 400, "INVALID_REQUEST")));
    }

    [Fact]
    public async Task Notes_stay_inside_the_scope()
    {
        var (pair, other) = (await PairAsync(), await PairAsync());
        var foreign = other.Student.StudentId;

        await RefusedAsync(NoteAsync(pair.AdvisorToken, new { studentId = foreign, noteText = "x" }), 404, "NOT_FOUND");
        await RefusedAsync(GetAsync($"notes?studentId={foreign}", pair.AdvisorToken), 404, "NOT_FOUND");
        await RefusedAsync(GetAsync($"notes?studentId={foreign}", pair.StudentToken), 404, "NOT_FOUND");
        await RefusedAsync(
            NoteAsync(pair.StudentToken, new { studentId = pair.Student.StudentId, noteText = "x" }), 403, "FORBIDDEN");
    }

    [Fact]
    public async Task A_note_needs_a_student_and_a_text()
    {
        var pair = await PairAsync();

        var problem = await RefusedAsync(NoteAsync(pair.AdvisorToken, new { noteText = " " }), 400, "INVALID_REQUEST");

        Assert.Equal(["noteText", "studentId"], Fields(problem).Order());
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task A_note_cannot_be_changed_or_deleted(string method)
    {
        var pair = await PairAsync();
        var id = await AddAsync(pair, new { studentId = pair.Student.StudentId, noteText = "ثابتة" });

        var response = await SendAsync(new HttpMethod(method), $"notes/{id}", pair.AdvisorToken, new { noteText = "x" });

        Assert.Contains((int)response.StatusCode, new[] { 404, 405 });
    }

    private async Task<int> AddAsync(Pair pair, object body) =>
        (await JsonAsync(NoteAsync(pair.AdvisorToken, body), 201)).GetProperty("noteId").GetInt32();
}
