using System.Text.Json;
using System.Text.RegularExpressions;
using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>
/// Loads college data from CSV files. It is all or nothing: one error anywhere saves nothing, so a half-loaded
/// database cannot happen. Loading the same files again changes nothing, and a row that is missing from a file
/// is never deleted.
/// </summary>
public sealed partial class DataImporter(
    AppDbContext db, IPasswordHasher hasher, TimeProvider clock,
    ICommandHandler<RecalculateStudentSummaries, RecalculatedSummaries> recalculate)
{
    // In the order in which they depend on each other.
    private readonly IImportStep[] _steps =
    [
        new SemesterStep(),
        new CourseStep(),
        new PrerequisiteStep(),
        new StudyPlanStep(),
        new StaffStep(hasher),
        new StudentStep(hasher),
        new AdvisorAssignmentStep(),
        new OfferingStep(),
        new RegistrationPeriodStep(),
        new AcademicRecordStep(),
    ];

    public async Task<ImportReport> ImportAsync(ImportOptions options, CancellationToken cancellationToken = default)
    {
        var session = new ImportSession(db, options, clock.GetUtcNow().UtcDateTime);
        if (CheckOptions(options) is { } problem)
        {
            session.Errors.Add(problem);
            return Report(session, saved: false, recalculated: 0);
        }

        var rows = _steps.SelectMany(s => s.Files).ToDictionary(f => f.Name, f => f.Read(options.Folders, session.Errors));
        var actions = _steps.Select(step => step.Prepare(session, rows)).ToList();
        if (session.Errors.Count > 0)
        {
            return Report(session, saved: false, recalculated: 0);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var (step, action) in _steps.Zip(actions))
        {
            await RunAsync(session, step, action, cancellationToken);
            if (session.Errors.Count > 0)
            {
                // The next files would only report the consequences of these errors.
                return Report(session, saved: false, recalculated: 0);
            }
        }

        var recalculated = await RecalculateAsync(session, cancellationToken);
        if (session.Errors.Count > 0 || options.CheckOnly)
        {
            return Report(session, saved: false, recalculated);
        }

        await AuditAsync(session, cancellationToken);
        if (session.TemporaryPasswords.Count > 0 && !await WritePasswordsAsync(session, options, cancellationToken))
        {
            return Report(session, saved: false, recalculated);
        }

        await transaction.CommitAsync(cancellationToken);
        return Report(session, saved: true, recalculated);
    }

    private static ImportReport Report(ImportSession session, bool saved, int recalculated) =>
        new(saved, [.. session.Files], session.Errors, recalculated);

    private ImportError? CheckOptions(ImportOptions options)
    {
        if (options.Folders.FirstOrDefault(f => !Directory.Exists(f)) is { } missing)
        {
            return new(missing, null, "The folder does not exist.");
        }

        var known = _steps.SelectMany(s => s.Files).Select(f => f.Name).ToHashSet();
        var files = options.Folders.SelectMany(f => Directory.EnumerateFiles(f, "*.csv")).ToList();
        if (files.Count == 0)
        {
            return new(string.Join(", ", options.Folders), null, "There are no CSV files.");
        }

        // A misspelled name would otherwise be skipped in silence.
        return files.Select(f => Path.GetFileName(f)).FirstOrDefault(name => !known.Contains(name)) is { } unknown
            ? new(unknown, null, $"Unknown file. The names are: {string.Join(", ", known)}.")
            : null;
    }

    private static async Task RunAsync(
        ImportSession session, IImportStep step, Func<CancellationToken, Task> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            // SQL Server's own message repeats the refused values, which can be a national id.
            var constraint = ConstraintName().Match(exception.InnerException?.Message ?? "").Value;
            session.Errors.Add(new(step.Files[0].Name, null, $"The database refused the rows. {constraint}".Trim()));
        }
    }

    private async Task<int> RecalculateAsync(ImportSession session, CancellationToken cancellationToken)
    {
        var closed = await db.Enrollments.Where(e => session.ClosedSemesters.Contains(e.SemesterId))
            .Select(e => new { e.StudentId, e.Status }).ToListAsync(cancellationToken);
        var unfinished = closed.Count(e => e.Status == EnrollmentStatus.Registered);
        if (unfinished > 0)
        {
            session.Errors.Add(new("semesters.csv", null,
                $"A semester cannot close while {unfinished} registrations in it have no result."));
            return 0;
        }

        var students = session.StudentsToRecalculate.Union(closed.Select(e => e.StudentId)).ToList();
        foreach (var studentId in students)
        {
            var result = await recalculate.HandleAsync(new(studentId), cancellationToken);
            if (!result.IsSuccess)
            {
                throw new InvalidOperationException($"Recalculating a student failed with {result.Error!.Code}.");
            }
        }

        return students.Count;
    }

    private async Task AuditAsync(ImportSession session, CancellationToken cancellationToken)
    {
        var admin = await session.FindAdminAsync(cancellationToken);
        var correlationId = Guid.NewGuid();
        foreach (var file in session.Files.Where(f => f.Added + f.Updated > 0))
        {
            db.Add(new AuditLog(
                admin?.UserId, "IMPORT", "ImportFile", file.File, AuditCategory.Admin, session.Now,
                correlationId: correlationId, newValues: JsonSerializer.Serialize(new { file.Added, file.Updated })));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Written before the commit: an account whose password nobody knows would be useless.</summary>
    private static async Task<bool> WritePasswordsAsync(
        ImportSession session, ImportOptions options, CancellationToken cancellationToken)
    {
        if (options.PasswordsFile is null)
        {
            session.Errors.Add(new("staff.csv", null,
                "There are new accounts. Name a file for their temporary passwords."));
            return false;
        }

        if (File.Exists(options.PasswordsFile))
        {
            session.Errors.Add(new(options.PasswordsFile, null, "The file exists. Name a new one."));
            return false;
        }

        await File.WriteAllLinesAsync(
            options.PasswordsFile,
            ["Email,TemporaryPassword", .. session.TemporaryPasswords.Select(p => $"{p.Email},{p.Password}")],
            cancellationToken);
        return true;
    }

    [GeneratedRegex(@"\b(UQ|IX|CK|FK|PK)_\w+")]
    private static partial Regex ConstraintName();
}
