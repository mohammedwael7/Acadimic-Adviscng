using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(n => n.Type).HasMaxLength(40);
        builder.EnumColumn(n => n.Channel, 8);
        builder.EnumColumn(n => n.Category, 25, style: CodeStyle.UpperSnake);
        builder.EnumColumn(n => n.DeliveryStatus, 10, DeliveryStatus.Pending);
        builder.Property(n => n.ToEmail).HasMaxLength(256);
        builder.Property(n => n.AttemptCount).HasFixedDefault((byte)0);
        builder.Property(n => n.FailureReason).HasMaxLength(300);
        builder.Property(n => n.DedupKey).HasMaxLength(120);
        builder.Property(n => n.Title).HasMaxLength(200);
        builder.Property(n => n.Body).HasMaxLength(1000);
        builder.Property(n => n.RelatedEntity).HasMaxLength(50);
        builder.Property(n => n.IsRead).HasFixedDefault(false);
        builder.CreatedAtColumn();
        builder.HasIndex(n => new { n.UserId, n.Channel, n.DedupKey }).IsUnique()
            .HasFilter("[DedupKey] IS NOT NULL");
        builder.HasIndex(n => new { n.UserId, n.Channel, n.IsRead, n.CreatedAt });
        builder.HasIndex(n => new { n.Channel, n.DeliveryStatus, n.LastAttemptAt });
        builder.HasOne<User>().WithMany().HasForeignKey(n => n.UserId);
        builder.HasOne<AcademicRisk>().WithMany().HasForeignKey(n => n.RiskId);

        // AbsenceEventId gets its foreign key in Phase 2, with the AbsenceThresholdEvents table.
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.Action).HasMaxLength(50);
        builder.Property(a => a.EntityName).HasMaxLength(100);
        builder.Property(a => a.EntityId).HasMaxLength(50);
        // The dictionary says nvarchar(12), but its own value ViewDelegated has 13 characters.
        builder.EnumColumn(a => a.ActionCategory, 20, AuditCategory.Admin);
        builder.Property(a => a.Reason).HasMaxLength(300);
        builder.Property(a => a.IpAddress).HasMaxLength(45);
        builder.Property(a => a.OccurredAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.HasIndex(a => new { a.AffectedUserId, a.OccurredAt });
        builder.HasIndex(a => new { a.EntityName, a.EntityId });
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.AffectedUserId);
    }
}
