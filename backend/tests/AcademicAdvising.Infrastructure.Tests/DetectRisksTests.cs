using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>
/// The check on the demo college. DEMO-003 has a first warning and DEMO-004 a second one, each with failed courses.
/// </summary>
public abstract class RiskRunTest(SqlServerFixture fixture) : FollowUpTest(fixture)
{
    private static readonly string Data = Path.Combine(AppContext.BaseDirectory, "data");

    protected async Task LoadDemoAsync(bool publish = true)
    {
        var passwords = Path.GetTempFileName();
        File.Delete(passwords);
        await using (var scope = Scope())
        {
            var report = await scope.ServiceProvider.GetRequiredService<DataImporter>().ImportAsync(new(
                [Path.Combine(Data, "level1"), Path.Combine(Data, "demo")], "admin@demo.example.edu",
                PasswordsFile: passwords), Token);
            File.Delete(passwords);
            Assert.True(report.Saved);
        }

        if (publish)
        {
            await PublishAsync(ResultType.Final, ResultType.CumulativeGpa);
        }
    }

    /// <summary>Publishes the closed semesters.</summary>
    protected Task PublishAsync(params ResultType[] types) => ChangeAsync(async db =>
    {
        var admin = await db.Users.Select(u => u.UserId).FirstAsync(Token);
        foreach (var semester in await db.Semesters.Where(s => s.Status == SemesterStatus.Closed).ToListAsync(Token))
        {
            foreach (var type in types)
            {
                var publication = new GradePublication(semester.SemesterId, type);
                publication.Publish(admin, Clock.Now);
                db.Add(publication);
            }
        }
    });

    protected Task ChangeAsync(Func<AppDbContext, Task> change) => DbAsync(async db =>
    {
        await change(db);
        return await db.SaveChangesAsync(Token);
    });

    protected async Task<RiskRunSummary> DetectAsync()
    {
        var summary = await RunAsync<DetectRisks, RiskRunSummary>(new(RunTrigger.Manual));
        Clock.Now = Clock.Now.AddHours(1);
        return summary;
    }

    protected Task<List<AcademicRisk>> RisksAsync(string code) => DbAsync(db => db.AcademicRisks.AsNoTracking()
        .Where(r => r.Student.StudentNumber == code).OrderBy(r => r.RiskId).ToListAsync(Token));

    protected async Task<AcademicRisk> RiskAsync(string code, RiskType type) =>
        (await RisksAsync(code)).Single(r => r.RiskType == type);

    /// <summary>Adds the figures of the running semester, as closing it would.</summary>
    protected Task CloseTermAsync(string code, decimal cgpa, StandingCode standing) => ChangeAsync(async db =>
    {
        var student = await db.Students.SingleAsync(s => s.StudentNumber == code, Token);
        var semester = await db.Semesters.SingleAsync(s => s.Status == SemesterStatus.InProgress, Token);
        db.Add(new StudentSemesterSummary(
            student.StudentId, semester.SemesterId, new(cgpa, cgpa, 15, 6, 45, 20, 1, standing), Clock.Now));
        foreach (var type in new[] { ResultType.CumulativeGpa })
        {
            var publication = new GradePublication(semester.SemesterId, type);
            publication.Publish(student.UserId, Clock.Now);
            db.Add(publication);
        }
    });

    protected Task WarnAsync(string code, byte number, WarningReason reason) => ChangeAsync(async db =>
    {
        var student = await db.Students.SingleAsync(s => s.StudentNumber == code, Token);
        var semester = await db.Semesters.SingleAsync(s => s.Status == SemesterStatus.InProgress, Token);
        db.Add(new AcademicWarning(student.StudentId, semester.SemesterId, number, reason, 0.9m, Clock.Now));
    });
}

