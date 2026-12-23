using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Notifications;

public enum NotificationChannel
{
    InApp,
    Email,
}

public enum NotificationCategory
{
    Risk,
    Warning,
    ImprovementPlan,
    Recommendation,
    Registration,
    Streaming,
    Meeting,
    Results,
    Absence,
    CourseAssignment,
    System,
}

public enum DeliveryStatus
{
    Pending,
    Sent,
    Failed,

    /// <summary>The email address is missing or the user turned email off.</summary>
    Skipped,
}

/// <summary>What a notification says. The same content can go to both channels.</summary>
/// <param name="Type">The event, such as RISK_NEW.</param>
/// <param name="Category">The group it is listed under.</param>
/// <param name="Title">The title.</param>
/// <param name="Body">The text.</param>
/// <param name="DedupKey">Prevents a second notification for the same event, user and channel.</param>
/// <param name="RiskId">The related risk, if any.</param>
/// <param name="RelatedEntity">The type of the related record, if any.</param>
/// <param name="RelatedEntityId">Its id.</param>
public sealed record NotificationContent(
    string Type,
    NotificationCategory Category,
    string Title,
    string Body,
    string? DedupKey = null,
    long? RiskId = null,
    string? RelatedEntity = null,
    int? RelatedEntityId = null);

/// <summary>One notification to one user on one channel.</summary>
public sealed class Notification : ICreatedAt
{
    private Notification() { }

    private Notification(int userId, NotificationChannel channel, NotificationContent content)
    {
        UserId = userId;
        Channel = channel;
        Type = Guard.Required(content.Type, 40, nameof(Type));
        Category = content.Category;
        Title = Guard.Required(content.Title, 200, nameof(Title));
        Body = Guard.Required(content.Body, 1000, nameof(Body));
        DedupKey = Guard.Optional(content.DedupKey, 120, nameof(DedupKey));
        RiskId = content.RiskId;
        RelatedEntity = Guard.Optional(content.RelatedEntity, 50, nameof(RelatedEntity));
        RelatedEntityId = content.RelatedEntityId;
    }

    public long NotificationId { get; private set; }
    public int UserId { get; private set; }
    public string Type { get; private set; } = null!;
    public NotificationChannel Channel { get; private set; }
    public NotificationCategory Category { get; private set; }
    public DeliveryStatus DeliveryStatus { get; private set; }

    /// <summary>Snapshot of the address used.</summary>
    public string? ToEmail { get; private set; }

    public byte AttemptCount { get; private set; }
    public DateTime? LastAttemptAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? FailureReason { get; private set; }
    public string? DedupKey { get; private set; }
    public long? RiskId { get; private set; }

    /// <summary>Phase 2 link to AbsenceThresholdEvents. A plain column in Phase 1.</summary>
    public long? AbsenceEventId { get; private set; }

    public string Title { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public string? RelatedEntity { get; private set; }
    public int? RelatedEntityId { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ReadAt { get; private set; }

    /// <summary>An in-app notification is delivered as soon as it is saved.</summary>
    public static Notification InApp(int userId, NotificationContent content, DateTime now) =>
        new(userId, NotificationChannel.InApp, content)
        {
            DeliveryStatus = DeliveryStatus.Sent,
            SentAt = Guard.Utc(now, nameof(now)),
        };

    /// <summary>An email waits for the dispatch job.</summary>
    public static Notification ByEmail(int userId, string toEmail, NotificationContent content) =>
        new(userId, NotificationChannel.Email, content)
        {
            ToEmail = Guard.Required(toEmail, 256, nameof(ToEmail)),
        };

    /// <summary>Records an email that must not be sent (BR-NOT-02).</summary>
    public static Notification SkippedEmail(int userId, NotificationContent content, string reason) =>
        new(userId, NotificationChannel.Email, content)
        {
            DeliveryStatus = DeliveryStatus.Skipped,
            FailureReason = Guard.Required(reason, 300, nameof(FailureReason)),
        };

    public void MarkSent(DateTime now)
    {
        RecordAttempt(now);
        DeliveryStatus = DeliveryStatus.Sent;
        SentAt = now;
        FailureReason = null;
    }

    /// <summary>A failed email can be tried again.</summary>
    public void MarkFailed(string reason, DateTime now)
    {
        RecordAttempt(now);
        DeliveryStatus = DeliveryStatus.Failed;
        FailureReason = Guard.Required(reason, 300, nameof(FailureReason));
    }

    /// <summary>Safe to call twice: the first reading time is kept.</summary>
    public void MarkRead(DateTime now)
    {
        Guard.That(Channel == NotificationChannel.InApp, Guard.InvalidState, "Only in-app notifications are read.");
        IsRead = true;
        ReadAt ??= Guard.Utc(now, nameof(now));
    }

    private void RecordAttempt(DateTime now)
    {
        Guard.State(DeliveryStatus is DeliveryStatus.Pending or DeliveryStatus.Failed, DeliveryStatus,
            "send the notification");
        LastAttemptAt = Guard.Utc(now, nameof(now));
        if (AttemptCount < byte.MaxValue)
        {
            AttemptCount++;
        }
    }
}
