using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>What the steps of one import share.</summary>
internal sealed class ImportSession(AppDbContext db, ImportOptions options, DateTime now)
{
    private readonly Dictionary<string, FileReport> _files = [];
    private User? _admin;

    public AppDbContext Db => db;

    public DateTime Now => now;

    public DateOnly Today => DateOnly.FromDateTime(now);

    public List<ImportError> Errors { get; } = [];

    public IReadOnlyCollection<FileReport> Files => _files.Values;

    /// <summary>The students whose summaries must be rebuilt at the end.</summary>
    public HashSet<int> StudentsToRecalculate { get; } = [];

    public HashSet<int> ClosedSemesters { get; } = [];

    /// <summary>The new staff accounts with their temporary passwords.</summary>
    public List<(string Email, string Password)> TemporaryPasswords { get; } = [];

    /// <summary>The college itself gives the addresses, so nobody has to confirm them. An earlier date stays.</summary>
    public void TrustEmail(User user)
    {
        if (user.EmailVerifiedAt is null)
        {
            user.VerifyEmail(now);
        }
    }

    public FileReport Report(string file) =>
        _files.TryGetValue(file, out var report) ? report : _files[file] = new(file);

    /// <summary>Null, with an error on the row, when the import names no administrator.</summary>
    public async Task<User?> AdminAsync(CsvRow row, CancellationToken cancellationToken)
    {
        if (options.AdminEmail is null)
        {
            row.Error("This file records who made the change. Name an administrator's email.");
            return null;
        }

        _admin ??= await FindAdminAsync(cancellationToken);
        if (_admin is null)
        {
            row.Error($"{options.AdminEmail} is not an active administrator.");
        }

        return _admin;
    }

    public Task<User?> FindAdminAsync(CancellationToken cancellationToken)
    {
        var email = options.AdminEmail?.Trim().ToLowerInvariant();
        return db.Users.SingleOrDefaultAsync(
            u => u.Email == email && u.IsActive && u.UserRoles.Any(r => r.RoleId == (int)RoleName.Admin),
            cancellationToken);
    }

    public async Task<Dictionary<SemesterKey, Semester>> SemestersAsync(CancellationToken cancellationToken) =>
        (await db.Semesters.ToListAsync(cancellationToken))
        .ToDictionary(s => new SemesterKey(s.AcademicYear, s.Term));

    /// <summary>Runs one row and turns a refusal of the Domain into an error of that row.</summary>
    public static void Try(CsvRow row, Action action)
    {
        try
        {
            action();
        }
        catch (DomainException exception)
        {
            row.Error(exception.Message);
        }
    }

    /// <summary>Counts a row that is already in the database by what EF sees as changed.</summary>
    public void CountExisting(string file, params object[] entities)
    {
        if (entities.Any(e => db.Entry(e).State == EntityState.Modified))
        {
            Report(file).Updated++;
        }
        else
        {
            Report(file).Unchanged++;
        }
    }

    /// <summary>Finds the value, or records that the row names something unknown.</summary>
    public static T? Find<TKey, T>(CsvRow row, IReadOnlyDictionary<TKey, T> values, TKey key, string what)
        where TKey : notnull
        where T : class
    {
        if (values.TryGetValue(key, out var value))
        {
            return value;
        }

        row.Error(what);
        return null;
    }

    /// <summary>The first row of each key. The others are errors, because it is unclear which one is right.</summary>
    public static IEnumerable<T> Unique<T, TKey>(IEnumerable<T> rows, Func<T, TKey> key, Func<T, CsvRow> source)
    {
        foreach (var group in rows.GroupBy(key))
        {
            foreach (var repeated in group.Skip(1))
            {
                source(repeated).Error($"This repeats line {source(group.First()).Line}.");
            }

            yield return group.First();
        }
    }
}

/// <summary>Loads one group of files. The steps run in the order in which they depend on each other.</summary>
internal interface IImportStep
{
    IReadOnlyList<CsvFile> Files { get; }

    /// <summary>
    /// Reads the values first. The returned action saves them, and runs only when every file could be read.
    /// </summary>
    Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows);
}
