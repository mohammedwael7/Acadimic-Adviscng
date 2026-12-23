using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class RequirementCategoryConfiguration : IEntityTypeConfiguration<RequirementCategory>
{
    public void Configure(EntityTypeBuilder<RequirementCategory> builder)
    {
        builder.HasKey(c => c.CategoryId);
        builder.Property(c => c.Code).HasMaxLength(20);
        builder.Property(c => c.NameAr).HasMaxLength(100);
        builder.Property(c => c.NameEn).HasMaxLength(100);
        builder.Property(c => c.DisplayOrder).HasFixedDefault((byte)0);
        builder.HasIndex(c => c.Code).IsUnique();
    }
}

internal sealed class StudyPlanConfiguration : IEntityTypeConfiguration<StudyPlan>
{
    public void Configure(EntityTypeBuilder<StudyPlan> builder)
    {
        builder.Property(p => p.PlanName).HasMaxLength(150);
        builder.Property(p => p.VersionNo).HasFixedDefault((short)1);
        builder.Property(p => p.RegulationRef).HasMaxLength(100);
        builder.EnumColumn(p => p.Status, 10, StudyPlanStatus.Draft);
        builder.Property(p => p.TotalRequiredCredits).HasFixedDefault((short)146);
        builder.CreatedAtColumn();
        builder.Check("OneOwner",
            "([ProgramId] IS NULL AND [DivisionId] IS NOT NULL) OR ([ProgramId] IS NOT NULL AND [DivisionId] IS NULL)");
        builder.HasIndex(p => new { p.ProgramId, p.VersionNo }).IsUnique().HasFilter("[ProgramId] IS NOT NULL");
        builder.HasIndex(p => new { p.DivisionId, p.VersionNo }).IsUnique().HasFilter("[DivisionId] IS NOT NULL");
        builder.HasIndex(p => new { p.ProgramId, p.Status, p.VersionNo });
        builder.HasIndex(p => new { p.DivisionId, p.Status });
        builder.HasOne(p => p.Program).WithMany().HasForeignKey(p => p.ProgramId);
        builder.HasOne(p => p.Division).WithMany().HasForeignKey(p => p.DivisionId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(p => p.EffectiveFromSemesterId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(p => p.EffectiveToSemesterId);
        builder.HasMany(p => p.Courses).WithOne().HasForeignKey(c => c.StudyPlanId);
        builder.HasMany(p => p.ElectiveGroups).WithOne().HasForeignKey(g => g.StudyPlanId);
        builder.HasMany(p => p.Requirements).WithOne().HasForeignKey(r => r.StudyPlanId);
    }
}

internal sealed class StudyPlanCourseConfiguration : IEntityTypeConfiguration<StudyPlanCourse>
{
    public void Configure(EntityTypeBuilder<StudyPlanCourse> builder)
    {
        builder.HasKey(c => new { c.StudyPlanId, c.CourseId });
        builder.Property(c => c.IsRequired).HasFixedDefault(true);
        builder.Property(c => c.UnknownPrerequisites).HasMaxLength(100);
        builder.Check("RecommendedLevel", "[RecommendedLevel] BETWEEN 1 AND 4");
        builder.Check("RecommendedTerm", "[RecommendedTerm] IN (1, 2)");
        builder.HasOne(c => c.Course).WithMany().HasForeignKey(c => c.CourseId);
        builder.HasOne(c => c.Category).WithMany().HasForeignKey(c => c.CategoryId);
        builder.HasOne(c => c.ElectiveGroup).WithMany().HasForeignKey(c => c.ElectiveGroupId);
        builder.HasMany(c => c.Prerequisites).WithOne().HasForeignKey(p => new { p.StudyPlanId, p.CourseId });
    }
}

internal sealed class StudyPlanCoursePrerequisiteConfiguration : IEntityTypeConfiguration<StudyPlanCoursePrerequisite>
{
    public void Configure(EntityTypeBuilder<StudyPlanCoursePrerequisite> builder)
    {
        builder.HasKey(p => new { p.StudyPlanId, p.CourseId, p.GroupNo, p.PrerequisiteCourseId });
        builder.Check("NotSelf", "[CourseId] <> [PrerequisiteCourseId]");
        builder.HasOne(p => p.PrerequisiteCourse).WithMany().HasForeignKey(p => p.PrerequisiteCourseId);
    }
}

internal sealed class PlanElectiveGroupConfiguration : IEntityTypeConfiguration<PlanElectiveGroup>
{
    public void Configure(EntityTypeBuilder<PlanElectiveGroup> builder)
    {
        builder.HasKey(g => g.ElectiveGroupId);
        builder.Property(g => g.NameAr).HasMaxLength(150);
    }
}

internal sealed class GraduationRequirementConfiguration : IEntityTypeConfiguration<GraduationRequirement>
{
    public void Configure(EntityTypeBuilder<GraduationRequirement> builder)
    {
        builder.HasKey(r => new { r.StudyPlanId, r.CategoryId });
        builder.HasOne(r => r.Category).WithMany().HasForeignKey(r => r.CategoryId);
    }
}
