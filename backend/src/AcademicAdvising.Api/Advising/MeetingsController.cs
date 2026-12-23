using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Identity;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Advising;

public sealed record ScheduleMeetingBody(DateTime? ScheduledAt, string? Location, MeetingMode? MeetingMode);

public sealed record CancelMeetingBody(string? Reason);

/// <summary>Optional advising meetings (docs 5.8). Both sides use the same addresses.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/meetings")]
[Authorize(Roles = $"{nameof(RoleName.Student)},{Advisor}")]
public sealed class MeetingsController : ApiControllerBase
{
    private const string Advisor = nameof(RoleName.AcademicAdvisor);

    /// <summary>The meetings of the signed-in student, or of the advisor's current students.</summary>
    [HttpGet]
    public async Task<ActionResult<AdvisingPage<MeetingView>>> List(
        [FromQuery] ListMeetings query,
        [FromServices] IQueryHandler<ListMeetings, AdvisingPage<MeetingView>> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    [HttpGet("{meetingId}")]
    public async Task<ActionResult<MeetingView>> Get(
        int meetingId, [FromServices] IQueryHandler<GetMeeting, MeetingView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(meetingId), cancellationToken));

    /// <summary>
    /// A student sends the topic only. An advisor also sends studentId, and may send scheduledAt and location.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<MeetingView>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MeetingView>> Create(
        CreateMeeting command, [FromServices] ICommandHandler<CreateMeeting, MeetingView> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { meetingId = result.Value.MeetingId }, result.Value)
            : Problem(result.Error!);
    }

    /// <summary>Sets the time and place, or changes them.</summary>
    [HttpPut("{meetingId}/schedule")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<MeetingView>> Schedule(
        int meetingId, ScheduleMeetingBody body,
        [FromServices] ICommandHandler<ScheduleMeeting, MeetingView> handler, CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(
            new(meetingId, body.ScheduledAt, body.Location, body.MeetingMode), cancellationToken));

    /// <summary>The student calls the meeting off, or the advisor refuses it. The reason is mandatory.</summary>
    [HttpPost("{meetingId}/cancel")]
    public async Task<ActionResult<MeetingView>> Cancel(
        int meetingId, CancelMeetingBody body, [FromServices] ICommandHandler<CancelMeeting, MeetingView> handler,
        CancellationToken cancellationToken) =>
        Respond(await handler.HandleAsync(new(meetingId, body.Reason), cancellationToken));

    [HttpPut("{meetingId}/complete")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<MeetingView>> Complete(
        int meetingId, [FromServices] ICommandHandler<CompleteMeeting, MeetingView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(meetingId), cancellationToken));

    /// <summary>The student did not come.</summary>
    [HttpPut("{meetingId}/no-show")]
    [Authorize(Roles = Advisor)]
    public async Task<ActionResult<MeetingView>> NoShow(
        int meetingId, [FromServices] ICommandHandler<RecordNoShow, MeetingView> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(meetingId), cancellationToken));
}
