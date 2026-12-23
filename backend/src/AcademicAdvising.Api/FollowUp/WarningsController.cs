using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.FollowUp;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.FollowUp;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/warnings")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WarningsController : ApiControllerBase
{
    /// <summary>A student's warnings (Art. 22), for the student (studentId=me) and the current advisor.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WarningItem>>> List(
        [FromQuery] GetWarnings query, [FromServices] IQueryHandler<GetWarnings, IReadOnlyList<WarningItem>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));
}
