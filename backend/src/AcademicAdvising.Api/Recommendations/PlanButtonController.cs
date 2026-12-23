using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Recommendations;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Recommendations;

/// <param name="RecommendationSetId">The setId of the plan on the screen.</param>
/// <param name="RowVersion">From the last answer about the request.</param>
public sealed record AddSystemPlanBody(int RecommendationSetId, byte[]? RowVersion);

/// <summary>The button of the suggested plan on the registration screen.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/registration-requests/{requestId}/items/from-recommendation")]
public sealed class PlanButtonController : ApiControllerBase
{
    /// <summary>Adds the whole plan to the draft. 409 PLAN_CHANGED means that a newer plan replaced it.</summary>
    [HttpPost]
    public async Task<ActionResult<AddedPlanView>> Add(
        int requestId, AddSystemPlanBody body, [FromServices] ICommandHandler<AddSystemPlan, AddedPlanView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(
            new(requestId, body.RecommendationSetId, body.RowVersion!), cancellationToken));
}
