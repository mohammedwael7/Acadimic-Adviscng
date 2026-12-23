using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Registration;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Registration;

/// <param name="CourseIds">The whole list. A course that is missing is removed.</param>
/// <param name="RowVersion">From the last answer.</param>
public sealed record SetCoursesBody(IReadOnlyList<int>? CourseIds, byte[]? RowVersion);

/// <param name="RowVersion">From the last answer.</param>
public sealed record ConfirmBody(byte[]? RowVersion);

/// <summary>A registration from the draft to the confirmation, by the student or by the current advisor.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/registration-requests")]
public sealed class RegistrationRequestsController : ApiControllerBase
{
    /// <summary>Opens the draft of the open period, or starts one. An advisor gives the student and a reason.</summary>
    [HttpPost]
    public async Task<ActionResult<RequestView>> Start(
        StartRegistration command, [FromServices] ICommandHandler<StartRegistration, RequestView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));

    [HttpGet("{requestId}")]
    public async Task<ActionResult<RequestView>> Get(
        int requestId, [FromServices] IQueryHandler<GetRegistrationRequest, RequestView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(requestId), cancellationToken));

    /// <summary>Saves the chosen courses. In the add/drop week the list is the whole semester.</summary>
    [HttpPut("{requestId}/items")]
    public async Task<ActionResult<RequestView>> SetCourses(
        int requestId, SetCoursesBody body, [FromServices] ICommandHandler<SetRequestCourses, RequestView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(requestId, body.CourseIds!, body.RowVersion!), cancellationToken));

    /// <summary>Checks every rule. Broken rules come back in the answer, with status 200.</summary>
    [HttpPost("{requestId}/validate")]
    public async Task<ActionResult<RequestView>> Validate(
        int requestId, [FromServices] ICommandHandler<ValidateRegistration, RequestView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(requestId), cancellationToken));

    /// <summary>Registers the courses. 409 CAPACITY means that a course filled up meanwhile.</summary>
    [HttpPost("{requestId}/confirm")]
    public async Task<ActionResult<RequestView>> Confirm(
        int requestId, ConfirmBody body, [FromServices] ICommandHandler<ConfirmRegistration, RequestView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(requestId, body.RowVersion!), cancellationToken));

    [HttpPost("{requestId}/cancel")]
    public async Task<ActionResult<RequestView>> Cancel(
        int requestId, [FromServices] ICommandHandler<CancelRegistration, RequestView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(requestId), cancellationToken));
}
