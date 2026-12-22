using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AcademicAdvising.Infrastructure.Persistence.Conventions;

/// <summary>datetime2 does not store the kind, so every value read back is marked as the UTC time it is.</summary>
internal sealed class UtcDateTimeConverter()
    : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
