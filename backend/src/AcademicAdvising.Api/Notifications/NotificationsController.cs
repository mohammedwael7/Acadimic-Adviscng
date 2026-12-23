using AcademicAdvising.Api.Common;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Notifications;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace AcademicAdvising.Api.Notifications;

/// <summary>The signed-in user's own notifications, for every role.</summary>
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController : ApiControllerBase
{
    /// <summary>One page, newest first, with the number of unread ones.</summary>
    [HttpGet]
    public async Task<ActionResult<NotificationPage>> List(
        [FromQuery] GetNotifications query, [FromServices] IQueryHandler<GetNotifications, NotificationPage> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(query, cancellationToken));

    [HttpPost("{id}/mark-read")]
    public async Task<ActionResult> MarkRead(
        long id, [FromServices] ICommandHandler<MarkNotificationRead, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(id), cancellationToken));

    [HttpPost("mark-all-read")]
    public async Task<ActionResult> MarkAllRead(
        [FromServices] ICommandHandler<MarkAllNotificationsRead, Done> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    /// <summary>Whether the user gets emails. In-app notifications cannot be turned off.</summary>
    [HttpGet("preferences")]
    public async Task<ActionResult<NotificationPreferences>> GetPreferences(
        [FromServices] IQueryHandler<GetNotificationPreferences, NotificationPreferences> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(new(), cancellationToken));

    [HttpPut("preferences")]
    public async Task<ActionResult<NotificationPreferences>> SetPreferences(
        SetNotificationPreferences command,
        [FromServices] ICommandHandler<SetNotificationPreferences, NotificationPreferences> handler,
        CancellationToken cancellationToken) => Respond(await handler.HandleAsync(command, cancellationToken));
}
