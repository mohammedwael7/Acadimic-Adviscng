namespace AcademicAdvising.Infrastructure.DataLoading;

/// <param name="Folders">Folders with the CSV files. A file name can be in more than one of them.</param>
/// <param name="AdminEmail">Who imports. Needed for advisor assignments and results, which record their author.</param>
/// <param name="CheckOnly">Does everything and then undoes it, to show the report first.</param>
/// <param name="PasswordsFile">A new file for the temporary passwords of new staff accounts.</param>
public sealed record ImportOptions(
    IReadOnlyList<string> Folders, string? AdminEmail = null, bool CheckOnly = false, string? PasswordsFile = null);

/// <param name="File">The file name.</param>
/// <param name="Line">The line in the file, or null when the problem is the file itself.</param>
/// <param name="Message">What to fix. It never repeats a national id or a student code.</param>
public sealed record ImportError(string File, int? Line, string Message)
{
    public override string ToString() => Line is null ? $"{File}: {Message}" : $"{File}, line {Line}: {Message}";
}

/// <summary>What happened to the rows of one file.</summary>
public sealed class FileReport(string file)
{
    public string File { get; } = file;
    public int Added { get; internal set; }
    public int Updated { get; internal set; }
    public int Unchanged { get; internal set; }
}

/// <param name="Saved">False after an error and in a check.</param>
/// <param name="Files">The files that were processed, in order.</param>
/// <param name="Errors">Empty when the import can be saved.</param>
/// <param name="Recalculated">The students whose semester summaries were rebuilt.</param>
public sealed record ImportReport(
    bool Saved, IReadOnlyList<FileReport> Files, IReadOnlyList<ImportError> Errors, int Recalculated);
