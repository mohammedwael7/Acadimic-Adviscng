using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(AppDbContext context) : INotificationRepository
{
    public void Add(Notification notification) => context.Notifications.Add(notification);

    public async Task<bool> ExistsAsync(
        int userId, string dedupKey, CancellationToken cancellationToken = default) =>
        context.Notifications.Local.Any(n => n.UserId == userId && n.DedupKey == dedupKey)
        || await context.Notifications.AnyAsync(n => n.UserId == userId && n.DedupKey == dedupKey, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetPageAsync(
        int userId, bool? isRead, int skip, int take, CancellationToken cancellationToken = default) =>
        await InApp(userId, isRead).AsNoTracking()
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.NotificationId)
            .Skip(skip).Take(take).ToListAsync(cancellationToken);

    public Task<int> CountAsync(int userId, bool? isRead, CancellationToken cancellationToken = default) =>
        InApp(userId, isRead).CountAsync(cancellationToken);

    public Task<Notification?> GetAsync(
        int userId, long notificationId, CancellationToken cancellationToken = default) =>
        InApp(userId, isRead: null).SingleOrDefaultAsync(n => n.NotificationId == notificationId, cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetUnreadAsync(
        int userId, CancellationToken cancellationToken = default) =>
        await InApp(userId, isRead: false).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Notification>> GetDueEmailsAsync(
        EmailPolicy policy, DateTime now, int take, CancellationToken cancellationToken = default)
    {
        var emails = context.Notifications.Where(n => n.Channel == NotificationChannel.Email);
        var due = emails.Where(n => n.DeliveryStatus == DeliveryStatus.Pending);
        for (var attempts = 1; attempts < policy.MaxAttempts; attempts++)
        {
            var (count, before) = (attempts, now - (policy.FirstRetryDelay * Math.Pow(2, attempts - 1)));
            due = due.Union(emails.Where(n => n.DeliveryStatus == DeliveryStatus.Failed
                && n.AttemptCount == count && n.LastAttemptAt <= before));
        }

        return await due.OrderBy(n => n.NotificationId).Take(take).ToListAsync(cancellationToken);
    }

    private IQueryable<Notification> InApp(int userId, bool? isRead) => context.Notifications.Where(
        n => n.UserId == userId && n.Channel == NotificationChannel.InApp && (isRead == null || n.IsRead == isRead));
}
