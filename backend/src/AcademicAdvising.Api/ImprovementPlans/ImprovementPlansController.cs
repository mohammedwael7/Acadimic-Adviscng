using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.ImprovementPlans;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Improvement;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.ImprovementPlans;

/// <param name="Items">All steps. A step that is missing is removed.</param>
public sealed record UpdatePlanBody(
    string? Goals, string? Rationale, DateOnly? StartDate, DateOnly? TargetDate, IReadOnlyList<PlanStep>? Items);

/// <param name="Status">Completed or Cancelled.</param>
/// <param name="OutcomeNote">Required.</param>
public sealed record PlanOutcomeBody(ImprovementPlanStatus? Status, string? OutcomeNote);

/// <summary>Plans that the advisor writes. The system never creates one, and a plan registers nothing.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/improvement-plans")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ImprovementPlansController : ApiControllerBase
{
    private const string Advisor = nameof(RoleName.AcademicAdvisor);

    /// <summary>A student's plans, for the student (studentId=me) and the current advisor. The active ones are first.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ImprovementPlanView>>> List(
        [FromQuery] ListImprovementPlans query,
        [FromServices] IQueryHandler<ListImprovementPlans, IReadOnlyList<ImprovementPlanView>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Advisor)]
    [ProducesResponseType<ImprovementPlanView>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ImprovementPlanView>> Create(
        CreateImprovementPlan command,
        [FromServices] ICommandHandler<CreateImprovementPlan, ImprovementPlanView> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    /// <summary>Replaces the text and the steps of an active plan, until the registration it is about is over.</summary>
    [HttpPut("{planId}")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<ImprovementPlanView>> Update(
        int planId, UpdatePlanBody body,
        [FromServices] ICommandHandler<UpdateImprovementPlan, ImprovementPlanView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(
            new(planId, body.Goals, body.Rationale, body.StartDate, body.TargetDate, body.Items), cancellationToken));

    [HttpPost("{planId}/close")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<ImprovementPlanView>> Close(
        int planId, PlanOutcomeBody body,
        [FromServices] ICommandHandler<CloseImprovementPlan, ImprovementPlanView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(planId, body.Status, body.OutcomeNote), cancellationToken));

    /// <summary>Corrects the result and the note of a closed plan.</summary>
    [HttpPut("{planId}/outcome")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<ImprovementPlanView>> CorrectOutcome(
        int planId, PlanOutcomeBody body,
        [FromServices] ICommandHandler<CorrectPlanOutcome, ImprovementPlanView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(planId, body.Status, body.OutcomeNote), cancellationToken));
}
