using AcademicAdvising.Domain.Organization;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Code).HasMaxLength(20);
        builder.Property(d => d.NameAr).HasMaxLength(150);
        builder.Property(d => d.NameEn).HasMaxLength(150);
        builder.Property(d => d.IsActive).HasFixedDefault(true);
        builder.CreatedAtColumn();
        builder.HasIndex(d => d.Code).IsUnique();
    }
}

internal sealed class DivisionConfiguration : IEntityTypeConfiguration<Division>
{
    public void Configure(EntityTypeBuilder<Division> builder)
    {
        builder.Property(d => d.Code).HasMaxLength(20);
        builder.Property(d => d.NameAr).HasMaxLength(100);
        builder.Property(d => d.NameEn).HasMaxLength(100);
        builder.Property(d => d.IsActive).HasFixedDefault(true);
        builder.HasIndex(d => d.Code).IsUnique();
    }
}

internal sealed class AcademicProgramConfiguration : IEntityTypeConfiguration<AcademicProgram>
{
    public void Configure(EntityTypeBuilder<AcademicProgram> builder)
    {
        builder.HasKey(p => p.ProgramId);
        builder.Property(p => p.Code).HasMaxLength(20);
        builder.Property(p => p.NameAr).HasMaxLength(150);
        builder.Property(p => p.NameEn).HasMaxLength(150);
        builder.EnumColumn(p => p.ProgramType, 10, ProgramType.Single);
        builder.Property(p => p.IsActive).HasFixedDefault(true);
        builder.CreatedAtColumn();
        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasOne(p => p.Department).WithMany().HasForeignKey(p => p.DepartmentId);
    }
}

internal sealed class ProgramDivisionConfiguration : IEntityTypeConfiguration<ProgramDivision>
{
    public void Configure(EntityTypeBuilder<ProgramDivision> builder)
    {
        builder.HasKey(p => new { p.DivisionId, p.ProgramId });
        builder.HasOne(p => p.Division).WithMany().HasForeignKey(p => p.DivisionId);
        builder.HasOne(p => p.Program).WithMany(p => p.Divisions).HasForeignKey(p => p.ProgramId);
    }
}
