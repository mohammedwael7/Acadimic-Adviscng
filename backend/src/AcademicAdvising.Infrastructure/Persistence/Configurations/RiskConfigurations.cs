using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class RiskDetectionRunConfiguration : IEntityTypeConfiguration<RiskDetectionRun>
{
    public void Configure(EntityTypeBuilder<RiskDetectionRun> builder)
    {
        builder.HasKey(r => r.RunId);
        builder.EnumColumn(r => r.TriggerType, 15);
        builder.Property(r => r.StartedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.Property(r => r.StudentsEvaluated).HasFixedDefault(0);
        builder.Property(r => r.RisksCreated).HasFixedDefault(0);
        builder.Property(r => r.RisksResolved).HasFixedDefault(0);
        builder.HasOne<Semester>().WithMany().HasForeignKey(r => r.SemesterId);
    }
}

internal sealed class AcademicRiskConfiguration : IEntityTypeConfiguration<AcademicRisk>
{
    public void Configure(EntityTypeBuilder<AcademicRisk> builder)
    {
        builder.HasKey(r => r.RiskId);
        builder.EnumColumn(r => r.RiskType, 30, style: CodeStyle.UpperSnake);
        builder.Property(r => r.ScopeKey).HasMaxLength(50).HasFixedDefault("");
        builder.EnumColumn(r => r.Severity, 8);
        builder.EnumColumn(r => r.Status, 10, RiskStatus.New);
        builder.Property(r => r.MetricName).HasMaxLength(30);
        builder.Property(r => r.MetricValue).HasPrecision(6, 2);
        builder.Property(r => r.ReasonText).HasMaxLength(500);
        builder.Property(r => r.RecommendedNextStep).HasMaxLength(300);
        builder.Property(r => r.OccurrenceCount).HasFixedDefault((byte)1);
        builder.Property(r => r.DetectedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.Check("ResolvedAt", "[Status] <> N'Resolved' OR [ResolvedAt] IS NOT NULL");
        builder.HasIndex(r => new { r.StudentId, r.RiskType, r.ScopeKey }).IsUnique()
            .HasFilter("[Status] <> N'Resolved'");
        builder.HasIndex(r => new { r.StudentId, r.Status });
        builder.HasIndex(r => new { r.SemesterId, r.Status, r.Severity });
        builder.HasOne(r => r.Student).WithMany().HasForeignKey(r => r.StudentId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(r => r.SemesterId);
        builder.HasOne(r => r.FirstDetectedRun).WithMany().HasForeignKey(r => r.FirstDetectedRunId);
        builder.HasOne(r => r.LastEvaluatedRun).WithMany().HasForeignKey(r => r.LastEvaluatedRunId);
    }
}

internal sealed class AcademicWarningConfiguration : IEntityTypeConfiguration<AcademicWarning>
{
    public void Configure(EntityTypeBuilder<AcademicWarning> builder)
    {
        builder.HasKey(w => w.WarningId);
        builder.EnumColumn(w => w.ReasonCode, 30);
        builder.Property(w => w.CgpaAtIssue).HasPrecision(3, 2);
        builder.EnumColumn(w => w.Status, 15, WarningStatus.Active);
        builder.Property(w => w.IssuedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.Property(w => w.ResolutionNote).HasMaxLength(500);
        builder.CreatedAtColumn();
        builder.Check("WarningNumber", "[WarningNumber] IN (1, 2)");
        builder.HasIndex(w => new { w.SemesterId, w.Status });
        builder.HasOne(w => w.Student).WithMany().HasForeignKey(w => w.StudentId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(w => w.SemesterId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(w => w.ResolvedSemesterId);
        builder.HasOne<AcademicRisk>().WithMany().HasForeignKey(w => w.RiskId);
        builder.HasOne<User>().WithMany().HasForeignKey(w => w.IssuedByUserId);
    }
}
