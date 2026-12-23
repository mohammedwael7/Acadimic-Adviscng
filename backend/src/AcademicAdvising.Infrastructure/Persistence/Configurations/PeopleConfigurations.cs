using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.Property(s => s.NationalId).HasMaxLength(14);
        builder.Property(s => s.StudentNumber).HasMaxLength(20);
        builder.Property(s => s.AcademicLevel).HasFixedDefault((byte)1);
        builder.EnumColumn(s => s.Status, 15, StudentStatus.Active);
        builder.EnumColumn(s => s.Gender, 10);
        builder.Property(s => s.Nationality).HasMaxLength(50);
        builder.CreatedAtColumn();
        builder.Check("AcademicLevel", "[AcademicLevel] BETWEEN 1 AND 4");
        builder.Check("NationalId", "LEN([NationalId]) = 14");
        builder.HasIndex(s => s.NationalId).IsUnique();
        builder.HasIndex(s => s.StudentNumber).IsUnique();
        builder.HasIndex(s => s.DivisionId);
        builder.HasOne(s => s.User).WithOne().HasForeignKey<Student>(s => s.UserId);
        builder.HasOne(s => s.Division).WithMany().HasForeignKey(s => s.DivisionId);
        builder.HasOne(s => s.Program).WithMany().HasForeignKey(s => s.ProgramId);
        builder.HasOne(s => s.AdmissionSemester).WithMany().HasForeignKey(s => s.AdmissionSemesterId);
    }
}

internal sealed class StudentProgramChoiceConfiguration : IEntityTypeConfiguration<StudentProgramChoice>
{
    public void Configure(EntityTypeBuilder<StudentProgramChoice> builder)
    {
        builder.HasKey(c => c.ChoiceId);
        builder.EnumColumn(c => c.Outcome, 12, ChoiceOutcome.Pending);
        builder.Check("PreferenceOrder", $"[PreferenceOrder] BETWEEN 1 AND {StudentProgramChoice.MaxPreferences}");
        builder.HasIndex(c => new { c.StudentId, c.PreferenceOrder, c.RoundSemesterId }).IsUnique();
        builder.HasIndex(c => new { c.StudentId, c.ProgramId, c.RoundSemesterId }).IsUnique();
        builder.HasIndex(c => new { c.RoundSemesterId, c.ProgramId, c.Outcome });
        builder.HasOne(c => c.Student).WithMany().HasForeignKey(c => c.StudentId);
        builder.HasOne(c => c.Program).WithMany().HasForeignKey(c => c.ProgramId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(c => c.RoundSemesterId);
    }
}

internal sealed class StudentStudyPlanConfiguration : IEntityTypeConfiguration<StudentStudyPlan>
{
    public void Configure(EntityTypeBuilder<StudentStudyPlan> builder)
    {
        builder.HasIndex(p => p.StudentId).IsUnique().HasFilter("[EffectiveTo] IS NULL");
        builder.HasIndex(p => new { p.StudentId, p.EffectiveFrom });
        builder.HasOne(p => p.Student).WithMany().HasForeignKey(p => p.StudentId);
        builder.HasOne(p => p.StudyPlan).WithMany().HasForeignKey(p => p.StudyPlanId);
    }
}

internal sealed class AdvisorConfiguration : IEntityTypeConfiguration<Advisor>
{
    public void Configure(EntityTypeBuilder<Advisor> builder)
    {
        builder.Property(a => a.AcademicTitle).HasMaxLength(50);
        builder.Property(a => a.IsActive).HasFixedDefault(true);
        builder.Property(a => a.OfficeHours).HasMaxLength(200);
        builder.Property(a => a.OfficeLocation).HasMaxLength(100);
        builder.CreatedAtColumn();
        builder.HasOne(a => a.User).WithOne().HasForeignKey<Advisor>(a => a.UserId);
        builder.HasOne(a => a.Department).WithMany().HasForeignKey(a => a.DepartmentId);
    }
}

internal sealed class AdvisorAssignmentConfiguration : IEntityTypeConfiguration<AdvisorAssignment>
{
    public void Configure(EntityTypeBuilder<AdvisorAssignment> builder)
    {
        builder.HasKey(a => a.AssignmentId);
        builder.Property(a => a.Reason).HasMaxLength(300);
        builder.HasIndex(a => a.StudentId).IsUnique().HasFilter("[EffectiveTo] IS NULL");
        builder.HasIndex(a => new { a.StudentId, a.EffectiveFrom });
        builder.HasIndex(a => new { a.AdvisorId, a.EffectiveTo });
        builder.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.StudentId);
        builder.HasOne(a => a.Advisor).WithMany().HasForeignKey(a => a.AdvisorId);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.AssignedByUserId);
    }
}
