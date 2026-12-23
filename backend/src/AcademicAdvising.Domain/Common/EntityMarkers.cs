namespace AcademicAdvising.Domain.Common;

/// <summary>The row records when it was created. The database fills the value.</summary>
public interface ICreatedAt
{
    DateTime CreatedAt { get; }
}

/// <summary>The row also records its last change. Infrastructure fills the value on save.</summary>
public interface IAuditable : ICreatedAt
{
    DateTime? UpdatedAt { get; }
}

/// <summary>Rows are inserted once and never changed or deleted. Infrastructure enforces it on save.</summary>
public interface IAppendOnly;
