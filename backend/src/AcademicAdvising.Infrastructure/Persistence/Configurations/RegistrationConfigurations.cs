using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class RegistrationRequestConfiguration : IEntityTypeConfiguration<RegistrationRequest>
{
    public void Configure(EntityTypeBuilder<RegistrationRequest> builder)
    {
        builder.HasKey(r => r.RequestId);
        builder.EnumColumn(r => r.Mode, 10, RequestMode.Self);
        builder.Property(r => r.AssistReason).HasMaxLength(300);
        builder.EnumColumn(r => r.Status, 15, RequestStatus.Draft);
        builder.Property(r => r.CgpaAtSubmission).HasPrecision(3, 2);
        builder.CreatedAtColumn();
        builder.RowVersionColumn();
        builder.Check("ConfirmedAt", "[Status] <> N'Confirmed' OR [ConfirmedAt] IS NOT NULL");
        builder.Check("AssistReason", "[Mode] <> N'Assisted' OR [AssistReason] IS NOT NULL");
        builder.HasIndex(r => new { r.StudentId, r.SemesterId }).IsUnique().HasFilter("[Status] = N'Draft'");
        builder.HasIndex(r => r.StudentId);
        builder.HasIndex(r => new { r.SemesterId, r.Status });
        builder.HasOne(r => r.Student).WithMany().HasForeignKey(r => r.StudentId);
        builder.HasOne(r => r.Semester).WithMany().HasForeignKey(r => r.SemesterId);
        builder.HasOne(r => r.Period).WithMany().HasForeignKey(r => r.PeriodId);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.ActingUserId);

        // The only cascades in the database: an unconfirmed draft goes with its items and results.
        builder.HasMany(r => r.Items).WithOne().HasForeignKey(i => i.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(r => r.ValidationResults).WithOne().HasForeignKey(v => v.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RegistrationRequestItemConfiguration : IEntityTypeConfiguration<RegistrationRequestItem>
{
    public void Configure(EntityTypeBuilder<RegistrationRequestItem> builder)
    {
        builder.HasKey(i => i.ItemId);
        builder.HasOne(i => i.Course).WithMany().HasForeignKey(i => i.CourseId);
        builder.HasOne<CourseRecommendationItem>().WithMany().HasForeignKey(i => i.SourceRecItemId);
    }
}

internal sealed class RegistrationValidationResultConfiguration : IEntityTypeConfiguration<RegistrationValidationResult>
{
    public void Configure(EntityTypeBuilder<RegistrationValidationResult> builder)
    {
        builder.HasKey(v => v.ValidationId);
        builder.Property(v => v.RuleCode).HasMaxLength(50);
        builder.EnumColumn(v => v.Severity, 10);
        builder.Property(v => v.Message).HasMaxLength(500);
        builder.Property(v => v.ValidatedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.HasOne(v => v.Item).WithMany().HasForeignKey(v => v.ItemId);
    }
}