[Trait("Task", "T10.1")]
public sealed class DetectRisksTests(SqlServerFixture fixture) : RiskRunTest(fixture)
{
    [Fact]
    public async Task The_students_in_trouble_are_found_and_the_others_are_not()
    {
        await LoadDemoAsync();

        var summary = await DetectAsync();

        Assert.Equal(7, summary.StudentsEvaluated);
        Assert.Empty(await RisksAsync("DEMO-001"));
        Assert.Empty(await RisksAsync("DEMO-005"));
        Assert.Equal((RiskSeverity.Medium, RiskStatus.New),
            await RiskAsync("DEMO-003", RiskType.LowCgpa) is var first ? (first.Severity, first.Status) : default);
        Assert.Equal(RiskSeverity.High, (await RiskAsync("DEMO-004", RiskType.LowCgpa)).Severity);
        Assert.Equal(RiskSeverity.Medium, (await RiskAsync("DEMO-004", RiskType.BehindPlan)).Severity);
        var run = await DbAsync(db => db.RiskDetectionRuns.SingleAsync(Token));
        Assert.Equal((7, summary.RisksCreated, 0, true),
            (run.StudentsEvaluated, run.RisksCreated, run.RisksResolved, run.FinishedAt is not null));
    }

    [Fact]
    public async Task Results_that_are_not_published_give_no_risk()
    {
        await LoadDemoAsync(publish: false);
        await WarnAsync("DEMO-003", 2, WarningReason.LowCgpa);

        Assert.Equal(0, (await DetectAsync()).RisksCreated);

        await PublishAsync(ResultType.CumulativeGpa);
        Assert.NotEqual(0, (await DetectAsync()).RisksCreated);

        // The first warning is from last year. The second belongs to the running semester, whose CGPA is still hidden.
        Assert.Equal(1, (await RiskAsync("DEMO-003", RiskType.WarningStatus)).MetricValue);
    }

    [Fact]
    public async Task The_publication_of_one_program_wins_over_the_general_one()
    {
        await LoadDemoAsync();
        await ChangeAsync(async db =>
        {
            (await db.Students.SingleAsync(s => s.StudentNumber == "DEMO-003", Token)).AssignProgram(1);
            foreach (var id in await db.Semesters.Select(s => s.SemesterId).ToListAsync(Token))
            {
                db.Add(new GradePublication(id, ResultType.CumulativeGpa, programId: 1));
            }
        });

        await DetectAsync();

        Assert.DoesNotContain(await RisksAsync("DEMO-003"), r => r.RiskType == RiskType.LowCgpa);
        Assert.Contains(await RisksAsync("DEMO-004"), r => r.RiskType == RiskType.LowCgpa);
    }

    [Fact]
    public async Task A_warning_that_a_person_issued_is_a_risk_at_once()
    {
        await LoadDemoAsync();
        await WarnAsync("DEMO-001", 1, WarningReason.Other);

        await DetectAsync();

        Assert.Equal(RiskType.WarningStatus, Assert.Single(await RisksAsync("DEMO-001")).RiskType);
    }

