using AcademicAdvising.Domain.Notifications;

namespace AcademicAdvising.Application.Streaming;

/// <summary>
/// Stands in for the INotifier of T10, with the same signature. Replace it when T10 is merged.
/// </summary>
public interface IStreamingNotifier
{
    /// <summary>
    /// Adds the in-app and the email notification to the current unit of work. Does nothing when the user
    /// already has a notification with the same key. The caller saves.
    /// </summary>
    Task NotifyAsync(int userId, NotificationContent content, CancellationToken cancellationToken = default);
}
