using AcademicAdvising.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>Who may see which student (BR-SEC-01).</summary>
[Trait("Task", "T05.5")]
[Trait("Gate", "T05")]
public sealed class StudentScopeTests(SqlServerFixture sql) : AuthTest(sql)
{
    private async Task<int> StatusAsync(Session session, object student) =>
        (int)(await SendAsync(HttpMethod.Get, $"probe-students/{student}", session.AccessToken)).StatusCode;

    [Fact]
    public async Task A_student_sees_only_their_own_file()
    {
        var (own, other) = (await StudentAsync(), await StudentAsync());
        var session = await SessionAsync(LoginAsync(own));

        Assert.Equal(200, await StatusAsync(session, "me"));
        Assert.Equal(200, await StatusAsync(session, own.StudentId));
        Assert.Equal(404, await StatusAsync(session, other.StudentId));
        Assert.Equal(404, await StatusAsync(session, "abc"));
    }

    [Fact]
    public async Task An_advisor_sees_current_students_only()
    {
        var (current, former, stranger) = (await StudentAsync(), await StudentAsync(), await StudentAsync());
        var (advisor, colleague) = (await AdvisorAsync(), await AdvisorAsync());
        await AssignAsync(current, advisor);
        await AssignAsync(stranger, colleague);
        var ended = await AssignAsync(former, advisor);
        await DbAsync(async db =>
        {
            (await db.AdvisorAssignments.SingleAsync(a => a.AssignmentId == ended.AssignmentId, Token))
                .End(new DateOnly(2026, 10, 1));
            return await db.SaveChangesAsync(Token);
        });
        var session = await SessionAsync(LoginAsync(advisor.User));

        Assert.Equal(200, await StatusAsync(session, current.StudentId));
        Assert.Equal(404, await StatusAsync(session, former.StudentId));
        Assert.Equal(404, await StatusAsync(session, stranger.StudentId));
        Assert.Equal(404, await StatusAsync(session, "me"));
        Assert.Equal(404, await StatusAsync(session, 0));
    }

    [Theory]
    [InlineData(RoleName.ProgramCoordinator)]
    [InlineData(RoleName.Admin)]
    public async Task The_roles_of_phase_2_see_no_student_yet(RoleName role)
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync(role)));

        Assert.Equal(404, await StatusAsync(session, (await StudentAsync()).StudentId));
    }
}

/// <summary>The gate of phase T05: every endpoint that exists, now or later, is closed unless it is listed here.</summary>
[Trait("Gate", "T05")]
public sealed class AuthGateTests(SqlServerFixture sql) : AuthTest(sql)
{
    private static readonly string[] Public =
    [
        "auth/password-reset/request-code", "auth/password-reset/reset", "auth/password-reset/verify-code",
        "auth/refresh", "auth/staff/login", "auth/student/code", "auth/student/login",
    ];

    private List<(RouteEndpoint Endpoint, string Path, HttpMethod Method)> Endpoints() =>
    [
        .. from endpoint in Host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
           where endpoint.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo.Assembly
               == typeof(Program).Assembly
           let path = endpoint.RoutePattern.RawText!.Replace("api/v{version:apiVersion}/", "")
           from method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
           select (endpoint, path, new HttpMethod(method)),
    ];

    [Fact]
    public void Only_the_listed_endpoints_are_public() => Assert.Equal(Public,
        Endpoints().Where(e => e.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.Path).Order());

    [Fact]
    public async Task Every_other_endpoint_refuses_a_caller_without_a_token()
    {
        var closed = Endpoints().Where(e => !Public.Contains(e.Path)).ToList();

        Assert.NotEmpty(closed);
        foreach (var (_, path, method) in closed)
        {
            await RefusedAsync(SendAsync(method, path, body: new { }), 401, "UNAUTHENTICATED");
        }
    }

    [Fact]
    public void Whatever_takes_a_national_id_or_a_password_from_a_stranger_is_rate_limited() => Assert.All(
        Endpoints().Where(e => Public.Contains(e.Path) && e.Path != "auth/refresh"),
        e => Assert.NotNull(e.Endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()));

    [Fact]
    public async Task An_advisor_signs_in_changes_the_password_opens_a_student_and_leaves()
    {
        var advisor = await AdvisorAsync();
        var student = await StudentAsync();
        await AssignAsync(student, advisor);
        var session = await SessionAsync(LoginAsync(advisor.User));
        session = await SessionAsync(PostAsync("change-password",
            new { currentPassword = Password, newPassword = "my own passphrase" }, session.AccessToken));
        session = await SessionAsync(RefreshAsync(session.RefreshToken));

        Assert.True((await SendAsync(
            HttpMethod.Get, $"probe-students/{student.StudentId}", session.AccessToken)).IsSuccessStatusCode);
        await PostAsync("logout", new { refreshToken = session.RefreshToken }, session.AccessToken);

        await RefusedAsync(RefreshAsync(session.RefreshToken), 401, "SESSION_ENDED");
        Assert.Equal(["LOGIN", "PASSWORD_CHANGED"], await AuditAsync(advisor.UserId));
    }
}
