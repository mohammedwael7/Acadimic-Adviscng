using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.Property(r => r.RoleId).ValueGeneratedNever();
        builder.EnumColumn(r => r.RoleName, 50);
        builder.Property(r => r.Description).HasMaxLength(200);
        builder.HasIndex(r => r.RoleName).IsUnique();
    }
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.Property(u => u.Email).HasMaxLength(256);
        builder.Property(u => u.PasswordHash).HasMaxLength(512);
        builder.Property(u => u.FullNameAr).HasMaxLength(150);
        builder.Property(u => u.FullNameEn).HasMaxLength(150);
        builder.Property(u => u.PhoneNumber).HasMaxLength(20);
        builder.Property(u => u.PhotoRef).HasMaxLength(300);
        builder.Property(u => u.AlternateEmail).HasMaxLength(256);
        builder.Property(u => u.NotifyByEmail).HasFixedDefault(true);
        builder.Property(u => u.MustChangePassword).HasFixedDefault(true);
        builder.Property(u => u.FailedLoginCount).HasFixedDefault((byte)0);
        builder.Property(u => u.IsActive).HasFixedDefault(true);
        builder.CreatedAtColumn();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Check("Email", "[Email] LIKE N'%_@_%._%'");
        builder.HasMany(u => u.UserRoles).WithOne().HasForeignKey(r => r.UserId);
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.HasKey(r => new { r.UserId, r.RoleId });
        builder.Property(r => r.AssignedAt).HasDefaultValueSql(ConfigurationExtensions.UtcNow);
        builder.HasOne(r => r.Role).WithMany().HasForeignKey(r => r.RoleId);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(t => t.TokenHash).HasMaxLength(128);
        builder.CreatedAtColumn();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId);
    }
}

internal sealed class PasswordResetCodeConfiguration : IEntityTypeConfiguration<PasswordResetCode>
{
    public void Configure(EntityTypeBuilder<PasswordResetCode> builder)
    {
        builder.HasKey(c => c.UserId);
        builder.Property(c => c.UserId).ValueGeneratedNever();
        builder.Property(c => c.CodeHash).HasMaxLength(512);
        builder.HasOne(c => c.User).WithOne().HasForeignKey<PasswordResetCode>(c => c.UserId);
    }
}
