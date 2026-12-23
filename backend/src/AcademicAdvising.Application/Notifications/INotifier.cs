using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;

namespace AcademicAdvising.Application.Notifications;

/// <summary>
/// Tells a user about an event, in the application and by email. It adds the rows to the current unit of work, so
/// the caller saves them together with the action or not at all. A job sends the emails later, so a mail server
/// that is down never stops an academic action (FR-NOT-02).
/// </summary>
public interface INotifier
{
    /// <summary>Does nothing when the user already has a notification with the same dedup key (FR-NOT-01).</summary>
    Task NotifyAsync(int userId, NotificationContent content, CancellationToken cancellationToken = default);
}

internal sealed class Notifier(
    INotificationRepository notifications, IUserRepository users, EmailPolicy email, TimeProvider clock) : INotifier
{
    public async Task NotifyAsync(
        int userId, NotificationContent content, CancellationToken cancellationToken = default)
    {
        if (content.DedupKey is not null
            && await notifications.ExistsAsync(userId, content.DedupKey, cancellationToken))
        {
            return;
        }

        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException($"There is no user {userId} to notify.");
        notifications.Add(Notification.InApp(userId, content, clock.GetUtcNow().UtcDateTime));
        notifications.Add(ReasonToSkipEmail(user) is { } reason
            ? Notification.SkippedEmail(userId, content, reason)
            : Notification.ByEmail(userId, user.Email, content));
    }

    /// <summary>BR-NOT-02. The data dictionary adds that an address that was never verified gets no email.</summary>
    private string? ReasonToSkipEmail(User user) => user switch
    {
        { IsActive: false } => "الحساب غير مفعل",
        { NotifyByEmail: false } => "المستخدم أوقف إشعارات البريد",
        { EmailVerifiedAt: null } => "البريد لم يتم التحقق منه",
        _ when !email.IsEnabled => "خدمة البريد غير مفعلة",
        _ => null,
    };
}
