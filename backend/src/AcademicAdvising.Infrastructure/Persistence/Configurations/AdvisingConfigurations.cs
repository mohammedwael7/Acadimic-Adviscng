using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Advising;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class AdvisingMeetingConfiguration : IEntityTypeConfiguration<AdvisingMeeting>
{
    public void Configure(EntityTypeBuilder<AdvisingMeeting> builder)
    {
        builder.HasKey(m => m.MeetingId);
        builder.Property(m => m.Topic).HasMaxLength(200);
        builder.Property(m => m.CancelReason).HasMaxLength(300);
        builder.EnumColumn(m => m.Status, 15, MeetingStatus.Requested);
        builder.Property(m => m.Location).HasMaxLength(200);
        builder.EnumColumn(m => m.MeetingMode, 10);
        builder.CreatedAtColumn();
        builder.HasIndex(m => new { m.StudentId, m.ScheduledAt });
        builder.HasIndex(m => new { m.AdvisorId, m.Status, m.ScheduledAt });
        builder.HasOne(m => m.Student).WithMany().HasForeignKey(m => m.StudentId);
        builder.HasOne(m => m.Advisor).WithMany().HasForeignKey(m => m.AdvisorId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(m => m.SemesterId);
        builder.HasOne<User>().WithMany().HasForeignKey(m => m.RequestedByUserId);
        builder.HasOne<AcademicRisk>().WithMany().HasForeignKey(m => m.RiskId);
    }
}

internal sealed class AdvisingNoteConfiguration : IEntityTypeConfiguration<AdvisingNote>
{
    public void Configure(EntityTypeBuilder<AdvisingNote> builder)
    {
        builder.HasKey(n => n.NoteId);
        builder.Property(n => n.IsVisibleToStudent).HasFixedDefault(false);
        builder.CreatedAtColumn();
        builder.HasOne<Student>().WithMany().HasForeignKey(n => n.StudentId);
        builder.HasOne<Advisor>().WithMany().HasForeignKey(n => n.AdvisorId);
        builder.HasOne<AdvisingMeeting>().WithMany().HasForeignKey(n => n.MeetingId);
    }
}
