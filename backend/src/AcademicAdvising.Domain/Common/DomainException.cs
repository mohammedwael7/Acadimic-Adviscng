namespace AcademicAdvising.Domain.Common;

/// <summary>
/// A domain rule was broken. <see cref="Code"/> is stable, so the API can map it to an Arabic message.
/// </summary>
public sealed class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
