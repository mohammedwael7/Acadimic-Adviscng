using AcademicAdvising.Domain.Notifications;

namespace AcademicAdvising.Application.Notifications;

/// <summary>Only in-app notifications are listed and read. The email rows are the outbox of the email job.</summary>
public interface INotificationRepository
{
    void Add(Notification notification);

    /// <summary>Whether the user already has this event, saved or waiting to be saved.</summary>
    Task<bool> ExistsAsync(int userId, string dedupKey, CancellationToken cancellationToken = default);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<Notification>> GetPageAsync(
        int userId, bool? isRead, int skip, int take, CancellationToken cancellationToken = default);

    Task<int> CountAsync(int userId, bool? isRead, CancellationToken cancellationToken = default);

    Task<Notification?> GetAsync(int userId, long notificationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Notification>> GetUnreadAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Emails that were never tried, or that failed and have waited long enough. The wait doubles after every failure.
    /// </summary>
    Task<IReadOnlyList<Notification>> GetDueEmailsAsync(
        EmailPolicy policy, DateTime now, int take, CancellationToken cancellationToken = default);
}
