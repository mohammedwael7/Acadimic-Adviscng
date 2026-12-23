using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Notifications;
using FluentValidation;

namespace AcademicAdvising.Application.Notifications;

/// <summary>The signed-in user's own notifications, newest first.</summary>
/// <param name="IsRead">Null lists both.</param>
/// <param name="Page">Starts at 1.</param>
/// <param name="PageSize">At most 100.</param>
public sealed record GetNotifications(bool? IsRead = null, int Page = 1, int PageSize = 20);

/// <param name="UnreadCount">All unread ones, whatever the filter is.</param>
/// <param name="TotalCount">How many match the filter, on all pages.</param>
/// <param name="Items">The page.</param>
public sealed record NotificationPage(int UnreadCount, int TotalCount, IReadOnlyList<NotificationItem> Items);

public sealed record NotificationItem(
    long NotificationId, string Type, NotificationCategory Category, string Title, string Body, bool IsRead,
    DateTime CreatedAt, long? RiskId, string? RelatedEntity, int? RelatedEntityId);

internal sealed class GetNotificationsValidator : AbstractValidator<GetNotifications>
{
    public GetNotificationsValidator()
    {
        RuleFor(q => q.Page).InclusiveBetween(1, 100_000).WithName("رقم الصفحة");
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100).WithName("حجم الصفحة");
    }
}

internal sealed class GetNotificationsHandler(IRequestContext context, INotificationRepository notifications)
    : IQueryHandler<GetNotifications, NotificationPage>
{
    public async Task<Result<NotificationPage>> HandleAsync(
        GetNotifications request, CancellationToken cancellationToken)
    {
        var userId = context.RequiredUserId();
        var page = await notifications.GetPageAsync(
            userId, request.IsRead, (request.Page - 1) * request.PageSize, request.PageSize, cancellationToken);
        return new NotificationPage(
            await notifications.CountAsync(userId, isRead: false, cancellationToken),
            await notifications.CountAsync(userId, request.IsRead, cancellationToken),
            [.. page.Select(n => new NotificationItem(
                n.NotificationId, n.Type, n.Category, n.Title, n.Body, n.IsRead, n.CreatedAt, n.RiskId,
                n.RelatedEntity, n.RelatedEntityId))]);
    }
}

public sealed record MarkNotificationRead(long NotificationId);

internal sealed class MarkNotificationReadHandler(
    IRequestContext context, INotificationRepository notifications, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<MarkNotificationRead, Done>
{
    public async Task<Result<Done>> HandleAsync(MarkNotificationRead request, CancellationToken cancellationToken)
    {
        // Somebody else's notification looks the same as one that does not exist.
        if (await notifications.GetAsync(context.RequiredUserId(), request.NotificationId, cancellationToken)
            is not { } notification)
        {
            return Error.NotFound();
        }

        notification.MarkRead(clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}

public sealed record MarkAllNotificationsRead;

internal sealed class MarkAllNotificationsReadHandler(
    IRequestContext context, INotificationRepository notifications, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICommandHandler<MarkAllNotificationsRead, Done>
{
    public async Task<Result<Done>> HandleAsync(
        MarkAllNotificationsRead request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var notification in await notifications.GetUnreadAsync(context.RequiredUserId(), cancellationToken))
        {
            notification.MarkRead(now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}
