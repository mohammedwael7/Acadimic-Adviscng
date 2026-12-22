using System.Linq.Expressions;
using AcademicAdvising.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicAdvising.Infrastructure.Persistence.Conventions;

internal static class ConfigurationExtensions
{
    public const string UtcNow = "SYSUTCDATETIME()";

    /// <summary>
    /// Stores the enum as text and adds a CHECK with exactly its values, so the enum in Domain is the only
    /// list to maintain.
    /// </summary>
    public static void EnumColumn<TEntity, TEnum>(
        this EntityTypeBuilder<TEntity> builder, Expression<Func<TEntity, TEnum>> property, int maxLength,
        TEnum? defaultValue = null, CodeStyle style = CodeStyle.Pascal)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var column = builder.Property(property)
            .HasConversion(v => EnumCodes.ToCode(v, style), v => EnumCodes.FromCode<TEnum>(v, style))
            .HasMaxLength(maxLength);
        if (defaultValue is not null)
        {
            column.HasFixedDefault(defaultValue.Value);
        }

        builder.AllowOnly<TEntity, TEnum>(column.Metadata.Name, style);
    }

    /// <inheritdoc cref="EnumColumn{TEntity,TEnum}(EntityTypeBuilder{TEntity},Expression{Func{TEntity,TEnum}},int,TEnum?,CodeStyle)"/>
    public static void EnumColumn<TEntity, TEnum>(
        this EntityTypeBuilder<TEntity> builder, Expression<Func<TEntity, TEnum?>> property, int maxLength)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var column = builder.Property(property)
            .HasConversion(
                v => EnumCodes.ToCode(v!.Value, CodeStyle.Pascal), v => EnumCodes.FromCode<TEnum>(v, CodeStyle.Pascal))
            .HasMaxLength(maxLength);
        builder.AllowOnly<TEntity, TEnum>(column.Metadata.Name, CodeStyle.Pascal);
    }

    /// <summary>
    /// Adds a database default without letting EF skip the column on insert. Otherwise EF would replace a
    /// deliberate <c>false</c> or <c>0</c> with the default.
    /// </summary>
    public static PropertyBuilder<T> HasFixedDefault<T>(this PropertyBuilder<T> property, T value) =>
        property.HasDefaultValue(value).ValueGeneratedNever();

    public static void Check<TEntity>(this EntityTypeBuilder<TEntity> builder, string name, string sql)
        where TEntity : class =>
        builder.ToTable(t => t.HasCheckConstraint($"CK_{builder.Metadata.GetTableName()}_{name}", sql));

    public static void CreatedAtColumn<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class, ICreatedAt =>
        builder.Property(e => e.CreatedAt).HasDefaultValueSql(UtcNow);

    /// <summary>
    /// A technical column that makes a stale update fail instead of overwriting someone else's change. It is a
    /// shadow property, so Domain does not know about it.
    /// </summary>
    public static void RowVersionColumn<TEntity>(this EntityTypeBuilder<TEntity> builder) where TEntity : class =>
        builder.Property<byte[]>("RowVersion").IsRowVersion();

    private static void AllowOnly<TEntity, TEnum>(
        this EntityTypeBuilder<TEntity> builder, string column, CodeStyle style)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var values = Enum.GetValues<TEnum>().Select(v => $"N'{EnumCodes.ToCode(v, style)}'");
        builder.Check(column, $"[{column}] IN ({string.Join(", ", values)})");
    }
}
