using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.FollowUp;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.FollowUp;

/// <summary>There is no way to create a risk here, because only the automatic check does.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/risks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RisksController : ApiControllerBase
{
    /// <summary>A student's risks and their reasons, for the student (studentId=me) and the current advisor.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RiskItem>>> List(
        [FromQuery] GetRisks query, [FromServices] IQueryHandler<GetRisks, IReadOnlyList<RiskItem>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));
}
