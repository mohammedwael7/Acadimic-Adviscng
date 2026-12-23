using System.Security.Cryptography;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Curriculum;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Infrastructure.DataLoading.ImportSession;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <summary>Staff accounts. A new account gets a random temporary password that must be changed at first login.</summary>
internal sealed class StaffStep(IPasswordHasher hasher) : IImportStep
{
    private const int PasswordLength = 14;

    // Without characters that look alike, because people copy these by hand.
    private const string PasswordCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";

    private static readonly CsvFile File = new("staff.csv",
        "Email", "FullNameAr", "FullNameEn", "Role", "DepartmentCode", "AcademicTitle", "OfficeHours",
        "OfficeLocation");

    private sealed record Row(
        CsvRow Csv, string Email, string NameAr, string? NameEn, RoleName Role, string? Department, string? Title,
        string? OfficeHours, string? OfficeLocation);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].ConvertAll(r => new Row(
            r, r.Text("Email").ToLowerInvariant(), r.Text("FullNameAr"), r.Optional("FullNameEn"),
            r.Choice<RoleName>("Role"), r.Optional("DepartmentCode"), r.Optional("AcademicTitle"),
            r.Optional("OfficeHours"), r.Optional("OfficeLocation")));
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        var departments = await session.Db.Departments.ToDictionaryAsync(d => d.Code, cancellationToken);
        var users = await session.Db.Users.Include(u => u.UserRoles)
            .ToDictionaryAsync(u => u.Email, cancellationToken);
        var advisors = await session.Db.Advisors.ToDictionaryAsync(a => a.UserId, cancellationToken);
        foreach (var row in Unique(rows, r => r.Email, r => r.Csv))
        {
            int? departmentId = null;
            if (row.Role == RoleName.AcademicAdvisor)
            {
                if (Find(row.Csv, departments, row.Department ?? "", $"Unknown department '{row.Department}'.") is not
                    { } department)
                {
                    continue;
                }

                departmentId = department.DepartmentId;
            }

            Try(row.Csv, () =>
            {
                if (users.TryGetValue(row.Email, out var user))
                {
                    Update(session, row, user, advisors.GetValueOrDefault(user.UserId), departmentId);
                }
                else
                {
                    Create(session, row, departmentId);
                }
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }

    private void Create(ImportSession session, Row row, int? departmentId)
    {
        var password = RandomNumberGenerator.GetString(PasswordCharacters, PasswordLength);
        var user = User.CreateStaff(
            row.Email, hasher.Hash(password), row.NameAr, row.Role, session.Now, row.NameEn);
        session.TrustEmail(user);
        if (departmentId is { } department)
        {
            var advisor = new Advisor(user, department, row.Title);
            advisor.UpdateOffice(row.OfficeHours, row.OfficeLocation);
            session.Db.Add(advisor);
        }
        else
        {
            session.Db.Add(user);
        }

        session.TemporaryPasswords.Add((row.Email, password));
        session.Report(File.Name).Added++;
    }

    private static void Update(ImportSession session, Row row, User user, Advisor? advisor, int? departmentId)
    {
        if (!user.HasRole(row.Role))
        {
            row.Csv.Error("The account exists with another role. An import does not change roles.");
            return;
        }

        if (advisor is not null && (advisor.DepartmentId, advisor.AcademicTitle) != (departmentId, row.Title))
        {
            row.Csv.Error("An import does not change the department or title of an advisor.");
            return;
        }

        user.CorrectName(row.NameAr, row.NameEn);
        session.TrustEmail(user);
        advisor?.UpdateOffice(row.OfficeHours, row.OfficeLocation);
        session.CountExisting(File.Name, advisor is null ? [user] : [user, advisor]);
    }
}

internal sealed class StudentStep(IPasswordHasher hasher) : IImportStep
{
    private static readonly CsvFile File = new("students.csv",
        "NationalId", "StudentCode", "FullNameAr", "FullNameEn", "Email", "Gender", "Nationality", "DivisionCode",
        "AdmissionSemester", "ProgramCode", "ProgramFrom");

    private sealed record Row(
        CsvRow Csv, string NationalId, string Code, string NameAr, string? NameEn, string Email, Gender? Gender,
        string? Nationality, string Division, SemesterKey Admission, string? Program, SemesterKey? ProgramFrom);

    private sealed record Lookups(
        Dictionary<string, int> Divisions, Dictionary<string, int> Programs,
        Dictionary<SemesterKey, Domain.AcademicCalendar.Semester> Semesters, PlanFinder Plans);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].ConvertAll(r => new Row(
            r, r.Text("NationalId"), r.Text("StudentCode"), r.Text("FullNameAr"), r.Optional("FullNameEn"),
            r.Text("Email").ToLowerInvariant(), r.OptionalChoice<Gender>("Gender"), r.Optional("Nationality"),
            r.Text("DivisionCode"), r.Semester("AdmissionSemester"), r.Optional("ProgramCode"),
            r.Optional("ProgramCode") is null ? null : r.Semester("ProgramFrom")));
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var lookups = new Lookups(
            await session.Db.Divisions.ToDictionaryAsync(d => d.Code, d => d.DivisionId, cancellationToken),
            await session.Db.Programs.ToDictionaryAsync(p => p.Code, p => p.ProgramId, cancellationToken),
            await session.SemestersAsync(cancellationToken),
            await PlanFinder.ReadAsync(session.Db, cancellationToken));
        var students = await session.Db.Students.Include(s => s.User)
            .ToDictionaryAsync(s => s.NationalId, cancellationToken);
        var codes = students.Values.Select(s => s.StudentNumber).ToHashSet();
        var emails = (await session.Db.Users.Select(u => u.Email).ToListAsync(cancellationToken)).ToHashSet();
        var currentPlans = await session.Db.StudentStudyPlans.Where(p => p.EffectiveTo == null)
            .ToDictionaryAsync(p => p.StudentId, cancellationToken);
        var added = new List<(Row Row, Student Student, int PlanId)>();
        var valid = Unique(
            Unique(Unique(rows, r => r.NationalId, r => r.Csv).ToList(), r => r.Code, r => r.Csv).ToList(),
            r => r.Email, r => r.Csv);
        foreach (var row in valid)
        {
            Try(row.Csv, () =>
            {
                if (students.TryGetValue(row.NationalId, out var student))
                {
                    Update(session, lookups, row, student, currentPlans.GetValueOrDefault(student.StudentId));
                }
                else if (codes.Contains(row.Code) || emails.Contains(row.Email))
                {
                    row.Csv.Error("The student code or the email belongs to another account.");
                }
                else if (Create(session, lookups, row) is { } created)
                {
                    added.Add((row, created.Student, created.PlanId));
                }
            });
        }

        await session.Db.SaveChangesAsync(cancellationToken);
        foreach (var (row, student, planId) in added)
        {
            var division = new StudentStudyPlan(
                student.StudentId, planId, lookups.Semesters[row.Admission].StartDate);
            session.Db.Add(division);
            Try(row.Csv, () => AssignProgram(session, lookups, row, student, division));
        }

        await session.Db.SaveChangesAsync(cancellationToken);
    }

    private (Student Student, int PlanId)? Create(ImportSession session, Lookups lookups, Row row)
    {
        var admission = Find(row.Csv, lookups.Semesters, row.Admission, $"Unknown semester '{row.Admission}'.");
        if (!lookups.Divisions.TryGetValue(row.Division, out var divisionId))
        {
            row.Csv.Error($"Unknown division '{row.Division}'.");
            return null;
        }

        if (admission is null)
        {
            return null;
        }

        // Art. 29: the student keeps the version that was in force at the start.
        if (lookups.Plans.ForDivision(divisionId, admission.StartDate) is not { } planId)
        {
            row.Csv.Error($"No active plan of division '{row.Division}' covers {row.Admission}.");
            return null;
        }

        var user = User.CreateStudent(row.Email, hasher.Hash(row.Code), row.NameAr, session.Now, row.NameEn);
        session.TrustEmail(user);
        var student = new Student(
            user, row.NationalId, row.Code, divisionId, admission.SemesterId, row.Gender, row.Nationality);
        session.Db.Add(student);
        session.Report(File.Name).Added++;
        return (student, planId);
    }

    private static void Update(
        ImportSession session, Lookups lookups, Row row, Student student, StudentStudyPlan? currentPlan)
    {
        var admissionId = lookups.Semesters.GetValueOrDefault(row.Admission)?.SemesterId;
        if (student.StudentNumber != row.Code)
        {
            row.Csv.Error("The student code cannot change.");
            return;
        }

        if ((student.User.Email, student.Gender, student.Nationality, student.DivisionId, student.AdmissionSemesterId)
            != (row.Email, row.Gender, row.Nationality, lookups.Divisions.GetValueOrDefault(row.Division),
                admissionId ?? 0))
        {
            row.Csv.Error("The email, gender, nationality, division and admission semester do not change by import.");
            return;
        }

        student.User.CorrectName(row.NameAr, row.NameEn);
        session.TrustEmail(student.User);
        var isStreamed = AssignProgram(session, lookups, row, student, currentPlan);
        session.CountExisting(File.Name, student, student.User);
        if (isStreamed)
        {
            session.StudentsToRecalculate.Add(student.StudentId);
        }
    }

    /// <summary>Moves the student from the division plan to the program plan. True when something changed.</summary>
    private static bool AssignProgram(
        ImportSession session, Lookups lookups, Row row, Student student, StudentStudyPlan? currentPlan)
    {
        if (row.Program is null)
        {
            if (student.ProgramId is not null)
            {
                row.Csv.Error("The student has a program, and the file has none.");
            }

            return false;
        }

        if (!lookups.Programs.TryGetValue(row.Program, out var programId))
        {
            row.Csv.Error($"Unknown program '{row.Program}'.");
            return false;
        }

        if (student.ProgramId == programId)
        {
            return false;
        }

        var from = Find(row.Csv, lookups.Semesters, row.ProgramFrom!.Value, $"Unknown semester '{row.ProgramFrom}'.");
        if (from is null)
        {
            return false;
        }

        if (lookups.Plans.ForProgram(programId, from.StartDate) is not { } planId)
        {
            row.Csv.Error($"No active plan of program '{row.Program}' covers {row.ProgramFrom}.");
            return false;
        }

        student.AssignProgram(programId);
        currentPlan?.End(from.StartDate);
        session.Db.Add(new StudentStudyPlan(student.StudentId, planId, from.StartDate));
        return true;
    }
}

