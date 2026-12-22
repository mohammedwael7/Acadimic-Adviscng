namespace AcademicAdvising.Domain.Common;

/// <summary>Checks shared by the entities. Every failure is a <see cref="DomainException"/>.</summary>
internal static class Guard
{
    public const string InvalidValue = "INVALID_VALUE";
    public const string InvalidState = "INVALID_STATE";

    /// <summary>Returns the trimmed text, or fails when it is empty or longer than its column.</summary>
    public static string Required(string? value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(InvalidValue, $"{field} is required.");
        }

        return WithinLength(value.Trim(), maxLength, field);
    }

    /// <summary>Returns the trimmed text, or null when it is empty.</summary>
    public static string? Optional(string? value, int maxLength, string field) =>
        string.IsNullOrWhiteSpace(value) ? null : WithinLength(value.Trim(), maxLength, field);

    public static T InRange<T>(T value, T min, T max, string field) where T : IComparable<T> =>
        value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0
            ? value
            : throw new DomainException(InvalidValue, $"{field} must be between {min} and {max}.");

    /// <summary>Every stored time is UTC, so a local time is rejected instead of being saved wrongly.</summary>
    public static DateTime Utc(DateTime value, string field) =>
        value.Kind == DateTimeKind.Utc
            ? value
            : throw new DomainException(InvalidValue, $"{field} must be a UTC time.");

    public static void That(bool condition, string code, string message)
    {
        if (!condition)
        {
            throw new DomainException(code, message);
        }
    }

    /// <summary>Fails when an action is not allowed from the current status.</summary>
    public static void State(bool allowed, object current, string action) =>
        That(allowed, InvalidState, $"Cannot {action} while the status is {current}.");

    private static string WithinLength(string value, int maxLength, string field) =>
        value.Length <= maxLength
            ? value
            : throw new DomainException(InvalidValue, $"{field} must be at most {maxLength} characters.");
}
