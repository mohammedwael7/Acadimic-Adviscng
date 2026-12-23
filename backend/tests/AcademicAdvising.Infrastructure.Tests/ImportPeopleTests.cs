using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.3")]
public sealed class ImportPeopleTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private const string Students = "NationalId,StudentCode,FullNameAr,FullNameEn,Email,Gender,Nationality,"
        + "DivisionCode,AdmissionSemester,ProgramCode,ProgramFrom\n";

    private const string Assignments = "StudentCode,AdvisorEmail,From,Reason\n";

    [Fact]
    public async Task A_student_gets_an_account_a_hashed_code_and_the_plan_of_the_division()
    {
        await LoadLevel1AndDemoAsync();

        var student = await ReadAsync(db => db.Students.Include(s => s.User).ThenInclude(u => u.UserRoles)
            .SingleAsync(s => s.StudentNumber == "DEMO-006", Token));
        var plan = await ReadAsync(db => db.StudentStudyPlans.Include(p => p.StudyPlan).ThenInclude(p => p.Division)
            .SingleAsync(p => p.StudentId == student.StudentId, Token));

        Assert.True(Hasher.Verify(student.User.PasswordHash, "DEMO-006"));
        Assert.False(Hasher.Verify(student.User.PasswordHash, "DEMO-005"));
        Assert.Equal((true, false), (student.User.HasRole(RoleName.Student), student.User.MustChangePassword));
        Assert.Equal(("SCI", new DateOnly(2026, 9, 19)), (plan.StudyPlan.Division!.Code, plan.EffectiveFrom));
    }

    [Fact]
    public async Task New_staff_get_a_random_temporary_password_in_the_named_file()
    {
        AssertSaved(await ImportAsync(new([Level1, Demo], Admin, PasswordsFile: PasswordsFile)));

        var lines = (await File.ReadAllLinesAsync(PasswordsFile, Token)).Skip(1).Select(l => l.Split(',')).ToList();
        Assert.Equal(3, lines.Select(l => l[1]).Distinct().Count());
        foreach (var line in lines)
        {
            var user = await ReadAsync(db => db.Users.SingleAsync(u => u.Email == line[0], Token));
            Assert.True(Hasher.Verify(user.PasswordHash, line[1]));
            Assert.True(user.MustChangePassword);
        }
    }

    [Fact]
    public async Task Passwords_are_never_lost_or_overwritten()
    {
        AssertRefused(await ImportAsync(new([Level1, Demo], Admin)),
            "staff.csv: There are new accounts. Name a file for their temporary passwords.");

        await File.WriteAllTextAsync(PasswordsFile, "old", Token);
        AssertRefused(await ImportAsync(new([Level1, Demo], Admin, PasswordsFile: PasswordsFile)),
            $"{PasswordsFile}: The file exists. Name a new one.");
        Assert.Equal(0, await ReadAsync(db => db.Users.CountAsync(Token)));
    }

    [Fact]
    public async Task Loading_again_keeps_a_password_that_was_changed()
    {
        await LoadLevel1AndDemoAsync();
        await ReadAsync(async db =>
        {
            (await db.Users.Include(u => u.UserRoles).SingleAsync(u => u.Email == Admin, Token)).ChangePassword("own");
            return await db.SaveChangesAsync(Token);
        });

        await LoadLevel1AndDemoAsync();

        Assert.Equal("own", (await ReadAsync(db => db.Users.SingleAsync(u => u.Email == Admin, Token))).PasswordHash);
    }

    [Fact]
    [Trait("Task", "T10.4")]
    public async Task The_college_gives_the_emails_so_loading_verifies_them_once()
    {
        await LoadLevel1AndDemoAsync();
        Assert.False(await ReadAsync(db => db.Users.AnyAsync(u => u.EmailVerifiedAt == null, Token)));

        // Accounts that were loaded before this rule are completed, and the others keep their date.
        var old = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await ReadAsync(db => db.Users.ExecuteUpdateAsync(u => u.SetProperty(
            x => x.EmailVerifiedAt, x => x.Email == Admin || x.Email == "student1@demo.example.edu" ? null : old), Token));
        await LoadLevel1AndDemoAsync();

        var users = await ReadAsync(db => db.Users.ToListAsync(Token));
        Assert.All(users, u => Assert.NotNull(u.EmailVerifiedAt));
        Assert.Equal(2, users.Count(u => u.EmailVerifiedAt != old));
    }

    [Fact]
    public async Task Errors_about_students_do_not_repeat_their_personal_data()
    {
        await LoadLevel1AndDemoAsync();
        var folder = Write("students.csv", Students
            + "123,NEW-1,طالب,,new1@test.edu,,,MATH,2026/2027 First,,\n"
            + "29900000000001,OTHER,طالب,,student1@demo.example.edu,Male,مصري,MATH,2025/2026 First,,\n"
            + "29900000000099,DEMO-002,طالب,,new2@test.edu,,,MATH,2026/2027 First,,\n");

        AssertRefused(await LoadAsync(folder),
            "students.csv, line 2: NationalId must be 14 digits.",
            "students.csv, line 3: The student code cannot change.",
            "students.csv, line 4: The student code or the email belongs to another account.");
    }

    [Fact]
    public async Task A_name_is_corrected()
    {
        await LoadLevel1AndDemoAsync();

        var report = await LoadAsync(Write("students.csv", Students
            + "29900000000001,DEMO-001,اسم صحيح,,student1@demo.example.edu,Male,مصري,MATH,2025/2026 First,,\n"));

        AssertSaved(report);
        Assert.Equal(1, report.Files.Single().Updated);
        Assert.Equal("اسم صحيح", (await ReadAsync(db => db.Users.SingleAsync(
            u => u.Email == "student1@demo.example.edu", Token))).FullNameAr);
    }

    [Fact]
    public async Task A_program_without_a_loaded_plan_is_refused()
    {
        await LoadLevel1AndDemoAsync();

        AssertRefused(await LoadAsync(Write("students.csv", Students + "29900000000001,DEMO-001,طالب,,"
                + "student1@demo.example.edu,Male,مصري,MATH,2025/2026 First,س,2026/2027 First\n")),
            "students.csv, line 2: No active plan of program 'س' covers 2026/2027 First.");
    }

    [Fact]
    public async Task Changing_the_advisor_ends_the_old_assignment_and_adds_a_new_one()
    {
        await LoadLevel1AndDemoAsync();

        var report = await LoadAsync(Write("advisor-assignments.csv",
            Assignments + "DEMO-001,advisor.science@demo.example.edu,2026-10-01,نقل\n"));

        AssertSaved(report);
        Assert.Equal((0, 1), (report.Files.Single().Added, report.Files.Single().Updated));
        var history = await ReadAsync(db => db.AdvisorAssignments
            .Where(a => a.Student.StudentNumber == "DEMO-001").OrderBy(a => a.EffectiveFrom)
            .Select(a => new { a.Advisor.User.Email, a.EffectiveTo }).ToListAsync(Token));
        Assert.Equal(
        [
            new { Email = "advisor.math@demo.example.edu", EffectiveTo = (DateOnly?)new DateOnly(2026, 10, 1) },
            new { Email = "advisor.science@demo.example.edu", EffectiveTo = (DateOnly?)null },
        ], history);
    }

    [Fact]
    public async Task An_assignment_needs_a_real_administrator()
    {
        await LoadLevel1AndDemoAsync();
        var folder = Write("advisor-assignments.csv",
            Assignments + "DEMO-001,advisor.science@demo.example.edu,2026-10-01,\n");

        AssertRefused(await ImportAsync(new([folder])),
            "advisor-assignments.csv, line 2: This file records who made the change. Name an administrator's email.");
        AssertRefused(await ImportAsync(new([folder], "advisor.math@demo.example.edu")),
            "advisor-assignments.csv, line 2: advisor.math@demo.example.edu is not an active administrator.");
    }
}
