using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class GradeScaleConfiguration : IEntityTypeConfiguration<GradeScale>
{
    public void Configure(EntityTypeBuilder<GradeScale> builder)
    {
        builder.HasKey(g => g.GradeLetter);
        builder.Property(g => g.GradeLetter).HasMaxLength(3);
        builder.Property(g => g.NameAr).HasMaxLength(20);
        builder.Property(g => g.MinPct).HasPrecision(5, 2);
        builder.Property(g => g.MaxPct).HasPrecision(5, 2);
        builder.Property(g => g.MinPoints).HasPrecision(3, 2);
        builder.Property(g => g.MaxPoints).HasPrecision(3, 2);
        builder.Property(g => g.CountsInGpa).HasFixedDefault(true);
    }
}

internal sealed class AcademicStandingConfiguration : IEntityTypeConfiguration<AcademicStanding>
{
    public void Configure(EntityTypeBuilder<AcademicStanding> builder)
    {
        builder.HasKey(s => s.StandingCode);
        builder.EnumColumn(s => s.StandingCode, 20);
        builder.Property(s => s.NameAr).HasMaxLength(60);
        builder.Property(s => s.NameEn).HasMaxLength(60);
        builder.Property(s => s.MinCgpa).HasPrecision(3, 2);
        builder.Property(s => s.MinCreditLoad).HasFixedDefault((byte)14);
        builder.Property(s => s.IsActive).HasFixedDefault(true);
    }
}

internal sealed class AcademicRuleConfiguration : IEntityTypeConfiguration<AcademicRule>
{
    public void Configure(EntityTypeBuilder<AcademicRule> builder)
    {
        builder.HasKey(r => r.RuleId);
        builder.Property(r => r.RuleCode).HasMaxLength(50);
        builder.EnumColumn(r => r.ValueType, 10, style: CodeStyle.Lower);
        builder.Property(r => r.RuleValue).HasMaxLength(100);
        builder.Property(r => r.Description).HasMaxLength(300);
        builder.Property(r => r.SourceRef).HasMaxLength(50);
        builder.Property(r => r.IsOfficial).HasFixedDefault(false);
        builder.Property(r => r.IsActive).HasFixedDefault(true);
        builder.CreatedAtColumn();
        builder.HasIndex(r => new { r.RuleCode, r.IsActive });
        builder.HasOne<AcademicProgram>().WithMany().HasForeignKey(r => r.ProgramId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(r => r.EffectiveFromSemesterId);
    }
}

internal sealed class RuleOverrideConfiguration : IEntityTypeConfiguration<RuleOverride>
{
    public void Configure(EntityTypeBuilder<RuleOverride> builder)
    {
        builder.HasKey(o => o.OverrideId);
        builder.Property(o => o.RuleCode).HasMaxLength(50);
        builder.Property(o => o.Reason).HasMaxLength(500);
        builder.Property(o => o.DecisionRef).HasMaxLength(100);
        builder.Property(o => o.GrantedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.EnumColumn(o => o.Status, 10, OverrideStatus.Active);
        builder.HasOne<Student>().WithMany().HasForeignKey(o => o.StudentId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(o => o.SemesterId);
        builder.HasOne<User>().WithMany().HasForeignKey(o => o.GrantedByUserId);
    }
}
