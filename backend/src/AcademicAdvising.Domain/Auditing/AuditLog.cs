using System.Text.Json;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Auditing;

public enum AuditCategory
{
    ViewDelegated,
    OnBehalf,
    PlanChange,
    Override,
    Admin,
    Grades,
    Coursework,
    Attendance,
    Publish,
}

/// <summary>A record of one sensitive action. It is saved in the same transaction as the action.</summary>
public sealed class AuditLog : IAppendOnly
{
    private AuditLog() { }

    /// <param name="userId">Who did it. Null means the system.</param>
    /// <param name="action">The action.</param>
    /// <param name="entityName">The table or entity.</param>
    /// <param name="entityId">The record's id.</param>
    /// <param name="category">The kind of action.</param>
    /// <param name="now">The time, in UTC.</param>
    /// <param name="affectedUserId">The user it happened to, if any.</param>
    /// <param name="reason">Required for Override and OnBehalf.</param>
    /// <param name="correlationId">Links the actions of one request.</param>
    /// <param name="oldValues">The previous values, as JSON.</param>
    /// <param name="newValues">The new values, as JSON.</param>
    /// <param name="ipAddress">The caller's address.</param>
    public AuditLog(
        int? userId, string action, string entityName, string entityId, AuditCategory category, DateTime now,
        int? affectedUserId = null, string? reason = null, Guid? correlationId = null, string? oldValues = null,
        string? newValues = null, string? ipAddress = null)
    {
        UserId = userId;
        Action = Guard.Required(action, 50, nameof(Action));
        EntityName = Guard.Required(entityName, 100, nameof(EntityName));
        EntityId = Guard.Required(entityId, 50, nameof(EntityId));
        ActionCategory = category;
        Reason = Guard.Optional(reason, 300, nameof(Reason));
        Guard.That(Reason is not null || category is not (AuditCategory.Override or AuditCategory.OnBehalf),
            "AUDIT_REASON_REQUIRED", $"An action of category {category} needs a reason.");
        AffectedUserId = affectedUserId;
        CorrelationId = correlationId;
        OldValues = Json(oldValues, nameof(OldValues));
        NewValues = Json(newValues, nameof(NewValues));
        IpAddress = Guard.Optional(ipAddress, 45, nameof(IpAddress));
        OccurredAt = Guard.Utc(now, nameof(now));
    }

    public long AuditLogId { get; private set; }
    public int? UserId { get; private set; }
    public string Action { get; private set; } = null!;
    public string EntityName { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public int? AffectedUserId { get; private set; }
    public AuditCategory ActionCategory { get; private set; }
    public string? Reason { get; private set; }
    public Guid? CorrelationId { get; private set; }
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private static string? Json(string? value, string field)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            using var _ = JsonDocument.Parse(value);
            return value;
        }
        catch (JsonException)
        {
            throw new DomainException(Guard.InvalidValue, $"{field} must be valid JSON.");
        }
    }
}
