using System.Text.RegularExpressions;

namespace AcademicAdvising.Infrastructure.Persistence.Conventions;

/// <summary>How an enum value is written in the database.</summary>
internal enum CodeStyle
{
    /// <summary>InProgress stays InProgress.</summary>
    Pascal,

    /// <summary>LowCgpa becomes LOW_CGPA.</summary>
    UpperSnake,

    /// <summary>Int becomes int.</summary>
    Lower,
}

internal static partial class EnumCodes
{
    public static string ToCode<TEnum>(TEnum value, CodeStyle style) where TEnum : struct, Enum => style switch
    {
        CodeStyle.UpperSnake => WordStart().Replace(value.ToString(), "_$1").ToUpperInvariant(),
        CodeStyle.Lower => value.ToString().ToLowerInvariant(),
        _ => value.ToString(),
    };

    public static TEnum FromCode<TEnum>(string code, CodeStyle style) where TEnum : struct, Enum
    {
        foreach (var value in Enum.GetValues<TEnum>())
        {
            if (ToCode(value, style) == code)
            {
                return value;
            }
        }

        throw new InvalidOperationException($"'{code}' is not a {typeof(TEnum).Name}.");
    }

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex WordStart();
}