/// <summary>Finds the plan version that was in force on a day.</summary>
internal sealed class PlanFinder
{
    private sealed record Version(int StudyPlanId, int? DivisionId, int? ProgramId, short VersionNo, DateOnly From);

    private readonly List<Version> _versions;

    private PlanFinder(List<Version> versions) => _versions = versions;

    public static async Task<PlanFinder> ReadAsync(AppDbContext db, CancellationToken cancellationToken) => new(
        await (from plan in db.StudyPlans
               join semester in db.Semesters on plan.EffectiveFromSemesterId equals semester.SemesterId
               where plan.Status == StudyPlanStatus.Active
               select new Version(
                   plan.StudyPlanId, plan.DivisionId, plan.ProgramId, plan.VersionNo, semester.StartDate))
            .ToListAsync(cancellationToken));

    public int? ForDivision(int divisionId, DateOnly date) => Latest(v => v.DivisionId == divisionId, date);

    public int? ForProgram(int programId, DateOnly date) => Latest(v => v.ProgramId == programId, date);

    private int? Latest(Func<Version, bool> owner, DateOnly date) => _versions
        .Where(v => owner(v) && v.From <= date).MaxBy(v => (v.From, v.VersionNo))?.StudyPlanId;
}

internal sealed class AdvisorAssignmentStep : IImportStep
{
    private static readonly CsvFile File =
        new("advisor-assignments.csv", "StudentCode", "AdvisorEmail", "From", "Reason");

