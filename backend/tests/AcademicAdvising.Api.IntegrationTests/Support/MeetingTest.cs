using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests.Support;

/// <summary>A student and their advisor, both signed in.</summary>
public sealed record Pair(Student Student, Advisor Advisor, string StudentToken, string AdvisorToken);

public abstract class MeetingTest(SqlServerFixture sql) : AuthTest(sql)
{
    protected const string Topic = "مراجعة خطة التسجيل";

    protected DateTime Tomorrow => Clock.GetUtcNow().UtcDateTime.Date.AddDays(1).AddHours(10);

    protected async Task<Pair> PairAsync()
    {
        var (student, advisor) = (await StudentAsync(), await AdvisorAsync());
        await AssignAsync(student, advisor);
        return new(student, advisor, await TokenAsync(LoginAsync(student)), await TokenAsync(LoginAsync(advisor.User)));
    }

    protected static async Task<string> TokenAsync(Task<HttpResponseMessage> login) =>
        (await SessionAsync(login)).AccessToken;

    protected Task<int> EndAssignmentAsync(Student student) => DbAsync(async db =>
    {
        (await db.AdvisorAssignments.SingleAsync(a => a.StudentId == student.StudentId && a.EffectiveTo == null, Token))
            .End(new DateOnly(2026, 10, 1));
        return await db.SaveChangesAsync(Token);
    });

    protected Task<HttpResponseMessage> GetAsync(string path, string token) => SendAsync(HttpMethod.Get, path, token);

    protected Task<HttpResponseMessage> CreateAsync(string token, object body) =>
        SendAsync(HttpMethod.Post, "meetings", token, body);

    protected Task<HttpResponseMessage> ScheduleAsync(string token, int id, DateTime at, string location = "مكتب 12") =>
        SendAsync(HttpMethod.Put, $"meetings/{id}/schedule", token,
            new { scheduledAt = at, location, meetingMode = "InPerson" });

    protected Task<HttpResponseMessage> CancelAsync(string token, int id, string? reason = "ظرف طارئ") =>
        SendAsync(HttpMethod.Post, $"meetings/{id}/cancel", token, new { reason });

    protected Task<HttpResponseMessage> CompleteAsync(string token, int id) =>
        SendAsync(HttpMethod.Put, $"meetings/{id}/complete", token);

    protected Task<HttpResponseMessage> NoShowAsync(string token, int id) =>
        SendAsync(HttpMethod.Put, $"meetings/{id}/no-show", token);

    protected Task<HttpResponseMessage> NoteAsync(string token, object body) =>
        SendAsync(HttpMethod.Post, "notes", token, body);

    protected async Task<int> RequestAsync(Pair pair) =>
        (await JsonAsync(CreateAsync(pair.StudentToken, new { topic = Topic }), 201)).GetProperty("meetingId").GetInt32();

    protected async Task<int> ScheduledAsync(Pair pair)
    {
        var id = await RequestAsync(pair);
        await JsonAsync(ScheduleAsync(pair.AdvisorToken, id, Tomorrow));
        return id;
    }

    protected static async Task<JsonElement> JsonAsync(Task<HttpResponseMessage> sending, int status = 200)
    {
        var response = await sending;
        Assert.Equal(status, (int)response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    protected static string? Text(JsonElement json, string property) => json.GetProperty(property).GetString();

    protected static int[] Ids(JsonElement page, string property = "meetingId") =>
        [.. page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty(property).GetInt32())];

    protected static string[] Fields(JsonElement problem) =>
        [.. problem.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("field").GetString()!).Distinct()];

    /// <summary>The types of the in-app notifications a user received, oldest first.</summary>
    protected Task<List<string>> NotificationsAsync(User user) => DbAsync(db => db.Notifications
        .Where(n => n.UserId == user.UserId && n.Channel == NotificationChannel.InApp)
        .OrderBy(n => n.NotificationId).Select(n => n.Type).ToListAsync(Token));
}
