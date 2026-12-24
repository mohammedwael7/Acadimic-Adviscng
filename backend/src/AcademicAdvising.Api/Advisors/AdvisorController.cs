using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Advisors;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Domain.Identity;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Advisors;

/// <summary>The signed-in advisor's portal. The file of one student is under students/{student}.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/advisor")]
[Authorize(Roles = nameof(RoleName.AcademicAdvisor))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdvisorController : ApiControllerBase
{
    /// <summary>Numbers, alerts and short lists for the first page.</summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<AdvisorDashboard>> Dashboard(
        [FromServices] IQueryHandler<GetAdvisorDashboard, AdvisorDashboard> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>The advisor's current students, page by page.</summary>
    [HttpGet("students")]
    public async Task<ActionResult<AdvisorStudentPage>> Students(
        [FromQuery] GetMyStudents query,
        [FromServices] IQueryHandler<GetMyStudents, AdvisorStudentPage> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    /// <summary>The advisor's own data, for the settings page.</summary>
    [HttpGet("profile")]
    public async Task<ActionResult<AdvisorProfile>> Profile(
        [FromServices] IQueryHandler<GetAdvisorProfile, AdvisorProfile> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>Replaces the phone number and the alternate email. Everything else belongs to the Admin.</summary>
    [HttpPut("profile")]
    public async Task<ActionResult<AdvisorProfile>> SaveContact(
        SaveAdvisorContact command,
        [FromServices] ICommandHandler<SaveAdvisorContact, AdvisorProfile> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));
}
