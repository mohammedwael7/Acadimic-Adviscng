using System.Text.RegularExpressions;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>A staff member who forgot the password sets a new one with a code from the university email.</summary>
[Trait("Task", "T05.6")]
[Trait("Gate", "T05")]
public sealed partial class PasswordResetTests : AuthTest
{
    private const string NewPassword = "another horse";

    private readonly FakeMailServer _mail;

    public PasswordResetTests(SqlServerFixture sql) : this(sql, new FakeMailServer())
    {
    }

    private PasswordResetTests(SqlServerFixture sql, FakeMailServer mail) : base(sql, mail) => _mail = mail;

    [Fact]
    public async Task The_code_from_the_email_sets_a_new_password()
    {
        var user = await VerifiedStaffAsync();
        var session = await SessionAsync(LoginAsync(user));

        await DoneAsync(RequestAsync($" {user.Email.ToUpperInvariant()} "));
        var code = await CodeAsync();
        await DoneAsync(VerifyAsync(user, code));
        await DoneAsync(ResetAsync(user, code));

        Assert.Equal(user.Email, Assert.Single(_mail.Sent).To);
        await RefusedAsync(LoginAsync(user), 401, "LOGIN_FAILED");
        await RefusedAsync(RefreshAsync(session.RefreshToken), 401, "SESSION_ENDED");
        await SessionAsync(LoginAsync(user, NewPassword));
        Assert.Equal(["LOGIN", "PASSWORD_RESET_REQUESTED", "PASSWORD_RESET", "LOGIN_FAILED", "LOGIN"],
            await AuditAsync(user.UserId));
    }

    [Fact]
    public async Task A_code_works_once()
    {
        var user = await VerifiedStaffAsync();
        await RequestAsync(user.Email);
        var code = await CodeAsync();
        await DoneAsync(ResetAsync(user, code));

        await WrongCodeAsync(ResetAsync(user, code, "a third horse"));
    }

    [Fact]
    public async Task A_code_expires()
    {
        var user = await VerifiedStaffAsync();
        await RequestAsync(user.Email);
        var code = await CodeAsync();
        Clock.Advance(TimeSpan.FromMinutes(15));

        await WrongCodeAsync(VerifyAsync(user, code));
        await WrongCodeAsync(ResetAsync(user, code));
    }

    [Fact]
    public async Task A_code_opens_only_its_own_account()
    {
        var (user, other) = (await VerifiedStaffAsync(), await VerifiedStaffAsync());
        await RequestAsync(user.Email);
        var code = await CodeAsync();

        await WrongCodeAsync(ResetAsync(other, code));

        await SessionAsync(LoginAsync(other));
    }

    [Fact]
    public async Task Both_steps_count_wrong_codes_and_after_the_limit_the_right_one_is_refused_too()
    {
        var user = await VerifiedStaffAsync();
        await RequestAsync(user.Email);
        var code = await CodeAsync();
        var wrong = code == "00000" ? "00001" : "00000";
        for (var i = 0; i < 4; i++)
        {
            await WrongCodeAsync(VerifyAsync(user, wrong));
        }

        await DoneAsync(VerifyAsync(user, code));
        await WrongCodeAsync(ResetAsync(user, wrong));

        await WrongCodeAsync(ResetAsync(user, code));
        Clock.Advance(TimeSpan.FromMinutes(2));
        await DoneAsync(RequestAsync(user.Email));
        Clock.Advance(TimeSpan.FromMinutes(13));
        await DoneAsync(RequestAsync(user.Email));
        await DoneAsync(ResetAsync(user, await CodeAsync(count: 2)));
    }

