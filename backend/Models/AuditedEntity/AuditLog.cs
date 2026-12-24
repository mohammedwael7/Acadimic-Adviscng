using AcademicAdvisingProject.Models.IdentityAndAccess;

namespace AcademicAdvisingProject.Models.AuditedEntity;

public class AuditLog
{
    public long AuditLogId { get; set; }
    public int? UserId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public string? EntityId { get; set; }
    public int? AffectedUserId { get; set; }
    public string? ActionCategory { get; set; }
    public string? Reason { get; set; }
    public Guid? CorrelationId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public DateTime OccurredAt { get; set; }
    public User? User { get; set; }
}
