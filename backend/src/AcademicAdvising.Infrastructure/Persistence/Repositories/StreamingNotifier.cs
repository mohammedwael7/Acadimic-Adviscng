using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Domain.Notifications;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

/// <summary>Temporary, until the INotifier of T10 is merged.</summary>
internal sealed class StreamingNotifier(AppDbContext context, TimeProvider clock) : IStreamingNotifier
{
    public async Task NotifyAsync(
        int userId, NotificationContent content, CancellationToken cancellationToken = default)
    {
        if (await context.Notifications.AnyAsync(
            n => n.UserId == userId && n.DedupKey == content.DedupKey, cancellationToken))
        {
            return;
        }

        var user = await context.Users.SingleAsync(u => u.UserId == userId, cancellationToken);
        context.Notifications.Add(Notification.InApp(userId, content, clock.GetUtcNow().UtcDateTime));
        context.Notifications.Add(user.NotifyByEmail
            ? Notification.ByEmail(userId, user.Email, content)
            : Notification.SkippedEmail(userId, content, "The user turned email off."));
    }
}
