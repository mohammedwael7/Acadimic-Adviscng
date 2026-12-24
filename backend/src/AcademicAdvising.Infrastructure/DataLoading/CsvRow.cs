using System.Globalization;
using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>
/// One line of a file. Reading a bad value records an error and returns a default, so one run reports every
/// bad value instead of stopping at the first.
/// </summary>
internal sealed class CsvRow(
    string file, int line, IReadOnlyDictionary<string, string> values, ICollection<ImportError> errors)
{
    public string File => file;

    public int Line => line;

    public string Text(string column)
    {
        var value = Optional(column);
        if (value is null)
        {
            Error($"{column} is empty.");
        }

        return value ?? "";
    }

    public string? Optional(string column) =>
        values.TryGetValue(column, out var value) && value.Length > 0 ? value : null;

    public T Number<T>(string column) where T : struct, IParsable<T> => OptionalNumber<T>(column) ?? Missing<T>(column);

    public T? OptionalNumber<T>(string column) where T : struct, IParsable<T>
    {
        if (Optional(column) is not { } text)
        {
            return null;
        }

        if (T.TryParse(text, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }

        Error($"{column} is not a valid number.");
        return default(T);
    }

    public T Choice<T>(string column) where T : struct, Enum => OptionalChoice<T>(column) ?? Missing<T>(column);

    public T? OptionalChoice<T>(string column) where T : struct, Enum
    {
        if (Optional(column) is not { } text)
        {
            return null;
        }

        // Enum.TryParse would also accept a number, such as 7.
        foreach (var name in Enum.GetNames<T>())
        {
            if (name.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                return Enum.Parse<T>(name);
            }
        }

        Error($"{column} must be one of: {string.Join(", ", Enum.GetNames<T>())}.");
        return default(T);
    }

    public DateOnly Date(string column)
    {
        if (DateOnly.TryParseExact(Text(column), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        Error($"{column} must be a date such as 2026-09-20.");
        return default;
    }

    /// <summary>The offset is required, because a time without one would be saved two or three hours wrong.</summary>
    public DateTime Time(string column) => OptionalTime(column) ?? Missing<DateTime>(column);

    public DateTime? OptionalTime(string column)
    {
        if (Optional(column) is not { } text)
        {
            return null;
        }

        if (DateTimeOffset.TryParseExact(
            text, "yyyy-MM-dd'T'HH:mmzzz", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time.UtcDateTime;
        }

        Error($"{column} must be a time with its offset, such as 2026-09-20T08:00+03:00.");
        return default(DateTime);
    }

    /// <summary>A semester is written as its year and term, such as "2026/2027 First".</summary>
    public SemesterKey Semester(string column)
    {
        var parts = Text(column).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && Enum.TryParse<Term>(parts[1], out var term) && !char.IsDigit(parts[1][0]))
        {
            return new(parts[0], term);
        }

        Error($"{column} must be a year and a term, such as 2026/2027 First.");
        return default;
    }

    public void Error(string message) => errors.Add(new(file, line, message));

    private T Missing<T>(string column) where T : struct
    {
        Error($"{column} is empty.");
        return default;
    }
}

internal readonly record struct SemesterKey(string AcademicYear, Term Term)
{
    public override string ToString() => $"{AcademicYear} {Term}";
}
