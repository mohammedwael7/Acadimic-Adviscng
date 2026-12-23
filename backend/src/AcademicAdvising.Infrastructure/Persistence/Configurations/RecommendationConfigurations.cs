using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Recommendations;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class CourseRecommendationSetConfiguration : IEntityTypeConfiguration<CourseRecommendationSet>
{
    public void Configure(EntityTypeBuilder<CourseRecommendationSet> builder)
    {
        builder.HasKey(s => s.SetId);
        builder.EnumColumn(s => s.Status, 10, RecommendationSetStatus.Active);
        builder.Property(s => s.GeneratedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.HasIndex(s => new { s.StudentId, s.SemesterId, s.Status });
        builder.HasOne(s => s.Student).WithMany().HasForeignKey(s => s.StudentId);
        builder.HasOne<Semester>().WithMany().HasForeignKey(s => s.SemesterId);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.CreatedByUserId);
        builder.HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SetId);
    }
}

internal sealed class CourseRecommendationItemConfiguration : IEntityTypeConfiguration<CourseRecommendationItem>
{
    public void Configure(EntityTypeBuilder<CourseRecommendationItem> builder)
    {
        builder.HasKey(i => i.RecItemId);
        builder.EnumColumn(i => i.Kind, 12);
        builder.Property(i => i.ReasonCode).HasMaxLength(30);
        builder.Property(i => i.ReasonText).HasMaxLength(300);
        builder.HasIndex(i => new { i.SetId, i.Priority });
        builder.HasOne(i => i.Course).WithMany().HasForeignKey(i => i.CourseId);
    }
}
