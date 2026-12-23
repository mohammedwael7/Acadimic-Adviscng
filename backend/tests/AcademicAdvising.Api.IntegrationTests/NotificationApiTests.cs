using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T10.3")]
public sealed class NotificationApiTests(SqlServerFixture sql) : AuthTest(sql)
{
    private Task<int> NotifyAsync(int userId, params string[] titles) => DbAsync(async db =>
    {
        var now = Clock.GetUtcNow().UtcDateTime;
        foreach (var title in titles)
        {
            var content = new NotificationContent("RISK_NEW", NotificationCategory.Risk, title, "نص");
            db.Add(Notification.InApp(userId, content, now));
            db.Add(Notification.ByEmail(userId, "a@test.edu", content));
            await db.SaveChangesAsync(Token);
        }

        return titles.Length;
    });

    private async Task<JsonElement> GetAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(200, (int)response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    private static string Titles(JsonElement page) => string.Join(
        ',', page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString()));

    private static (int Unread, int Total) Counts(JsonElement page) =>
        (page.GetProperty("unreadCount").GetInt32(), page.GetProperty("totalCount").GetInt32());

    [Fact]
    public async Task A_user_lists_their_own_notifications_page_by_page_newest_first()
    {
        var (student, other) = (await StudentAsync(), await StudentAsync());
        await NotifyAsync(student.UserId, "1", "2", "3");
        await NotifyAsync(other.UserId, "x");
        var token = (await SessionAsync(LoginAsync(student))).AccessToken;

        var first = await GetAsync("notifications?pageSize=2", token);
        var second = await GetAsync("notifications?pageSize=2&page=2", token);

        Assert.Equal(("3,2", "1"), (Titles(first), Titles(second)));
        Assert.Equal((3, 3), Counts(first));
        Assert.Equal("Risk", first.GetProperty("items")[0].GetProperty("category").GetString());
    }

    [Fact]
    public async Task Reading_one_then_all_changes_the_count_and_the_filter()
    {
        var advisor = await AdvisorAsync();
        await NotifyAsync(advisor.UserId, "1", "2", "3");
        var token = (await SessionAsync(LoginAsync(advisor.User))).AccessToken;
        var id = (await GetAsync("notifications", token)).GetProperty("items")[0].GetProperty("notificationId").GetInt64();

        // Twice is as good as once.
        Assert.Equal(204, (int)(await SendAsync(HttpMethod.Post, $"notifications/{id}/mark-read", token)).StatusCode);
        Assert.Equal(204, (int)(await SendAsync(HttpMethod.Post, $"notifications/{id}/mark-read", token)).StatusCode);

        var unread = await GetAsync("notifications?isRead=false", token);
        Assert.Equal(("2,1", (2, 2)), (Titles(unread), Counts(unread)));
        var read = await GetAsync("notifications?isRead=true", token);
        Assert.Equal(("3", (2, 1)), (Titles(read), Counts(read)));

        Assert.Equal(204, (int)(await SendAsync(HttpMethod.Post, "notifications/mark-all-read", token)).StatusCode);
        Assert.Equal((0, 3), Counts(await GetAsync("notifications", token)));
    }

    [Fact]
    public async Task Somebody_elses_notification_looks_like_one_that_does_not_exist()
    {
        var (student, other) = (await StudentAsync(), await StudentAsync());
        await NotifyAsync(other.UserId, "x");
        var token = (await SessionAsync(LoginAsync(student))).AccessToken;
        var otherToken = (await SessionAsync(LoginAsync(other))).AccessToken;
        var id = (await GetAsync("notifications", otherToken)).GetProperty("items")[0]
            .GetProperty("notificationId").GetInt64();

        await RefusedAsync(SendAsync(HttpMethod.Post, $"notifications/{id}/mark-read", token), 404, "NOT_FOUND");
        await SendAsync(HttpMethod.Post, "notifications/mark-all-read", token);

        Assert.Equal((1, 1), Counts(await GetAsync("notifications", otherToken)));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("isRead=maybe")]
    public async Task A_wrong_filter_is_refused(string query)
    {
        var token = (await SessionAsync(LoginAsync(await StudentAsync()))).AccessToken;

        await RefusedAsync(SendAsync(HttpMethod.Get, $"notifications?{query}", token), 400, "INVALID_REQUEST");
    }

    [Fact]
    [Trait("Task", "T10.4")]
    public async Task A_user_turns_email_off_and_on()
    {
        var student = await StudentAsync();
        var token = (await SessionAsync(LoginAsync(student))).AccessToken;
        Assert.Equal((true, false), await PreferencesAsync(SendAsync(HttpMethod.Get, "notifications/preferences", token)));

        Assert.Equal((false, false), await PreferencesAsync(
            SendAsync(HttpMethod.Put, "notifications/preferences", token, new { emailEnabled = false })));
        Assert.Equal((false, false), await PreferencesAsync(SendAsync(HttpMethod.Get, "notifications/preferences", token)));

        await RefusedAsync(
            SendAsync(HttpMethod.Put, "notifications/preferences", token, new { }), 400, "INVALID_REQUEST");
        await ChangeUserAsync(student.UserId, u => u.VerifyEmail(Clock.GetUtcNow().UtcDateTime));
        Assert.Equal((true, true), await PreferencesAsync(
            SendAsync(HttpMethod.Put, "notifications/preferences", token, new { emailEnabled = true })));

        static async Task<(bool Enabled, bool Verified)> PreferencesAsync(Task<HttpResponseMessage> sending)
        {
            var body = await (await sending).Content.ReadFromJsonAsync<JsonElement>(Token);
            return (body.GetProperty("emailEnabled").GetBoolean(), body.GetProperty("emailVerified").GetBoolean());
        }
    }
}
