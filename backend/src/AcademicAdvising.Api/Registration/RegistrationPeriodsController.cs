using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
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
}
