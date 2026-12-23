using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Catalog;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.Property(c => c.CourseCode).HasMaxLength(20);
        builder.Property(c => c.CodeVariant).HasMaxLength(20);
        builder.Property(c => c.TitleAr).HasMaxLength(200);
        builder.Property(c => c.TitleEn).HasMaxLength(200);
        builder.EnumColumn(c => c.CourseScope, 12, CourseScope.Department);
        builder.Property(c => c.LectureHours).HasFixedDefault((byte)0);
        builder.Property(c => c.PracticalHours).HasFixedDefault((byte)0);
        builder.Property(c => c.IsActive).HasFixedDefault(true);
        builder.CreatedAtColumn();
        builder.Check("CourseLevel", "[CourseLevel] BETWEEN 1 AND 4");
        builder.Check("DefaultTermParity", "[DefaultTermParity] IN (1, 2)");

        // Without a filter, SQL Server also allows only one row with a code and no variant.
        builder.HasIndex(c => new { c.CourseCode, c.CodeVariant }).IsUnique().HasFilter(null);
        builder.HasOne(c => c.Department).WithMany().HasForeignKey(c => c.DepartmentId);
        builder.HasOne<Advisor>().WithMany().HasForeignKey(c => c.CoordinatorAdvisorId);
    }
}

internal sealed class CoursePrerequisiteConfiguration : IEntityTypeConfiguration<CoursePrerequisite>
{
    public void Configure(EntityTypeBuilder<CoursePrerequisite> builder)
    {
        builder.HasKey(p => p.PrerequisiteId);
        builder.Property(p => p.IsActive).HasFixedDefault(true);
        builder.Check("NotSelf", "[CourseId] <> [PrerequisiteCourseId]");
        builder.HasIndex(p => new { p.CourseId, p.PrerequisiteCourseId, p.EffectiveFromSemesterId }).IsUnique();
        builder.HasIndex(p => new { p.CourseId, p.IsActive });
        builder.HasOne(p => p.Course).WithMany(c => c.Prerequisites).HasForeignKey(p => p.CourseId);
        builder.HasOne(p => p.PrerequisiteCourse).WithMany().HasForeignKey(p => p.PrerequisiteCourseId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(p => p.EffectiveFromSemesterId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(p => p.EffectiveToSemesterId);
    }
}
