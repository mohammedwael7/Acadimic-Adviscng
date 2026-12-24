using AcademicAdvising.Application.AcademicRecords;
using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Results;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using AcademicAdvising.ResultsCommand;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>
/// The demo college at the end of 2026/2027 First. DEMO-003 has a first warning and DEMO-004 a second one from the
/// year before. DEMO-004, 005 and 006 have 15 registrations in the running semester.
/// </summary>
public abstract class SemesterResultsTest(SqlServerFixture fixture) : RiskRunTest(fixture)
{
    protected const string Passed = "ب", Failed = GradeScale.Failed;

    protected static readonly ResultType[] Everything =
        [ResultType.Final, ResultType.SemesterGpa, ResultType.CumulativeGpa];

    protected Task<int> AdminAsync() => DbAsync(db => db.Users.Where(u => u.Email == "admin@demo.example.edu")
        .Select(u => u.UserId).SingleAsync(Token));

    protected Task<int> SemesterAsync(string year = "2026/2027", Term term = Term.First) => DbAsync(db => db.Semesters
        .Where(s => s.AcademicYear == year && s.Term == term).Select(s => s.SemesterId).SingleAsync(Token));

    /// <summary>Gives every open registration of the student the same result.</summary>
    protected Task GradeAsync(string student, string letter) => ChangeAsync(async db =>
    {
        var grade = await db.GradeScales.SingleAsync(g => g.GradeLetter == letter, Token);
        foreach (var enrollment in await db.Enrollments.Where(e => e.Student.StudentNumber == student
            && e.Status == EnrollmentStatus.Registered).ToListAsync(Token))
        {
            enrollment.Complete(grade, letter == Passed ? 3m : 0m, null, null, null, Clock.Now);
        }
    });

    protected async Task GradeEverybodyAsync()
    {
        await GradeAsync("DEMO-004", Failed);
        await GradeAsync("DEMO-005", Failed);
        await GradeAsync("DEMO-006", Passed);
    }

    protected async Task<Result<SemesterClosing>> CloseAsync(bool checkOnly = false, int? semesterId = null)
    {
        await using var scope = Scope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<CloseSemester, SemesterClosing>>()
            .HandleAsync(new(semesterId ?? await SemesterAsync(), checkOnly, await AdminAsync()), Token);
    }

    protected async Task<Result<ResultsPublication>> PublishResultsAsync(
        ResultType[] types, bool publish = true, int? programId = null, bool checkOnly = false, int? semesterId = null)
    {
        await using var scope = Scope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<PublishResults, ResultsPublication>>()
            .HandleAsync(new(semesterId ?? await SemesterAsync(), types, publish, programId, checkOnly,
                await AdminAsync()), Token);
    }

    protected Task<List<string>> WarningsAsync(string student) => DbAsync(async db =>
        (await db.AcademicWarnings.AsNoTracking().Where(w => w.Student.StudentNumber == student)
            .OrderBy(w => w.WarningId).ToListAsync(Token)).ConvertAll(w => $"{w.WarningNumber} {w.Status}"));

    /// <summary>Everything these commands can change, as text.</summary>
    protected Task<List<string>> StateAsync() => DbAsync(async db => (List<string>)
    [
        .. (await db.Semesters.OrderBy(s => s.SemesterId).ToListAsync(Token))
            .Select(s => $"semester {s.SemesterId}: {s.Status} {s.ResultsLocked}"),
        .. (await db.Students.OrderBy(s => s.StudentId).ToListAsync(Token))
            .Select(s => $"student {s.StudentId}: {s.AcademicLevel}"),
        .. (await db.StudentSemesterSummaries.OrderBy(s => s.SummaryId).ToListAsync(Token))
            .Select(s => $"summary {s.SummaryId}: {s.StudentId} {s.SemesterId} {s.CumulativeGpa} {s.StandingCode}"),
        .. (await db.AcademicWarnings.OrderBy(w => w.WarningId).ToListAsync(Token))
            .Select(w => $"warning {w.WarningId}: {w.StudentId} {w.WarningNumber} {w.Status} {w.ResolvedSemesterId}"),
        .. (await db.GradePublications.OrderBy(p => p.PublicationId).ToListAsync(Token))
            .Select(p => $"publication {p.SemesterId}: {p.ResultType} {p.ProgramId} {p.IsPublished} {p.PublishedAt:O}"),
        .. (await db.Notifications.OrderBy(n => n.NotificationId).ToListAsync(Token))
            .Select(n => $"notification {n.UserId}: {n.Type} {n.Channel}"),
    ]);
}

