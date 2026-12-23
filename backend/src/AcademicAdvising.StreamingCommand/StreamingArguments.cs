namespace AcademicAdvising.StreamingCommand;

/// <param name="AcademicYear">The year whose summer semester has ended.</param>
/// <param name="AdminEmail">The administrator who runs it, for the audit.</param>
/// <param name="CheckOnly">Shows the result and saves nothing.</param>
public sealed record StreamingArguments(string AcademicYear, string AdminEmail, bool CheckOnly)
{
    public const string Usage = """
        Distributes the Level 1 students of an academic year over the programs (Art. 11). A year is decided once.

          dotnet run --project src/AcademicAdvising.StreamingCommand -- <academic year> --as <email> [--check]

          <academic year>   Such as 2025/2026. Its summer semester must be closed.
          --as <email>      The administrator who runs it.
          --check           Show the result, and save nothing.
        """;

    /// <summary>Null when the arguments are not understood.</summary>
    public static StreamingArguments? Parse(IReadOnlyList<string> args)
    {
        string? year = null, email = null;
        var check = false;
        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--check":
                    check = true;
                    break;
                case "--as" when i + 1 < args.Count:
                    email = args[++i];
                    break;
                case var value when year is null && !value.StartsWith('-'):
                    year = value;
                    break;
                default:
                    return null;
            }
        }

        return year is null || email is null ? null : new(year, email, check);
    }
}
