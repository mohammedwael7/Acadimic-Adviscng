using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T04.4")]
public sealed class ImportRecordTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    private const string Records = "StudentCode,CourseCode,Semester,Outcome,Total,FinalTheory,FinalPractical\n";

    private Task<ImportReport> LoadRecordsAsync(string rows) => LoadAsync(Write("academic-records.csv", Records + rows));

    [Fact]
    public async Task A_result_that_breaks_the_history_is_refused()
    {
        await LoadLevel1AndDemoAsync();

        AssertRefused(
            await LoadRecordsAsync("""
                DEMO-001,ر 101,2026/2027 First,Registered,,,
                DEMO-001,ر 101,2025/2026 First,Graded,70,50,
                DEMO-004,ك 101,2025/2026 First,Registered,,,
                DEMO-005,ر 102,2026/2027 Second,Registered,,,
                DEMO-005,ر 105,2025/2026 Second,Absent,,,
                NOBODY,ر 101,2026/2027 First,Registered,,,

                """),
            "academic-records.csv, line 7: Unknown student code.",
            "academic-records.csv, line 3: The course already has a different result. An import does not correct results.",
            "academic-records.csv, line 2: The student has already passed this course.",
            "academic-records.csv, line 4: The course already has a different result. An import does not correct results.",
            "academic-records.csv, line 5: 2026/2027 Second has not started.",
            "academic-records.csv, line 6: 'ر 105' is not offered in 2025/2026 Second. Add it to offerings.csv.");
    }

    [Fact]
    [Trait("Task", "T04.7")]
    public async Task A_registration_takes_the_hours_of_the_students_plan()
    {
        await LoadLevel1AndDemoAsync();
        var changed = await ReadAsync(db => db.StudyPlanCourses
            .Where(c => c.Course.CourseCode == "ف 103")
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.CreditHours, (byte)2), Token));
        Assert.Equal(1, changed);
        await ReadAsync(db => db.Enrollments
            .Where(e => e.Student.StudentNumber == "DEMO-005" && e.Course.CourseCode == "ف 103")
            .ExecuteDeleteAsync(Token));

        AssertSaved(await LoadRecordsAsync("DEMO-005,ف 103,2026/2027 First,Registered,,,\n"));

        Assert.Equal(2, await ReadAsync(db => db.Enrollments
            .Where(e => e.Student.StudentNumber == "DEMO-005" && e.Course.CourseCode == "ف 103")
            .Select(e => (int)e.CreditHoursAtEnrollment).SingleAsync(Token)));
    }

    [Fact]
    public async Task Scores_must_fit_the_outcome_and_the_course()
    {
        await LoadLevel1AndDemoAsync();

        AssertRefused(
            await LoadRecordsAsync("""
                DEMO-005,ر 101,2026/2027 First,Graded,70,,
                DEMO-005,ر 103,2026/2027 First,Absent,70,,

                """),
            "academic-records.csv, line 2: A graded course needs Total and FinalTheory.",
            "academic-records.csv, line 3: A course that is Absent has no scores.");
        AssertRefused(
            await LoadRecordsAsync("""
                DEMO-005,ر 101,2026/2027 First,Graded,70,50,5
                DEMO-005,ف 101,2026/2027 First,Graded,70,40,21
                DEMO-005,ف 103,2026/2027 First,Graded,70,61,

                """),
            "academic-records.csv, line 2: FinalPractical is above its full mark, or the course has no practical.",
            "academic-records.csv, line 3: FinalPractical is above its full mark, or the course has no practical.",
            "academic-records.csv, line 4: finalTheoryScore must be between 0 and 60.");
    }

    [Fact]
    public async Task Results_and_closing_the_semester_arrive_later_and_rebuild_the_figures()
    {
        await LoadLevel1AndDemoAsync();
        const string header = "AcademicYear,Term,StartDate,EndDate,Status\n";
        const string semester = header + "2026/2027,First,2026-09-19,2027-01-14,Closed\n";

        AssertRefused(await LoadAsync(Write("semesters.csv", semester)),
            "semesters.csv: A semester cannot close while 15 registrations in it have no result.");

        Write("semesters.csv", header);

        // DEMO-004 retakes ك 101, ن 101, ج 101, ر 105 and takes ع 1.
        var rows = string.Concat(new[] { "ك 101", "ن 101", "ج 101" }
            .Select(c => $"DEMO-004,{c},2026/2027 First,Graded,80,48,16\n"))
            + "DEMO-004,ر 105,2026/2027 First,Graded,80,56,\nDEMO-004,ع 1,2026/2027 First,Deprived,,,\n"
            + Everyone("DEMO-005", "ر 101", "ر 103", "ف 101", "ف 103", "ك 101")
            + Everyone("DEMO-006", "ك 101", "ن 101", "ح 101", "ج 101", "ر 105");
        var report = await LoadRecordsAsync(rows);
        AssertSaved(report);
        Assert.Equal(15, report.Files.Single(f => f.File == "academic-records.csv").Updated);
        Assert.Equal(StandingCode.Probation, (await LatestAsync()).StandingCode);
        AssertSaved(await LoadAsync(Write("semesters.csv", semester)));

        var summary = await LatestAsync();

        // Term: 4 x 3.0 x 3 h and a 2 h failure = 36 / 14 = 2.57.
        // Cumulative: 9.9 earlier points + 36 = 45.9 over 21 passed hours, 7 failed courses (21 h) and ع 1 (2 h).
        Assert.Equal((2.57m, 1.04m, (short)44, (short)21), (summary.SemesterGpa!.Value, summary.CumulativeGpa!.Value,
            summary.CumulativeAttemptedCredits, summary.CumulativeEarnedCredits));
        Assert.Equal(StandingCode.Good, summary.StandingCode);
        Assert.Equal(2, await ReadAsync(db => db.Enrollments.Where(e => e.Student.StudentNumber == "DEMO-004"
            && e.Course.CourseCode == "ك 101").MaxAsync(e => (int)e.AttemptNo, Token)));

        Task<StudentSemesterSummary> LatestAsync() => ReadAsync(db => db.StudentSemesterSummaries
            .Where(s => s.Student.StudentNumber == "DEMO-004").OrderByDescending(s => s.Semester.StartDate)
            .FirstAsync(Token));
        static string Everyone(string student, params string[] courses) =>
            string.Concat(courses.Select(c => $"{student},{c},2026/2027 First,Absent,,,\n"));
    }
}