    [Fact]
    public async Task Simultaneous_guesses_are_all_counted()
    {
        var user = await VerifiedStaffAsync();
        await RequestAsync(user.Email);
        var code = await CodeAsync();
        var wrong = code == "00000" ? "00001" : "00000";

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => WrongCodeAsync(VerifyAsync(user, wrong))));

        await WrongCodeAsync(VerifyAsync(user, code));
    }

    [Fact]
    public async Task The_resend_button_sends_a_new_code_after_a_minute_and_the_old_one_stops()
    {
        var user = await VerifiedStaffAsync();
        await RequestAsync(user.Email);
        var first = await CodeAsync();
        await DoneAsync(RequestAsync(user.Email));
        await DoneAsync(VerifyAsync(user, first));

        Clock.Advance(TimeSpan.FromSeconds(60));
        await DoneAsync(RequestAsync(user.Email));
        var second = await CodeAsync(count: 2);

        Assert.Equal(2, _mail.Sent.Count);
        if (first != second)
        {
            await WrongCodeAsync(VerifyAsync(user, first));
        }

        await DoneAsync(ResetAsync(user, second));
    }

    [Fact]
    public async Task A_locked_account_opens_with_the_new_password()
    {
        var user = await VerifiedStaffAsync();
        for (var i = 0; i < 5; i++)
        {
            await LoginAsync(user, WrongPassword);
        }

        await RefusedAsync(LoginAsync(user), 401, "LOGIN_FAILED");
        await RequestAsync(user.Email);
        await DoneAsync(ResetAsync(user, await CodeAsync()));

        await SessionAsync(LoginAsync(user, NewPassword));
    }

    [Fact]
    public async Task An_account_that_may_not_reset_gets_the_same_answer_and_no_email()
    {
        var inactive = await VerifiedStaffAsync();
        await ChangeUserAsync(inactive.UserId, u => u.Deactivate());
        var unverified = await StaffAsync();
        var student = await StudentAsync();
        await ChangeUserAsync(student.UserId, u => u.VerifyEmail(UtcNow));

        foreach (var email in new[] { "nobody@test.edu", inactive.Email, unverified.Email, student.User.Email })
        {
            await DoneAsync(RequestAsync(email));
            await WrongCodeAsync(PostAsync("password-reset/verify-code", new { email, code = "12345" }));
        }

        // The queue keeps the order, so anything sent to the others would have come before this one.
        var last = await VerifiedStaffAsync();
        await RequestAsync(last.Email);
        await CodeAsync();
        Assert.Equal(last.Email, Assert.Single(_mail.Sent).To);
    }

    [Theory]
    [InlineData("1234", NewPassword, "code")]
    [InlineData("1234a", NewPassword, "code")]
    [InlineData("١٢٣٤٥", NewPassword, "code")]
    [InlineData("12345", "short", "newPassword")]
    public async Task A_malformed_request_names_the_field(string code, string newPassword, string field)
    {
        var problem = await RefusedAsync(PostAsync("password-reset/reset",
            new { email = "a@test.edu", code, newPassword }), 400, "INVALID_REQUEST");

        Assert.Equal(field, Assert.Single(problem.List("errors")).Text("field"));
    }

    [Fact]
    public async Task The_code_is_neither_stored_nor_logged_even_when_the_mail_server_fails()
    {
        var user = await VerifiedStaffAsync();
        string? refused = null;
        _mail.Refuses = message =>
        {
            refused = message.Body;
            return true;
        };
        await DoneAsync(RequestAsync(user.Email));
        await UntilAsync(() => Host.Logs.Any(e => e.RenderMessage().Contains("could not be sent")));
        var code = CodeIn(refused!);

        // The worker survives the failure.
        _mail.Refuses = _ => false;
        Clock.Advance(TimeSpan.FromMinutes(1));
        await RequestAsync(user.Email);
        await DoneAsync(ResetAsync(user, await CodeAsync()));

        Assert.DoesNotContain(Host.Logs, e => Regex.IsMatch(
            e.RenderMessage() + e.Exception, $@"(?<![0-9a-f.]){code}(?![0-9a-f])|{NewPassword}"));
        var other = await VerifiedStaffAsync();
        await RequestAsync(other.Email);
        Assert.DoesNotContain(await CodeAsync(count: 2), await DbAsync(db => db.PasswordResetCodes
            .Where(c => c.UserId == other.UserId).Select(c => c.CodeHash).SingleAsync(Token)));
        Assert.Empty(await DbAsync(db => db.Notifications.Where(n => n.UserId == user.UserId).ToListAsync(Token)));
    }

    private DateTime UtcNow => Clock.GetUtcNow().UtcDateTime;

    private async Task<User> VerifiedStaffAsync()
    {
        var user = await StaffAsync();
        await ChangeUserAsync(user.UserId, u => u.VerifyEmail(UtcNow));
        return user;
    }

    private Task<HttpResponseMessage> RequestAsync(string email) =>
        PostAsync("password-reset/request-code", new { email });

    private Task<HttpResponseMessage> VerifyAsync(User user, string code) =>
        PostAsync("password-reset/verify-code", new { email = user.Email, code });

    private Task<HttpResponseMessage> ResetAsync(User user, string code, string newPassword = NewPassword) =>
        PostAsync("password-reset/reset", new { email = user.Email, code, newPassword });

    private static async Task DoneAsync(Task<HttpResponseMessage> sending) =>
        Assert.Equal(204, (int)(await sending).StatusCode);

    private static async Task WrongCodeAsync(Task<HttpResponseMessage> sending)
    {
        var problem = await RefusedAsync(sending, 400, "INVALID_REQUEST");
        Assert.Equal(("code", "الكود غير صحيح أو انتهت صلاحيته"),
            (Assert.Single(problem.List("errors")).Text("field"), problem.List("errors")[0].Text("message")));
    }

    /// <summary>The email leaves after the answer, so the test waits for it.</summary>
    private async Task<string> CodeAsync(int count = 1)
    {
        await UntilAsync(() => _mail.Sent.Count >= count);
        return CodeIn(_mail.Sent.ElementAt(count - 1).Body);
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Token);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(20, limit.Token);
        }
    }

    private static string CodeIn(string body) => FiveDigits().Match(body).Value;

    [GeneratedRegex(@"\b[0-9]{5}\b")]
    private static partial Regex FiveDigits();
}

[Trait("Task", "T05.6")]
public sealed class PasswordResetWithoutMailServerTests(SqlServerFixture sql) : AuthTest(sql)
{
    [Fact]
    public async Task Without_a_mail_server_everybody_is_told_that_no_code_will_come()
    {
        var user = await StaffAsync();

        foreach (var email in new[] { user.Email, "nobody@test.edu" })
        {
            await RefusedAsync(
                PostAsync("password-reset/request-code", new { email }), 503, "EMAIL_UNAVAILABLE");
        }
    }
}
