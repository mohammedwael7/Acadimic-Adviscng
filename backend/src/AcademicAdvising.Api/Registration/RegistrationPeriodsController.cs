using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.Identity;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Registration;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/registration-periods")]
public sealed class RegistrationPeriodsController : ApiControllerBase
{
    /// <summary>The open period with its general limits.</summary>
    [HttpGet("current")]
    [Authorize(Roles = $"{nameof(RoleName.Student)},{nameof(RoleName.AcademicAdvisor)}")]
    public async Task<ActionResult<PeriodView>> Current(
        [FromServices] IQueryHandler<GetCurrentRegistrationPeriod, PeriodView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>Opens the registration again until a time, for the students who came late.</summary>
    [HttpPost("reopen")]
    [Authorize(Roles = nameof(RoleName.Admin))]
    public async Task<ActionResult<PeriodView>> Reopen(
        ReopenRegistration command, [FromServices] ICommandHandler<ReopenRegistration, PeriodView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    /// <summary>Ends an open period before its time.</summary>
    [HttpPost("{periodId}/close")]
    [Authorize(Roles = nameof(RoleName.Admin))]
    public async Task<ActionResult> Close(
        int periodId, [FromServices] ICommandHandler<CloseRegistration, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(periodId), cancellationToken));
}
