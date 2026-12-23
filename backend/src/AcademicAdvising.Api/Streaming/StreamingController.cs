using AcademicAdvising.Api.Auth;
using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Streaming;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Streaming;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/streaming")]
public sealed class StreamingController : ApiControllerBase
{
    /// <summary>The signed-in student's eligibility, programs, choices and result.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<MyStreaming>> GetMine(
        [FromServices] IQueryHandler<GetMyStreaming, MyStreaming> handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>Saves the choices in the order of the list, instead of the saved ones.</summary>
    [HttpPut("me/choices")]
    public async Task<ActionResult> SaveMine(
        SaveMyChoices command, [FromServices] ICommandHandler<SaveMyChoices, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));
}

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/advisor/streaming-cases")]
[Authorize(AuthPolicies.Staff)]
public sealed class StreamingCasesController : ApiControllerBase
{
    /// <summary>The advisor's students with a tie or with used-up choices.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StreamingCase>>> Get(
        [FromServices] IQueryHandler<GetStreamingCases, IReadOnlyList<StreamingCase>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>Tells the student to see the faculty council or student affairs. Sending it again adds nothing.</summary>
    [HttpPost("{studentId}/notify")]
    public async Task<ActionResult> Notify(
        int studentId, [FromServices] ICommandHandler<NotifyStreamingCase, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(studentId), cancellationToken));
}
