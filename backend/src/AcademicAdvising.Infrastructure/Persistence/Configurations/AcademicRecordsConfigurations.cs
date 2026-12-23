using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.EnumColumn(e => e.Status, 15, EnrollmentStatus.Registered);
        builder.Property(e => e.GradeLetter).HasMaxLength(3);
        builder.EnumColumn(e => e.RegistrationMode, 10, EnrollmentMode.Self);
        builder.Property(e => e.PracticalScore).HasPrecision(5, 2);
        builder.Property(e => e.FinalWrittenScore).HasPrecision(5, 2);
        builder.Property(e => e.TotalScorePct).HasPrecision(5, 2);
        builder.Property(e => e.GradePoints).HasPrecision(3, 2);
        builder.Property(e => e.SectionCode).HasMaxLength(10);
        builder.CreatedAtColumn();
        builder.RowVersionColumn();
        builder.Check("Grade",
            "([Status] IN (N'Completed', N'Deprived') AND [GradeLetter] IS NOT NULL) OR "
            + "([Status] IN (N'Registered', N'Dropped') AND [GradeLetter] IS NULL)");
        builder.Check("Offering", "[OfferingId] IS NOT NULL OR [RegistrationMode] = N'Exempted'");

        builder.HasIndex(e => new { e.StudentId, e.CourseId, e.SemesterId }).IsUnique();
        builder.HasIndex(e => new { e.StudentId, e.Status })
            .IncludeProperties(e => new { e.CourseId, e.SemesterId, e.GradeLetter, e.CreditHoursAtEnrollment });
        builder.HasIndex(e => new { e.CourseId, e.SemesterId });
        builder.HasIndex(e => new { e.OfferingId, e.Status }).IncludeProperties(e => e.StudentId);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId);
        builder.HasOne(e => e.Course).WithMany().HasForeignKey(e => e.CourseId);
        builder.HasOne(e => e.Semester).WithMany().HasForeignKey(e => e.SemesterId);
        builder.HasOne(e => e.Grade).WithMany().HasForeignKey(e => e.GradeLetter);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.RegisteredByUserId);
        builder.HasOne<RuleOverride>().WithMany().HasForeignKey(e => e.OverrideId);
        builder.HasOne<RegistrationRequestItem>().WithOne()
            .HasForeignKey<Enrollment>(e => e.RegistrationRequestItemId);

        // The three columns together stop an enrollment from pointing at another course's or semester's offering.
        builder.HasOne(e => e.Offering).WithMany()
            .HasForeignKey(e => new { e.OfferingId, e.CourseId, e.SemesterId })
            .HasPrincipalKey(o => new { o.OfferingId, o.CourseId, o.SemesterId });
    }
}

internal sealed class StudentSemesterSummaryConfiguration : IEntityTypeConfiguration<StudentSemesterSummary>
{
    public void Configure(EntityTypeBuilder<StudentSemesterSummary> builder)
    {
        builder.HasKey(s => s.SummaryId);
        builder.Property(s => s.SemesterGpa).HasPrecision(3, 2);
        builder.Property(s => s.CumulativeGpa).HasPrecision(3, 2);
        builder.EnumColumn(s => s.StandingCode, 20);
        builder.Property(s => s.CalculatedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.HasIndex(s => new { s.StudentId, s.SemesterId }).IsUnique();
        builder.HasIndex(s => new { s.SemesterId, s.StandingCode });
        builder.HasOne(s => s.Student).WithMany().HasForeignKey(s => s.StudentId);
        builder.HasOne(s => s.Semester).WithMany().HasForeignKey(s => s.SemesterId);
        builder.HasOne(s => s.Standing).WithMany().HasForeignKey(s => s.StandingCode);
    }
}
