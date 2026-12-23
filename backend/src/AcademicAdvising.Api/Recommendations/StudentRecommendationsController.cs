using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Recommendations;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Recommendations;

/// <summary>The suggestions for one student: "me" for the student, or an id for the current advisor.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/students/{student}/recommendations")]
public sealed class StudentRecommendationsController : ApiControllerBase
{
    /// <summary>The system's plan for the semester, with a reason for every course.</summary>
    [HttpGet("system")]
    public async Task<ActionResult<SystemPlanView>> System(
        string student, int? semesterId, [FromServices] IQueryHandler<GetSystemPlan, SystemPlanView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(student, semesterId), cancellationToken));
}