[Trait("Task", "T12.3")]
[Trait("Gate", "T12")]
public sealed class CloseSemesterTests(SqlServerFixture fixture) : SemesterResultsTest(fixture)
{
    [Fact]
    public async Task The_history_that_the_loader_brings_has_its_warnings()
    {
        await LoadDemoAsync(publish: false);

        Assert.Equal(["1 Active"], await WarningsAsync("DEMO-003"));
        Assert.Equal(["1 Active", "2 Active"], await WarningsAsync("DEMO-004"));
        Assert.Empty(await WarningsAsync("DEMO-001"));
        Assert.Empty(await NotificationsAsync());
    }

    [Fact]
    public async Task Closing_locks_the_results_and_gives_figures_and_warnings_that_nobody_sees_yet()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        var semester = await SemesterAsync();

        var closing = (await CloseAsync()).Value;

        Assert.Equal(new SemesterClosing(true, false, 3, 1, 0, 0, 0, 1, true), closing);
        var row = await DbAsync(db => db.Semesters.SingleAsync(s => s.SemesterId == semester, Token));
        Assert.Equal((SemesterStatus.Closed, true), (row.Status, row.ResultsLocked));
        Assert.Equal(3, await DbAsync(db =>
            db.StudentSemesterSummaries.CountAsync(s => s.SemesterId == semester, Token)));
        Assert.Equal(["1 Active"], await WarningsAsync("DEMO-005"));
        Assert.Empty(await WarningsAsync("DEMO-006"));

        // There is no third warning. The flag is for the college council.
        Assert.Equal(["1 Active", "2 Active"], await WarningsAsync("DEMO-004"));

