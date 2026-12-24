using AcademicAdvising.Api.Common;
using AcademicAdvising.Api.Configuration;
using AcademicAdvising.Application.Auth;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AcademicAdvising.Api.Auth;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController : ApiControllerBase
{
    /// <summary>Signs a student in with the national id and the student code.</summary>
    [HttpPost("student/login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthSession>> LoginStudent(
        StudentLogin command, [FromServices] ICommandHandler<StudentLogin, AuthSession> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Shows a student code to whoever knows the national id (DEC-09).</summary>
    [HttpPost("student/code")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<StudentCodeCard>> GetStudentCode(
        GetStudentCode command, [FromServices] ICommandHandler<GetStudentCode, StudentCodeCard> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Signs an advisor, a coordinator or an admin in.</summary>
    [HttpPost("staff/login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult<AuthSession>> LoginStaff(
        StaffLogin command, [FromServices] ICommandHandler<StaffLogin, AuthSession> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Exchanges a refresh token for a new pair. Send each refresh token once.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthSession>> Refresh(
        RefreshSession command, [FromServices] ICommandHandler<RefreshSession, AuthSession> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Ends the session of the refresh token.</summary>
    [HttpPost("logout")]
    [AllowBeforePasswordChange]
    public async Task<ActionResult> Logout(
        Logout command, [FromServices] ICommandHandler<Logout, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Changes a staff password and signs out every other device.</summary>
    [HttpPost("change-password")]
    [AllowBeforePasswordChange]
    [Authorize(AuthPolicies.Staff)]
    public async Task<ActionResult<AuthSession>> ChangePassword(
        ChangePassword command, [FromServices] ICommandHandler<ChangePassword, AuthSession> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Emails a reset code to a staff member. The answer never tells whether the account exists.</summary>
    [HttpPost("password-reset/request-code")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult> RequestResetCode(
        RequestPasswordResetCode command, [FromServices] ICommandHandler<RequestPasswordResetCode, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Checks a reset code without using it up.</summary>
    [HttpPost("password-reset/verify-code")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult> VerifyResetCode(
        VerifyPasswordResetCode command, [FromServices] ICommandHandler<VerifyPasswordResetCode, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Sets a new password with the reset code and signs out every device.</summary>
    [HttpPost("password-reset/reset")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<ActionResult> ResetPassword(
        ResetPassword command, [FromServices] ICommandHandler<ResetPassword, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>The signed-in user.</summary>
    [HttpGet("me")]
    [AllowBeforePasswordChange]
    public async Task<ActionResult<SignedInUser>> Me(
        [FromServices] IQueryHandler<GetCurrentUser, SignedInUser> handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(), cancellationToken));
}
