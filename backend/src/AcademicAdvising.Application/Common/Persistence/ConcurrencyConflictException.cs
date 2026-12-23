namespace AcademicAdvising.Application.Common.Persistence;

/// <summary>The row changed after it was read. The API answers with 409.</summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The record was changed by someone else. Read it again and retry.", innerException);
