using AcademicAdvising.Api.Common;
using AcademicAdvising.Api.Configuration;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Registration;
using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace AcademicAdvising.Api.IntegrationTests.Support;

public sealed record ProbeCommand(string Name, int Credits);

public sealed record ProbeResponse(string Name, ValidationSeverity Severity);

public sealed class ProbeValidator : AbstractValidator<ProbeCommand>
{
    public ProbeValidator() => RuleFor(c => c.Name).NotEmpty();
}

public sealed class ProbeHandler : ICommandHandler<ProbeCommand, ProbeResponse>
{
    public Task<Result<ProbeResponse>> HandleAsync(ProbeCommand request, CancellationToken cancellationToken) =>
        Task.FromResult<Result<ProbeResponse>>(request.Credits > 19
            ? Error.RuleViolation("لا يمكن تأكيد التسجيل",
                [new RuleViolation("CREDIT_MAX", ValidationSeverity.Fail, "العبء 20 ساعة، والحد الأقصى 19 ساعة")])
            : new ProbeResponse(request.Name, ValidationSeverity.Pass));
}

/// <summary>Endpoints that exist only in the tests. They go through the same pipeline as the real ones will.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/probe")]
[AllowAnonymous]
public sealed class ProbeController(ILogger<ProbeController> logger) : ApiControllerBase
{
    public const string Secret = "secret-from-the-exception";

    [HttpPost]
    public async Task<ActionResult<ProbeResponse>> Send(
        ProbeCommand command, [FromServices] ICommandHandler<ProbeCommand, ProbeResponse> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    [HttpGet("error/{type}")]
    public ActionResult<int> Fail(ErrorType type) => Respond<int>(type switch
    {
        ErrorType.Unauthorized => Error.Unauthorized(),
        ErrorType.Forbidden => Error.Forbidden(),
        ErrorType.NotFound => Error.NotFound(),
        ErrorType.Conflict => Error.Conflict(),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    });

    [HttpGet("throw/{kind}")]
    public IActionResult Throw(string kind) => throw (kind switch
    {
        "concurrency" => new ConcurrencyConflictException(new InvalidOperationException(Secret)),
        "domain" => new DomainException("ALREADY_STREAMED", Secret),
        _ => new InvalidOperationException(Secret),
    });

    [HttpGet("not-found")]
    public IActionResult Missing() => NotFound();

    [HttpGet("log")]
    public IActionResult Log()
    {
        logger.LogInformation("Login {NationalId} {@Body}", "29901011234567",
            new { StudentCode = "ZAG-1", Nested = new { Password = "p@ss" }, Page = "login" });
        return Ok();
    }

    [HttpGet("limited")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public IActionResult Limited() => Ok();
}

/// <summary>Stands for every endpoint about one student, until the real ones exist.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/probe-students")]
public sealed class StudentProbeController(IStudentScope scope) : ApiControllerBase
{
    [HttpGet("{student}")]
    public async Task<ActionResult<int>> Get(string student, CancellationToken cancellationToken) =>
        Respond(await scope.ResolveAsync(student, cancellationToken));
}
