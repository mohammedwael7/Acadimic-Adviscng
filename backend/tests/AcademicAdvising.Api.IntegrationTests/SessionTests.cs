using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T05.4")]
public sealed class SessionTests(SqlServerFixture sql) : AuthTest(sql)
{
    private const string NewPassword = "a new passphrase";

    private Task<HttpResponseMessage> ChangeAsync(Session session, string current, string next) => PostAsync(
        "change-password", new { currentPassword = current, newPassword = next }, session.AccessToken);

    [Fact]
    public async Task A_refresh_token_gives_a_new_pair_and_only_its_hash_is_stored()
    {
        var user = await StaffAsync();
        var first = await SessionAsync(LoginAsync(user));

        var second = await SessionAsync(RefreshAsync(first.RefreshToken));

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(first.User, second.User);
        await SessionAsync(RefreshAsync(second.RefreshToken));
        var stored = await DbAsync(db => db.RefreshTokens.Where(t => t.UserId == user.UserId)
            .Select(t => t.TokenHash).ToListAsync(Token));
        Assert.Equal(3, stored.Count);
        Assert.DoesNotContain(first.RefreshToken, stored);
    }

    [Fact]
    public async Task Using_a_token_twice_ends_that_session_and_no_other()
    {
        var user = await StaffAsync();
        var phone = await SessionAsync(LoginAsync(user));
        Clock.Advance(TimeSpan.FromMinutes(1));
        var laptop = await SessionAsync(LoginAsync(user));
        var renewed = await SessionAsync(RefreshAsync(laptop.RefreshToken));

        await RefusedAsync(RefreshAsync(laptop.RefreshToken), 401, "SESSION_ENDED");

        await RefusedAsync(RefreshAsync(renewed.RefreshToken), 401, "SESSION_ENDED");
        await SessionAsync(RefreshAsync(phone.RefreshToken));
        Assert.Single(await AuditAsync(user.UserId), "REFRESH_TOKEN_REUSED");
    }

    [Fact]
    public async Task Two_uses_at_the_same_moment_do_not_give_two_sessions()
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync()));

        var answers = await Task.WhenAll(
            RefreshAsync(session.RefreshToken), RefreshAsync(session.RefreshToken), RefreshAsync(session.RefreshToken));

        Assert.Single(answers, a => a.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Renewing_does_not_extend_the_session_past_seven_days()
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync()));
        Clock.Advance(TimeSpan.FromDays(6));
        session = await SessionAsync(RefreshAsync(session.RefreshToken));
        Clock.Advance(TimeSpan.FromDays(1));

        await RefusedAsync(RefreshAsync(session.RefreshToken), 401, "SESSION_ENDED");
    }

    [Fact]
    public async Task A_deactivated_user_and_an_unknown_token_get_nothing()
    {
        var user = await StaffAsync();
        var session = await SessionAsync(LoginAsync(user));
        await ChangeUserAsync(user.UserId, u => u.Deactivate());

        await RefusedAsync(RefreshAsync(session.RefreshToken), 401, "SESSION_ENDED");
        await RefusedAsync(RefreshAsync("unknown"), 401, "SESSION_ENDED");
        await RefusedAsync(SendAsync(HttpMethod.Get, "auth/me", session.AccessToken), 401, "UNAUTHENTICATED");
    }

    [Fact]
    public async Task Logout_ends_this_session_only_and_can_be_repeated()
    {
        var user = await StaffAsync();
        var phone = await SessionAsync(LoginAsync(user));
        Clock.Advance(TimeSpan.FromSeconds(5));
        var laptop = await SessionAsync(LoginAsync(user));

        for (var i = 0; i < 2; i++)
        {
            var response = await PostAsync("logout", new { refreshToken = laptop.RefreshToken }, laptop.AccessToken);
            Assert.Equal(204, (int)response.StatusCode);
        }

        await RefusedAsync(RefreshAsync(laptop.RefreshToken), 401, "SESSION_ENDED");
        await SessionAsync(RefreshAsync(phone.RefreshToken));
    }

    [Fact]
    public async Task Nobody_can_log_somebody_else_out()
    {
        var victim = await SessionAsync(LoginAsync(await StaffAsync()));
        var other = await SessionAsync(LoginAsync(await StaffAsync()));

        await PostAsync("logout", new { refreshToken = victim.RefreshToken }, other.AccessToken);

        await SessionAsync(RefreshAsync(victim.RefreshToken));
    }

    [Fact]
    public async Task Me_describes_the_signed_in_user_and_is_never_cached()
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync()));

        var response = await SendAsync(HttpMethod.Get, "auth/me", session.AccessToken);

        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Equal(session.User, await response.Content.ReadFromJsonAsync<SessionUser>(Token));
    }

    [Fact]
    public async Task A_temporary_password_opens_nothing_until_it_is_changed()
    {
        var user = await StaffAsync(temporaryPassword: true);
        var session = await SessionAsync(LoginAsync(user));
        Assert.True(session.User.MustChangePassword);
        await RefusedAsync(
            SendAsync(HttpMethod.Get, "probe-students/1", session.AccessToken), 403, "PASSWORD_CHANGE_REQUIRED");
        Assert.Equal(200, (int)(await SendAsync(HttpMethod.Get, "auth/me", session.AccessToken)).StatusCode);

        // A renewed token must not get around it.
        session = await SessionAsync(RefreshAsync(session.RefreshToken));
        await RefusedAsync(
            SendAsync(HttpMethod.Get, "probe-students/1", session.AccessToken), 403, "PASSWORD_CHANGE_REQUIRED");

        session = await SessionAsync(ChangeAsync(session, Password, NewPassword));

        Assert.False(session.User.MustChangePassword);
        await RefusedAsync(SendAsync(HttpMethod.Get, "probe-students/1", session.AccessToken), 404, "NOT_FOUND");
    }

    [Fact]
    public async Task Changing_the_password_signs_the_other_devices_out()
    {
        var user = await StaffAsync();
        var other = await SessionAsync(LoginAsync(user));
        Clock.Advance(TimeSpan.FromSeconds(5));
        var session = await SessionAsync(LoginAsync(user));

        var renewed = await SessionAsync(ChangeAsync(session, Password, NewPassword));

        await RefusedAsync(RefreshAsync(other.RefreshToken), 401, "SESSION_ENDED");
        await SessionAsync(RefreshAsync(renewed.RefreshToken));
        await RefusedAsync(LoginAsync(user), 401, "LOGIN_FAILED");
        await SessionAsync(LoginAsync(user, NewPassword));
        Assert.Contains("PASSWORD_CHANGED", await AuditAsync(user.UserId));
    }

    [Theory]
    [InlineData(WrongPassword, NewPassword, "currentPassword")]
    [InlineData(Password, "1234567", "newPassword")]
    [InlineData(Password, Password, "newPassword")]
    public async Task A_refused_change_names_the_field(string current, string next, string field)
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync()));

        var problem = await RefusedAsync(ChangeAsync(session, current, next), 400, "INVALID_REQUEST");

        Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateArray()).GetProperty("field").GetString());
    }

    [Fact]
    public async Task An_open_browser_cannot_be_used_to_guess_the_password()
    {
        var user = await StaffAsync();
        var session = await SessionAsync(LoginAsync(user));
        for (var i = 0; i < 5; i++)
        {
            await ChangeAsync(session, WrongPassword, NewPassword);
        }

        await RefusedAsync(ChangeAsync(session, Password, NewPassword), 400, "INVALID_REQUEST");
        Assert.Contains("ACCOUNT_LOCKED", await AuditAsync(user.UserId));
    }

    [Fact]
    public async Task A_student_cannot_change_the_code()
    {
        var student = await StudentAsync();
        var session = await SessionAsync(LoginAsync(student));

        await RefusedAsync(ChangeAsync(session, student.StudentNumber, NewPassword), 403, "FORBIDDEN");
    }
}

