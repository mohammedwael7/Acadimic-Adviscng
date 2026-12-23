using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class SemesterConfiguration : IEntityTypeConfiguration<Semester>
{
    public void Configure(EntityTypeBuilder<Semester> builder)
    {
        builder.Property(s => s.AcademicYear).HasMaxLength(9);
        builder.EnumColumn(s => s.Term, 10);
        builder.EnumColumn(s => s.Status, 20, SemesterStatus.Planned);
        builder.Property(s => s.ResultsLocked).HasFixedDefault(false);
        builder.CreatedAtColumn();
        builder.Check("Dates", "[EndDate] > [StartDate]");
    }
}

internal sealed class RegistrationPeriodConfiguration : IEntityTypeConfiguration<RegistrationPeriod>
{
    public void Configure(EntityTypeBuilder<RegistrationPeriod> builder)
    {
        builder.HasKey(p => p.PeriodId);
        builder.EnumColumn(p => p.PeriodType, 10);
        builder.EnumColumn(p => p.State, 10, PeriodState.Scheduled);
        builder.CreatedAtColumn();
        builder.Check("Window", "[ScheduledCloseAt] > [ScheduledOpenAt]");
        builder.HasIndex(p => new { p.SemesterId, p.PeriodType, p.State });
        builder.HasOne(p => p.Semester).WithMany().HasForeignKey(p => p.SemesterId);
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.OpenedByUserId);
    }
}

internal sealed class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.HasKey(o => o.OfferingId);
        builder.Property(o => o.IsActive).HasFixedDefault(true);
        builder.Property(o => o.SummerOnlyForRetake).HasFixedDefault(false);
        builder.Property(o => o.InstructorName).HasMaxLength(150);
        builder.RowVersionColumn();
        builder.HasIndex(o => new { o.CourseId, o.SemesterId }).IsUnique();
        builder.HasIndex(o => new { o.SemesterId, o.IsActive });
        builder.HasOne(o => o.Course).WithMany().HasForeignKey(o => o.CourseId);
        builder.HasOne(o => o.Semester).WithMany().HasForeignKey(o => o.SemesterId);
    }
}

internal sealed class GradePublicationConfiguration : IEntityTypeConfiguration<GradePublication>
{
    public void Configure(EntityTypeBuilder<GradePublication> builder)
    {
        builder.HasKey(p => p.PublicationId);
        builder.EnumColumn(p => p.ResultType, 15);
        builder.Property(p => p.IsPublished).HasFixedDefault(false);

        // No filter: a null ProgramId means every program, and only one such row may exist. EF would otherwise
        // leave rows with a null out of the unique index.
        builder.HasIndex(p => new { p.SemesterId, p.ProgramId, p.ResultType }).IsUnique().HasFilter(null);
        builder.HasOne<Semester>().WithMany().HasForeignKey(p => p.SemesterId);
        builder.HasOne<AcademicProgram>().WithMany().HasForeignKey(p => p.ProgramId);
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.PublishedByUserId);
    }
}