    [Fact]
    public async Task A_course_of_this_term_with_a_missing_prerequisite_is_found_until_that_is_registered()
    {
        await LoadDemoAsync();

        // ر 103 is in the first term of the plan of DEMO-005. Make that plan ask for ف 106 or ف 102, which the
        // student never took. An active plan cannot change, so the rows go in directly.
        var (course, needed, other) = await DbAsync(async db => (
            await db.Courses.SingleAsync(c => c.CourseCode == "ر 103", Token),
            await db.Courses.SingleAsync(c => c.CourseCode == "ف 106", Token),
            await db.Courses.SingleAsync(c => c.CourseCode == "ف 102", Token)));
        await ChangeAsync(async db =>
        {
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO StudyPlanCoursePrerequisites (StudyPlanId, CourseId, GroupNo, PrerequisiteCourseId)
                SELECT p.StudyPlanId, {course.CourseId}, 1, needed.CourseId
                FROM StudentStudyPlans p
                JOIN Students s ON s.StudentId = p.StudentId AND s.StudentNumber = 'DEMO-005'
                CROSS JOIN Courses needed
                WHERE needed.CourseId IN ({needed.CourseId}, {other.CourseId})
                """, Token);
            var enrollment = await db.Enrollments.SingleAsync(
                e => e.Student.StudentNumber == "DEMO-005" && e.CourseId == course.CourseId, Token);
            enrollment.Drop();
        });

        await DetectAsync();
        var risk = Assert.Single(await RisksAsync("DEMO-005"));
        Assert.Equal((RiskType.MissingPrereq, $"{course.CourseId}"), (risk.RiskType, risk.ScopeKey));
        Assert.Contains($"{needed.CourseCode} {needed.TitleAr}", risk.ReasonText);
        Assert.Contains(" أو ", risk.ReasonText);

        await ChangeAsync(async db =>
        {
            var student = await db.Students.SingleAsync(s => s.StudentNumber == "DEMO-005", Token);
            var semester = await db.Semesters.SingleAsync(s => s.Status == SemesterStatus.InProgress, Token);
            var offering = new CourseOffering(needed.CourseId, semester.SemesterId);
            db.Add(offering);
            await db.SaveChangesAsync(Token);
            db.Add(Enrollment.Register(student.StudentId, offering, 3, 1, student.UserId));
        });
        Assert.Equal(1, (await DetectAsync()).RisksResolved);
        Assert.Equal(RiskStatus.Resolved, Assert.Single(await RisksAsync("DEMO-005")).Status);
    }

    [Fact]
    public async Task A_student_who_is_no_longer_active_is_not_checked()
    {
        await LoadDemoAsync();
        await ChangeAsync(async db =>
            (await db.Students.SingleAsync(s => s.StudentNumber == "DEMO-003", Token)).Graduate(new(2026, 9, 1)));

        Assert.Equal(6, (await DetectAsync()).StudentsEvaluated);
        Assert.Empty(await RisksAsync("DEMO-003"));
    }

    [Fact]
    public async Task Two_checks_never_run_at_the_same_time()
    {
        await using var scope = Scope();
        await using var held = await scope.ServiceProvider.GetRequiredService<IJobLock>()
            .TryAcquireAsync("risk-detection", Token);

        Assert.Equal((ErrorType.Conflict, "RISK_RUN_IN_PROGRESS"), await ErrorAsync());
    }

    [Fact]
    public async Task Without_a_semester_there_is_nothing_to_check() =>
        Assert.Equal((ErrorType.NotFound, "NOT_FOUND"), await ErrorAsync());

    private async Task<(ErrorType, string)> ErrorAsync()
    {
        await using var scope = Scope();
        var error = (await scope.ServiceProvider.GetRequiredService<ICommandHandler<DetectRisks, RiskRunSummary>>()
            .HandleAsync(new(RunTrigger.Manual), Token)).Error!;
        return (error.Type, error.Code);
    }
}

[Trait("Task", "T10.2")]
public sealed class DailyDetectionTests(SqlServerFixture fixture) : RiskRunTest(fixture)
{
    private async Task<int> RunsAfterAsync(int day, int hour)
    {
        Clock.Now = new(2026, 10, day, hour, 0, 0, DateTimeKind.Utc);
        await RunAsync<DetectRisksDaily, Done>(new(new TimeOnly(2, 0)));
        return await DbAsync(db => db.RiskDetectionRuns.CountAsync(Token));
    }

    [Fact]
    public async Task The_check_runs_once_a_day_and_catches_up_after_a_stop()
    {
        await LoadDemoAsync();

        Assert.Equal(1, await RunsAfterAsync(day: 5, hour: 2));
        Assert.Equal(1, await RunsAfterAsync(day: 5, hour: 23));
        Assert.Equal(1, await RunsAfterAsync(day: 6, hour: 1));
        Assert.Equal(2, await RunsAfterAsync(day: 6, hour: 9));
        Assert.Equal(3, await RunsAfterAsync(day: 8, hour: 1));
    }

    [Fact]
    public async Task Another_kind_of_check_does_not_replace_the_daily_one()
    {
        await LoadDemoAsync();
        Clock.Now = new(2026, 10, 5, 3, 0, 0, DateTimeKind.Utc);
        await DetectAsync();

        Assert.Equal(2, await RunsAfterAsync(day: 5, hour: 5));
    }

    [Fact]
    public async Task An_empty_college_is_not_an_error() => Assert.Equal(0, await RunsAfterAsync(day: 5, hour: 5));
}

[Trait("Task", "T10.3")]
public sealed class RiskNotificationTests(SqlServerFixture fixture) : RiskRunTest(fixture)
{
    [Fact]
    public async Task The_student_and_the_current_advisor_are_told_without_the_student_code()
    {
        await LoadDemoAsync();

        await DetectAsync();

        var risk = await RiskAsync("DEMO-003", RiskType.LowCgpa);
        var student = await DbAsync(db => db.Students.Include(s => s.User).SingleAsync(s => s.StudentId == risk.StudentId, Token));
        var advisor = await DbAsync(db => db.AdvisorAssignments
            .Where(a => a.StudentId == risk.StudentId && a.EffectiveTo == null).Select(a => a.Advisor.UserId).SingleAsync(Token));
        var rows = (await NotificationsAsync()).Where(n => n.RiskId == risk.RiskId).ToList();
        Assert.Equal([student.UserId, student.UserId, advisor, advisor], rows.Select(n => n.UserId));
        Assert.All(rows, n => Assert.Equal(("RISK_NEW", NotificationCategory.Risk), (n.Type, n.Category)));
        Assert.StartsWith(risk.ReasonText, rows[0].Body);
        Assert.Contains(student.User.FullNameAr, rows[2].Title);
        Assert.Equal(("Student", student.StudentId), (rows[2].RelatedEntity, rows[2].RelatedEntityId));
        Assert.DoesNotContain(await NotificationsAsync(), n => $"{n.Title}{n.Body}{n.DedupKey}".Contains("DEMO-"));
    }

    [Fact]
    public async Task A_worse_risk_is_news_and_a_risk_that_ends_is_not()
    {
        await LoadDemoAsync();
        await DetectAsync();
        var before = (await NotificationsAsync()).Count;

        await CloseTermAsync("DEMO-003", 0.8m, StandingCode.Probation);
        await DetectAsync();

        var risk = await RiskAsync("DEMO-003", RiskType.LowCgpa);
        Assert.Equal((RiskStatus.Escalated, RiskSeverity.High, 0.8m), (risk.Status, risk.Severity, risk.MetricValue));
        var news = (await NotificationsAsync()).Skip(before).Where(n => n.RiskId == risk.RiskId).ToList();
        Assert.Equal(4, news.Count);
        Assert.All(news, n => Assert.Equal("RISK_ESCALATED", n.Type));

        before = (await NotificationsAsync()).Count;
        await ChangeAsync(async db => (await db.StudentSemesterSummaries
                .OrderByDescending(s => s.Semester.StartDate).FirstAsync(s => s.StudentId == risk.StudentId, Token))
            .Recalculate(new(3m, 1.4m, 15, 15, 45, 30, 2, StandingCode.Good), Clock.Now));
        await DetectAsync();

        Assert.Equal(RiskStatus.Resolved, (await RiskAsync("DEMO-003", RiskType.LowCgpa)).Status);
        Assert.Equal(before, (await NotificationsAsync()).Count);
    }
}

/// <summary>The gate of phase T10, and acceptance criterion 10 of the SRS.</summary>
[Trait("Gate", "T10")]
public sealed class PhaseGateT10Tests(SqlServerFixture fixture) : RiskRunTest(fixture)
{
    [Fact]
    public async Task Running_the_check_twice_adds_nothing_new()
    {
        await LoadDemoAsync();
        await WarnAsync("DEMO-001", 1, WarningReason.Other);

        var first = await DetectAsync();
        await RunAsync<SendDueEmails, EmailBatch>(new());
        var (risks, notifications, emails) = (await OpenAsync(), await NotificationsAsync(), Mail.Sent.Count);
        Assert.True(first.RisksCreated > 0);
        Assert.Equal(first.RisksCreated, risks.Count);

        // Every risk reaches the student and the advisor, in the application and by email.
        Assert.Equal((risks.Count * 4, risks.Count * 2), (notifications.Count, emails));

        for (var i = 0; i < 2; i++)
        {
            var again = await DetectAsync();
            await RunAsync<SendDueEmails, EmailBatch>(new());

            Assert.Equal((7, 0, 0), (again.StudentsEvaluated, again.RisksCreated, again.RisksResolved));
            Assert.Equal(risks, await OpenAsync());
            Assert.Equal(notifications.Count, (await NotificationsAsync()).Count);
            Assert.Equal(emails, Mail.Sent.Count);
        }

        Task<List<(long, RiskType, string, RiskSeverity, string)>> OpenAsync() => DbAsync(async db =>
            (await db.AcademicRisks.Where(r => r.Status != RiskStatus.Resolved).OrderBy(r => r.RiskId).ToListAsync(Token))
                .Select(r => (r.RiskId, r.RiskType, r.ScopeKey, r.Severity, r.ReasonText)).ToList());
    }
}
