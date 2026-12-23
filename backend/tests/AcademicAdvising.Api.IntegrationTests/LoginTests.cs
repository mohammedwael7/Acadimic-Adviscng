using Microsoft.EntityFrameworkCore;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T05.2")]
public sealed class StudentLoginTests(SqlServerFixture sql) : AuthTest(sql)
{
    [Fact]
    public async Task A_student_signs_in_with_the_national_id_and_the_code()
    {
        var student = await StudentAsync();

        var session = await SessionAsync(LoginAsync(student));

        Assert.Equal(new SessionUser(student.UserId, student.User.FullNameAr, "Student", false), session.User);
        Assert.Equal(900, session.ExpiresInSeconds);
        Assert.Equal(student.StudentId.ToString(), await (await SendAsync(
            HttpMethod.Get, "probe-students/me", session.AccessToken)).Content.ReadAsStringAsync(Token));
        Assert.Equal(["LOGIN"], await AuditAsync(student.UserId));
    }

    [Fact]
    public async Task Every_reason_to_refuse_looks_the_same()
    {
        var student = await StudentAsync();
        var inactive = await StudentAsync();
        await ChangeUserAsync(inactive.UserId, u => u.Deactivate());

        var wrongCode = await RefusedAsync(LoginAsync(student, "CODE-0"), 401, "LOGIN_FAILED");
        var unknown = await RefusedAsync(
            PostAsync("student/login", new { nationalId = "12345678901234", studentCode = "CODE-0" }), 401, "LOGIN_FAILED");
        var deactivated = await RefusedAsync(LoginAsync(inactive), 401, "LOGIN_FAILED");

        Assert.Single(new[] { wrongCode, unknown, deactivated }.Select(p => p.GetProperty("title").GetString()).Distinct());
    }

    [Theory]
    [InlineData("123", "x", "nationalId")]
    [InlineData("1234567890123a", "x", "nationalId")]
    [InlineData("١٢٣٤٥٦٧٨٩٠١٢٣٤", "x", "nationalId")]
    [InlineData("12345678901234", "", "studentCode")]
    public async Task A_malformed_request_names_the_field(string nationalId, string studentCode, string field)
    {
        var problem = await RefusedAsync(
            PostAsync("student/login", new { nationalId, studentCode }), 400, "INVALID_REQUEST");

        Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateArray()).GetProperty("field").GetString());
    }

    [Fact]
    public async Task No_secret_reaches_the_log_or_the_audit()
    {
        var student = await StudentAsync();
        await LoginAsync(student, "wrong-code-value");
        var session = await SessionAsync(LoginAsync(student));
        await RefreshAsync(session.RefreshToken);

        var written = string.Join('\n', Host.Logs.Select(e => e.RenderMessage() + string.Join(' ', e.Properties)))
            + string.Join('\n', await DbAsync(db => db.AuditLogs.Where(a => a.AffectedUserId == student.UserId)
                .Select(a => a.EntityId + a.OldValues + a.NewValues + a.Reason).ToListAsync(Token)));

        Assert.NotEmpty(Host.Logs);
        Assert.All(
            [student.NationalId, student.StudentNumber, "wrong-code-value", session.AccessToken, session.RefreshToken],
            secret => Assert.DoesNotContain(secret, written));
    }
}

[Trait("Task", "T05.3")]
public sealed class StaffLoginTests(SqlServerFixture sql) : AuthTest(sql)
{
    [Theory]
    [InlineData(RoleName.AcademicAdvisor)]
    [InlineData(RoleName.ProgramCoordinator)]
    [InlineData(RoleName.Admin)]
    public async Task Staff_sign_in_with_the_email_and_the_password(RoleName role)
    {
        var user = await StaffAsync(role);

        var session = await SessionAsync(PostAsync("staff/login",
            new { email = $" {user.Email.ToUpperInvariant()} ", password = Password }));

        Assert.Equal(new SessionUser(user.UserId, user.FullNameAr, role.ToString(), false), session.User);
    }

    [Fact]
    public async Task The_highest_role_is_the_one_shown()
    {
        var user = await StaffAsync();
        await ChangeUserAsync(user.UserId, u => u.AssignRole(RoleName.ProgramCoordinator, DateTime.UtcNow));

        Assert.Equal("ProgramCoordinator", (await SessionAsync(LoginAsync(user))).User.Role);
    }

    [Fact]
    public async Task A_student_cannot_use_the_staff_login()
    {
        var student = await StudentAsync();

        await RefusedAsync(LoginAsync(student.User, student.StudentNumber), 401, "LOGIN_FAILED");
    }

    [Fact]
    public async Task The_fifth_wrong_password_locks_the_account_for_fifteen_minutes()
    {
        var user = await StaffAsync();
        for (var i = 0; i < 5; i++)
        {
            await RefusedAsync(LoginAsync(user, WrongPassword), 401, "LOGIN_FAILED");
        }

        await RefusedAsync(LoginAsync(user), 401, "LOGIN_FAILED");
        Clock.Advance(TimeSpan.FromMinutes(14));
        await RefusedAsync(LoginAsync(user), 401, "LOGIN_FAILED");
        Clock.Advance(TimeSpan.FromMinutes(1));
        await SessionAsync(LoginAsync(user));

        Assert.Equal(
            [.. Enumerable.Repeat("LOGIN_FAILED", 5), "ACCOUNT_LOCKED", "LOGIN"], await AuditAsync(user.UserId));
    }

    [Fact]
    public async Task A_correct_password_starts_the_count_again()
    {
        var user = await StaffAsync();
        for (var round = 0; round < 2; round++)
        {
            for (var i = 0; i < 4; i++)
            {
                await LoginAsync(user, WrongPassword);
            }

            await SessionAsync(LoginAsync(user));
        }
    }

    [Fact]
    public async Task Guesses_at_the_same_moment_are_all_counted()
    {
        var user = await StaffAsync();

        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => LoginAsync(user, WrongPassword)));

        var audit = await AuditAsync(user.UserId);
        Assert.Equal(5, audit.Count(a => a == "LOGIN_FAILED"));
        Assert.Single(audit, "ACCOUNT_LOCKED");
    }

    [Fact]
    public async Task The_audit_entry_carries_the_id_of_the_request()
    {
        var user = await StaffAsync();

        var id = Assert.Single((await LoginAsync(user)).Headers.GetValues("X-Correlation-Id"));

        var entry = await DbAsync(db => db.AuditLogs.SingleAsync(a => a.AffectedUserId == user.UserId, Token));
        Assert.Equal((Guid.Parse(id), user.UserId, user.UserId.ToString()), (entry.CorrelationId, entry.UserId, entry.EntityId));
    }
}