        Assert.False(await DbAsync(db => db.GradePublications.AnyAsync(Token)));
        Assert.Empty(await NotificationsAsync());
        var entry = await DbAsync(db => db.AuditLogs.SingleAsync(a => a.Action == "SEMESTER_CLOSED", Token));
        Assert.Equal((await AdminAsync(), AuditCategory.Grades, $"{semester}"),
            (entry.UserId, entry.ActionCategory, entry.EntityId));
        Assert.Equal(RunTrigger.SemesterClose, (await DbAsync(db => db.RiskDetectionRuns.SingleAsync(Token))).TriggerType);
    }

    [Fact]
    public async Task Closing_again_changes_nothing()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        await CloseAsync();
        var before = await StateAsync();

        var again = (await CloseAsync()).Value;

        Assert.Equal(new SemesterClosing(true, true, 3, 0, 0, 0, 0, 1, true), again);
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task A_corrected_grade_takes_effect_when_the_semester_is_closed_again()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        await CloseAsync();
        await DbAsync(db => db.Enrollments
            .Where(e => e.Student.StudentNumber == "DEMO-005" && e.GradeLetter == Failed)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.GradeLetter, Passed)
                .SetProperty(e => e.GradePoints, 3m), Token));

        Assert.Equal(1, (await CloseAsync()).Value.WarningsCancelled);

        Assert.Equal(["1 Cancelled"], await WarningsAsync("DEMO-005"));
    }

    [Fact]
    public async Task A_semester_with_a_missing_result_or_that_has_not_started_does_not_close()
    {
        await LoadDemoAsync(publish: false);
        await GradeAsync("DEMO-005", Passed);
        var before = await StateAsync();

        var missing = (await CloseAsync()).Error!;

        Assert.Equal("RESULTS_MISSING", missing.Code);
        Assert.Contains("10", missing.Message);
        Assert.Equal("SEMESTER_NOT_STARTED",
            (await CloseAsync(semesterId: await SemesterAsync(term: Term.Second))).Error!.Code);
        Assert.Equal(ErrorType.NotFound, (await CloseAsync(semesterId: -1)).Error!.Type);
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task A_check_shows_the_result_and_saves_nothing()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        var before = await StateAsync();

        var check = (await CloseAsync(checkOnly: true)).Value;

        Assert.Equal((false, 3, 1), (check.Saved, check.Students, check.FirstWarnings));
        Assert.Equal(before, await StateAsync());
        Assert.False(await DbAsync(db => db.AuditLogs.AnyAsync(a => a.Action == "SEMESTER_CLOSED", Token)));
    }

    [Fact]
    public async Task A_failure_in_the_middle_leaves_nothing_behind()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        await ChangeAsync(db => db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER FailLast ON StudentSemesterSummaries AFTER INSERT AS
            IF EXISTS (SELECT 1 FROM inserted i JOIN Students s ON s.StudentId = i.StudentId
                WHERE s.StudentNumber = 'DEMO-006') THROW 50000, 'broken', 1;
            """, Token));
        var before = await StateAsync();

        await Assert.ThrowsAnyAsync<Exception>(() => CloseAsync());

        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task Two_at_once_are_refused()
    {
        await LoadDemoAsync(publish: false);
        await using var scope = Scope();
        await using var held = await scope.ServiceProvider.GetRequiredService<IJobLock>()
            .TryAcquireAsync("semester-results", Token);

        Assert.Equal("RESULTS_JOB_IN_PROGRESS", (await CloseAsync()).Error!.Code);
        Assert.Equal("RESULTS_JOB_IN_PROGRESS", (await PublishResultsAsync(Everything)).Error!.Code);
    }
}

[Trait("Task", "T12.4")]
[Trait("Gate", "T12")]
public sealed class PublishResultsTests(SqlServerFixture fixture) : SemesterResultsTest(fixture)
{
    private async Task CloseTheSemesterAsync()
    {
        await LoadDemoAsync(publish: false);
        await GradeEverybodyAsync();
        Assert.True((await CloseAsync()).IsSuccess);
    }

    [Fact]
    public async Task Publishing_tells_the_students_and_finds_the_risks()
    {
        await CloseTheSemesterAsync();
        Assert.Empty(await RisksAsync("DEMO-005"));

        var publication = (await PublishResultsAsync(Everything)).Value;

        Assert.Equal((true, 3, true), (publication.Saved, publication.StudentsNotified, publication.RisksChecked));
        Assert.Equal(Everything, publication.Changed);
        var told = (await NotificationsAsync()).Where(n => n.Type == "RESULTS_PUBLISHED").ToList();
        Assert.Equal(3, told.Count(n => n.Channel == NotificationChannel.InApp));
        Assert.All(told, n => Assert.Equal((NotificationCategory.Results, "تم نشر نتيجة الفصل الأول 2026/2027"),
            (n.Category, n.Title)));

        // The warning of Art. 22 reaches the student as a risk, once.
        Assert.Single(await RisksAsync("DEMO-005"), r => r.RiskType == RiskType.WarningStatus);
        var audit = await DbAsync(db => db.AuditLogs.Where(a => a.Action == "RESULTS_PUBLISHED").ToListAsync(Token));
        Assert.Equal(3, audit.Count);
        var admin = await AdminAsync();
        Assert.All(audit, a => Assert.Equal((admin, AuditCategory.Publish), (a.UserId, a.ActionCategory)));
    }

    [Fact]
    public async Task Publishing_again_changes_nothing()
    {
        await CloseTheSemesterAsync();
        await PublishResultsAsync(Everything);
        var before = await StateAsync();
        Clock.Now = Clock.Now.AddDays(1);

        var again = (await PublishResultsAsync(Everything)).Value;

        Assert.Empty(again.Changed);
        Assert.Equal(0, again.StudentsNotified);
        Assert.Equal(before, await StateAsync());
    }

    [Fact]
    public async Task An_average_does_not_go_out_before_the_final_results()
    {
        await CloseTheSemesterAsync();
        var before = await StateAsync();

        Assert.Equal("FINAL_NOT_PUBLISHED", (await PublishResultsAsync([ResultType.CumulativeGpa])).Error!.Code);
        Assert.Equal("FINAL_NOT_PUBLISHED", (await PublishResultsAsync([ResultType.SemesterGpa])).Error!.Code);
        Assert.Equal(before, await StateAsync());

        Assert.True((await PublishResultsAsync([ResultType.Final])).IsSuccess);
        Assert.True((await PublishResultsAsync([ResultType.CumulativeGpa])).IsSuccess);
        Assert.Equal("FINAL_NOT_PUBLISHED",
            (await PublishResultsAsync([ResultType.Final], publish: false)).Error!.Code);
    }

    [Fact]
    public async Task Only_a_closed_semester_and_the_results_of_phase_1_can_be_published()
    {
        await LoadDemoAsync(publish: false);

        Assert.Equal("SEMESTER_NOT_CLOSED", (await PublishResultsAsync(Everything)).Error!.Code);
        Assert.Equal(ErrorType.NotFound, (await PublishResultsAsync(Everything, semesterId: -1)).Error!.Type);
        Assert.Equal(ErrorType.Validation, (await PublishResultsAsync([ResultType.Midterm])).Error!.Type);
        Assert.Equal(ErrorType.Validation, (await PublishResultsAsync([])).Error!.Type);
        var old = await SemesterAsync("2025/2026");
        Assert.Equal(ErrorType.NotFound,
            (await PublishResultsAsync(Everything, programId: -1, semesterId: old)).Error!.Type);
    }

    [Fact]
    public async Task Withdrawn_results_take_their_risks_with_them_and_are_not_news_again()
    {
        await CloseTheSemesterAsync();
        await PublishResultsAsync(Everything);

        Assert.Equal(Everything, (await PublishResultsAsync(Everything, publish: false)).Value.Changed);

        Assert.DoesNotContain(await RisksAsync("DEMO-005"), r => r.IsOpen);
        Assert.False(await DbAsync(db => db.GradePublications.AnyAsync(p => p.IsPublished, Token)));
        Assert.Equal(3, await DbAsync(db => db.AuditLogs.CountAsync(a => a.Action == "RESULTS_WITHDRAWN", Token)));
        Assert.Equal(0, (await PublishResultsAsync(Everything)).Value.StudentsNotified);
    }

    [Fact]
    public async Task One_program_can_be_published_or_kept_back_on_its_own()
    {
        await CloseTheSemesterAsync();
        await ChangeAsync(async db =>
            (await db.Students.SingleAsync(s => s.StudentNumber == "DEMO-005", Token)).AssignProgram(1));

        await PublishResultsAsync(Everything, publish: false, programId: 1);

        // The program's own decision wins, so its student hears nothing from the publication for everybody.
        Assert.Equal(2, (await PublishResultsAsync(Everything)).Value.StudentsNotified);
        Assert.Empty(await RisksAsync("DEMO-005"));

        Assert.Equal(1, (await PublishResultsAsync(Everything, programId: 1)).Value.StudentsNotified);
        Assert.NotEmpty(await RisksAsync("DEMO-005"));
    }

    [Fact]
    public async Task A_warning_ends_only_when_the_cgpa_that_ended_it_is_published()
    {
        await LoadDemoAsync();

        // Enough to lift DEMO-004 to 1.0 again.
        await GradeAsync("DEMO-004", Passed);
        await GradeAsync("DEMO-005", Passed);
        await GradeAsync("DEMO-006", Passed);
        await CloseAsync();
        Assert.Equal(["1 Active", "2 Active"], await WarningsAsync("DEMO-004"));

        await PublishResultsAsync(Everything);
        Assert.Equal(["1 Resolved", "2 Resolved"], await WarningsAsync("DEMO-004"));
        Assert.DoesNotContain(await RisksAsync("DEMO-004"), r => r.RiskType == RiskType.WarningStatus && r.IsOpen);

        await PublishResultsAsync(Everything, publish: false);
        Assert.Equal(["1 Active", "2 Active"], await WarningsAsync("DEMO-004"));
    }

    [Fact]
    public async Task A_check_shows_the_result_and_saves_nothing()
    {
        await CloseTheSemesterAsync();
        var before = await StateAsync();

        var check = (await PublishResultsAsync(Everything, checkOnly: true)).Value;

        Assert.Equal((false, 3), (check.Saved, check.StudentsNotified));
        Assert.Equal(Everything, check.Changed);
        Assert.Equal(before, await StateAsync());
    }
}

[Trait("Task", "T12.5")]
[Trait("Gate", "T12")]
public class ResultsArgumentsTests
{
    private const string Admin = "admin@test.edu";

    [Fact]
    public void All_options_are_read()
    {
        var close = ResultsArguments.Parse(["close", "2026/2027", "First", "--as", Admin, "--check"])!;
        Assert.Equal((ResultsAction.Close, "2026/2027", Term.First, Admin, true),
            (close.Action, close.AcademicYear, close.Term, close.AdminEmail, close.CheckOnly));

        var publish = ResultsArguments.Parse(
            ["publish", "2026/2027", "summer", "--program", "س", "--only", "Final,CumulativeGpa", "--as", Admin])!;
        Assert.Equal((ResultsAction.Publish, Term.Summer, "س", false),
            (publish.Action, publish.Term, publish.ProgramCode, publish.CheckOnly));
        Assert.Equal([ResultType.Final, ResultType.CumulativeGpa], publish.Types);
    }

    [Fact]
    public void Without_a_choice_all_three_results_are_meant() => Assert.Equal(
        [ResultType.Final, ResultType.SemesterGpa, ResultType.CumulativeGpa],
        ResultsArguments.Parse(["withdraw", "2026/2027", "Second", "--as", Admin])!.Types);

    [Theory]
    [InlineData]
    [InlineData("close", "2026/2027", "First")]
    [InlineData("close", "2026/2027", "--as", Admin)]
    [InlineData("open", "2026/2027", "First", "--as", Admin)]
    [InlineData("close", "2026/2027", "1", "--as", Admin)]
    [InlineData("close", "2026/2027", "First", "--as", Admin, "--chek")]
    [InlineData("close", "2026/2027", "First", "--as", Admin, "--program", "س")]
    [InlineData("publish", "2026/2027", "First", "--as", Admin, "--only", "Midterm")]
    [InlineData("publish", "2026/2027", "First", "--as", Admin, "--only", "Final,")]
    public void Anything_unclear_shows_the_usage(params string[] args) => Assert.Null(ResultsArguments.Parse(args));
}