/// <summary>Phase gate of T04: everything loads, and loading it twice changes nothing.</summary>
[Trait("Gate", "T04")]
public sealed class ImportGateTests(SqlServerFixture fixture) : ImportTest(fixture)
{
    [Fact]
    public async Task Loading_twice_adds_nothing_the_second_time()
    {
        var first = await LoadAsync(Level1, Demo);
        AssertSaved(first);
        Assert.Equal(231, first.Files.Sum(f => f.Added));
        Assert.Equal(7, first.Recalculated);
        var before = await CountRowsAsync();

        var second = await LoadAsync(Level1, Demo);

        AssertSaved(second);
        Assert.All(second.Files, f => Assert.Equal((f.File, 0, 0), (f.File, f.Added, f.Updated)));
        Assert.Equal(first.Files.Select(f => (f.File, f.Added)), second.Files.Select(f => (f.File, f.Unchanged)));
        Assert.Equal(before, await CountRowsAsync());
    }

    // Worked out by a separate script from the CSV files, with points = (percentage - 50) / 10.
    [Theory]
    [InlineData("DEMO-001", 2, 3.59, 3.69, 34, 34, 2, StandingCode.Good)]
    [InlineData("DEMO-002", 2, 2.86, 3.02, 30, 30, 2, StandingCode.Good)]
    [InlineData("DEMO-003", 2, 0.42, 0.73, 30, 18, 1, StandingCode.Warning)]
    [InlineData("DEMO-004", 2, 0.42, 0.33, 30, 9, 1, StandingCode.Probation)]
    [InlineData("DEMO-007", 3, 2.50, 1.85, 33, 30, 2, StandingCode.Good)]
    public async Task The_demo_students_have_the_figures_worked_out_by_hand(
        string code, int semesters, double gpa, double cgpa, int attempted, int earned, byte level,
        StandingCode standing)
    {
        await LoadLevel1AndDemoAsync();

        var rows = await ReadAsync(db => db.StudentSemesterSummaries.Include(s => s.Student)
            .Where(s => s.Student.StudentNumber == code).OrderBy(s => s.Semester.StartDate).ToListAsync(Token));

        var last = rows[^1];
        Assert.Equal(semesters, rows.Count);
        Assert.Equal(((decimal?)gpa, (decimal?)cgpa), (last.SemesterGpa, last.CumulativeGpa));
        Assert.Equal((attempted, earned), (last.CumulativeAttemptedCredits, last.CumulativeEarnedCredits));
        Assert.Equal((level, standing, level), (last.AcademicLevel, last.StandingCode, last.Student.AcademicLevel));
    }

    [Fact]
    public async Task The_audit_log_names_the_files_and_the_administrator_without_personal_data()
    {
        await LoadLevel1AndDemoAsync();

        var logs = await ReadAsync(db => db.AuditLogs.ToListAsync(Token));

        Assert.Contains(logs, l => l is { Action: "IMPORT", EntityId: "students.csv", NewValues: """{"Added":7,"Updated":0}""" });
        Assert.Single(logs.Select(l => l.CorrelationId).Distinct());
        Assert.All(logs, l => Assert.NotNull(l.UserId));
        Assert.DoesNotContain(logs, l => $"{l.OldValues}{l.NewValues}{l.EntityId}{l.Reason}".Contains("DEMO-"));
    }

    [Fact]
    public async Task Loading_grades_does_not_publish_them()
    {
        await LoadLevel1AndDemoAsync();

        Assert.Equal(0, await ReadAsync(db => db.GradePublications.CountAsync(p => p.IsPublished, Token)));
        Assert.True(await ReadAsync(db => db.Enrollments.AnyAsync(e => e.Status == EnrollmentStatus.Completed, Token)));
    }

    private Task<List<int>> CountRowsAsync() => ReadAsync(async db =>
    {
        var counts = new List<int>();
        foreach (var table in db.Model.GetEntityTypes().Select(t => t.GetTableName()!).Distinct().Order())
        {
            var sql = $"SELECT COUNT(*) AS Value FROM [{table}]";
            counts.Add(await db.Database.SqlQueryRaw<int>(sql).SingleAsync(Token));
        }

        return counts;
    });
}