    private sealed record Row(CsvRow Csv, string Student, string Advisor, DateOnly From, string? Reason);

    public IReadOnlyList<CsvFile> Files => [File];

    public Func<CancellationToken, Task> Prepare(ImportSession session, IReadOnlyDictionary<string, List<CsvRow>> rows)
    {
        var parsed = rows[File.Name].ConvertAll(r => new Row(
            r, r.Text("StudentCode"), r.Text("AdvisorEmail").ToLowerInvariant(), r.Date("From"),
            r.Optional("Reason")));
        return cancellationToken => ApplyAsync(session, parsed, cancellationToken);
    }

    private static async Task ApplyAsync(ImportSession session, List<Row> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0 || await session.AdminAsync(rows[0].Csv, cancellationToken) is not { } admin)
        {
            return;
        }

        var students = await session.Db.Students.ToDictionaryAsync(s => s.StudentNumber, cancellationToken);
        var advisors = await session.Db.Advisors.Where(a => a.IsActive && a.User.IsActive)
            .ToDictionaryAsync(a => a.User.Email, cancellationToken);
        var current = await session.Db.AdvisorAssignments.Where(a => a.EffectiveTo == null)
            .ToDictionaryAsync(a => a.StudentId, cancellationToken);
        var added = new List<AdvisorAssignment>();
        foreach (var row in Unique(rows, r => r.Student, r => r.Csv))
        {
            var student = Find(row.Csv, students, row.Student, "Unknown student code.");
            var advisor = Find(row.Csv, advisors, row.Advisor, $"'{row.Advisor}' is not an active advisor.");
            if (student is null || advisor is null)
            {
                continue;
            }

            Try(row.Csv, () =>
            {
                var assignment = new AdvisorAssignment(
                    student.StudentId, advisor.AdvisorId, row.From, admin.UserId, row.Reason);
                if (!current.TryGetValue(student.StudentId, out var existing))
                {
                    session.Report(File.Name).Added++;
                }
                else if (existing.AdvisorId == advisor.AdvisorId)
                {
                    session.Report(File.Name).Unchanged++;
                    return;
                }
                else
                {
                    existing.End(row.From);
                    session.Report(File.Name).Updated++;
                }

                added.Add(assignment);
            });
        }

        // The old rows end first: the database allows one current advisor for a student.
        await session.Db.SaveChangesAsync(cancellationToken);
        session.Db.AddRange(added);
        await session.Db.SaveChangesAsync(cancellationToken);
    }
}
