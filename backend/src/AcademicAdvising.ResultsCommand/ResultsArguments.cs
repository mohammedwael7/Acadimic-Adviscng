using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.ResultsCommand;

public enum ResultsAction
{
    Close,
    Publish,
    Withdraw,
}

/// <param name="Action">What to do with the semester.</param>
/// <param name="AcademicYear">Such as 2026/2027.</param>
/// <param name="Term">First, Second or Summer.</param>
/// <param name="AdminEmail">The administrator who runs it, for the audit.</param>
/// <param name="Types">What to publish or withdraw.</param>
/// <param name="ProgramCode">Null means every program.</param>
/// <param name="CheckOnly">Shows the result and saves nothing.</param>
public sealed record ResultsArguments(
    ResultsAction Action, string AcademicYear, Term Term, string AdminEmail, IReadOnlyList<ResultType> Types,
    string? ProgramCode, bool CheckOnly)
{
    public const string Usage = """
        Closes a semester, and shows its results to the students or hides them again.

          dotnet run --project src/AcademicAdvising.ResultsCommand -- close    <year> <term> --as <email> [--check]
          dotnet run --project src/AcademicAdvising.ResultsCommand -- publish  <year> <term> --as <email> [--check]
          dotnet run --project src/AcademicAdvising.ResultsCommand -- withdraw <year> <term> --as <email> [--check]

          <year> <term>     Such as 2026/2027 First. The terms are First, Second and Summer.
          --as <email>      The administrator who runs it.
          --only <types>    Not all three, but these: Final, SemesterGpa, CumulativeGpa. Separate them with a comma.
          --program <code>  Only the students of this program. It wins over what is set for every program.
          --check           Show the result, and save nothing.

          Closing needs a result for every registration. Publishing needs a closed semester, and an average is never
          visible without the final results.
        """;

    private static readonly ResultType[] All = [ResultType.Final, ResultType.SemesterGpa, ResultType.CumulativeGpa];

    /// <summary>Null when the arguments are not understood.</summary>
    public static ResultsArguments? Parse(IReadOnlyList<string> args)
    {
        if (args.Count < 3 || !TryName(args[0], out ResultsAction action) || args[1].StartsWith('-')
            || !TryName(args[2], out Term term))
        {
            return null;
        }

        string? email = null, program = null;
        List<ResultType>? types = null;
        var check = false;
        for (var i = 3; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--check":
                    check = true;
                    break;
                case "--as" when i + 1 < args.Count:
                    email = args[++i];
                    break;
                case "--program" when i + 1 < args.Count && action != ResultsAction.Close:
                    program = args[++i];
                    break;
                case "--only" when i + 1 < args.Count && action != ResultsAction.Close:
                    types = [];
                    foreach (var name in args[++i].Split(','))
                    {
                        if (!TryName(name, out ResultType type) || !All.Contains(type))
                        {
                            return null;
                        }

                        types.Add(type);
                    }

                    break;
                default:
                    return null;
            }
        }

        return email is null ? null : new(action, args[1], term, email, types ?? [.. All], program, check);
    }

    // Enum.TryParse alone would accept a number.
    private static bool TryName<T>(string text, out T value) where T : struct, Enum =>
        Enum.TryParse(text, ignoreCase: true, out value)
            && Enum.GetName(value)!.Equals(text, StringComparison.OrdinalIgnoreCase);
}