[Trait("Task", "T05.6")]
public sealed class StudentCodeTests(SqlServerFixture sql) : AuthTest(sql)
{
    private Task<HttpResponseMessage> AskAsync(string nationalId) => PostAsync("student/code", new { nationalId });

    [Fact]
    public async Task The_screen_shows_what_the_student_needs_to_sign_in()
    {
        var student = await StudentAsync();
        var division = await DbAsync(db => db.Divisions.SingleAsync(d => d.DivisionId == student.DivisionId, Token));

        var card = await (await AskAsync(student.NationalId)).Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal(new Dictionary<string, string?>
        {
            ["name"] = student.User.FullNameAr,
            ["nationalId"] = student.NationalId,
            ["studentCode"] = student.StudentNumber,
            ["faculty"] = "كلية العلوم",
            ["level"] = "1",
            ["department"] = division.NameAr,
            ["gender"] = "Female",
            ["nationality"] = "مصرية",
        }, card.EnumerateObject().ToDictionary(p => p.Name, p => (string?)p.Value.ToString()));
        Assert.Equal(["STUDENT_CODE_VIEWED"], await AuditAsync(student.UserId));
        await SessionAsync(LoginAsync(student, card.GetProperty("studentCode").GetString()));
    }

    [Fact]
    public async Task After_streaming_the_department_is_the_program()
    {
        var student = await StudentAsync();
        var program = await DbAsync(async db =>
        {
            var first = await db.Programs.FirstAsync(Token);
            (await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).AssignProgram(first.ProgramId);
            await db.SaveChangesAsync(Token);
            return first;
        });

        var card = await (await AskAsync(student.NationalId)).Content.ReadFromJsonAsync<JsonElement>(Token);

        Assert.Equal(program.NameAr, card.GetProperty("department").GetString());
    }

    [Fact]
    public async Task An_unknown_and_an_inactive_student_look_the_same()
    {
        var student = await StudentAsync();
        await ChangeUserAsync(student.UserId, u => u.Deactivate());

        await RefusedAsync(AskAsync(student.NationalId), 404, "NOT_FOUND");
        await RefusedAsync(AskAsync("12345678901234"), 404, "NOT_FOUND");
        await RefusedAsync(AskAsync("123"), 400, "INVALID_REQUEST");
    }
}
