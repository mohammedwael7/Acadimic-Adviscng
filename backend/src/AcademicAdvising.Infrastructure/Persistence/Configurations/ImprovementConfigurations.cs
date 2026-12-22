using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class ImprovementPlanConfiguration : IEntityTypeConfiguration<ImprovementPlan>
{
    public void Configure(EntityTypeBuilder<ImprovementPlan> builder)
    {
        builder.Property(p => p.Rationale).HasMaxLength(1000);
        builder.EnumColumn(p => p.Status, 15, ImprovementPlanStatus.Active);
        builder.Property(p => p.OutcomeNote).HasMaxLength(1000);
        builder.CreatedAtColumn();
        builder.Check("Cause", "[RiskId] IS NOT NULL OR [WarningId] IS NOT NULL");
        builder.HasIndex(p => new { p.StudentId, p.Status });
        builder.HasIndex(p => new { p.AdvisorId, p.Status });
        builder.HasOne(p => p.Student).WithMany().HasForeignKey(p => p.StudentId);
        builder.HasOne(p => p.Advisor).WithMany().HasForeignKey(p => p.AdvisorId);
        builder.HasOne<AcademicWarning>().WithMany().HasForeignKey(p => p.WarningId);
        builder.HasOne<AcademicRisk>().WithMany().HasForeignKey(p => p.RiskId);

        // The advisor can remove a step, so EF deletes a removed item. The database itself does not cascade.
        builder.HasMany(p => p.Items).WithOne().HasForeignKey(i => i.ImprovementPlanId)
            .OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class ImprovementPlanItemConfiguration : IEntityTypeConfiguration<ImprovementPlanItem>
{
    public void Configure(EntityTypeBuilder<ImprovementPlanItem> builder)
    {
        builder.HasKey(i => i.PlanItemId);
        builder.EnumColumn(i => i.ActionType, 20);
        builder.Property(i => i.ReasonText).HasMaxLength(300);
        builder.EnumColumn(i => i.ChangeType, 10);
        builder.HasOne(i => i.Course).WithMany().HasForeignKey(i => i.CourseId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(i => i.TargetSemesterId);
    }
}
