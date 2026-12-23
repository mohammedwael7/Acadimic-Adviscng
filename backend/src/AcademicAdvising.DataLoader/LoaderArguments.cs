using AcademicAdvising.Infrastructure.DataLoading;

namespace AcademicAdvising.DataLoader;

public static class LoaderArguments
{
    public const string Usage = """
        Loads college data from CSV files. One error anywhere saves nothing.

          dotnet run --project src/AcademicAdvising.DataLoader -- <folder> [<folder> ...] [options]

          --check              Show what would happen, and save nothing.
          --as <email>         The administrator who imports. It can be one of the accounts in staff.csv.
          --passwords <file>   A new file for the temporary passwords of new staff accounts.
        """;

    /// <summary>Null when the arguments are not understood.</summary>
    public static ImportOptions? Parse(IReadOnlyList<string> args)
    {
        var folders = new List<string>();
        var options = new ImportOptions(folders);
        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--check":
                    options = options with { CheckOnly = true };
                    break;
                case "--as" when i + 1 < args.Count:
                    options = options with { AdminEmail = args[++i] };
                    break;
                case "--passwords" when i + 1 < args.Count:
                    options = options with { PasswordsFile = args[++i] };
                    break;
                case var folder when !folder.StartsWith('-'):
                    folders.Add(folder);
                    break;
                default:
                    return null;
            }
        }

        return folders.Count > 0 ? options : null;
    }
}
