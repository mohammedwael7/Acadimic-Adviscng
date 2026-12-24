using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T10.1")]
public sealed class FollowUpApiTests(SqlServerFixture sql) : AuthTest(sql)
{
    private DateTime Now => Clock.GetUtcNow().UtcDateTime;

    private async Task<JsonElement[]> ListAsync(string path, string token)
    {
        var response = await SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(200, (int)response.StatusCode);
        return [.. (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).EnumerateArray()];
    }

    private static string Text(JsonElement item, string property) => item.GetProperty(property).ToString();

    private Task AddRisksAsync(Student student) => DbAsync(async db =>
    {
        var run = new RiskDetectionRun(RunTrigger.Manual, student.AdmissionSemesterId, Now);
        var ended = New(RiskType.LowCgpa, RiskSeverity.High);
        ended.Resolve(run, Now);
        db.AddRange(ended, New(RiskType.BehindPlan, RiskSeverity.Medium), New(RiskType.RepeatedFailure, RiskSeverity.High, "44"));
        return await db.SaveChangesAsync(Token);

        AcademicRisk New(RiskType type, RiskSeverity severity, string scope = "") => new(
            student.StudentId, student.AdmissionSemesterId, type, new(severity, "سبب", "خطوة", "CGPA", 0.9m), run, Now, scope);
    });

    [Fact]
    public async Task The_student_and_the_advisor_see_the_same_risks_with_the_worst_first()
    {
        var (student, advisor) = (await StudentAsync(), await AdvisorAsync());
        await AssignAsync(student, advisor);
        await AddRisksAsync(student);
        var own = (await SessionAsync(LoginAsync(student))).AccessToken;
        var staff = (await SessionAsync(LoginAsync(advisor.User))).AccessToken;

        var risks = await ListAsync("risks?studentId=me", own);

        Assert.Equal(["RepeatedFailure", "BehindPlan", "LowCgpa"], risks.Select(r => Text(r, "type")));
        Assert.Equal(("44", "High", "New", "سبب", "خطوة"), (Text(risks[0], "courseId"), Text(risks[0], "severity"),
            Text(risks[0], "status"), Text(risks[0], "reason"), Text(risks[0], "nextStep")));
        Assert.Equal(JsonValueKind.Null, risks[1].GetProperty("courseId").ValueKind);
        Assert.Equal(risks.Select(r => Text(r, "riskId")),
            (await ListAsync($"risks?studentId={student.StudentId}", staff)).Select(r => Text(r, "riskId")));
        Assert.Equal(2, (await ListAsync("risks?studentId=me&isOpen=true", own)).Length);
        Assert.Equal("LowCgpa", Text(Assert.Single(await ListAsync("risks?studentId=me&isOpen=false", own)), "type"));
    }

    [Theory]
    [InlineData("risks")]
    [InlineData("warnings")]
    public async Task Nobody_else_sees_them(string path)
    {
        var (student, stranger, advisor) = (await StudentAsync(), await StudentAsync(), await AdvisorAsync());
        var other = (await SessionAsync(LoginAsync(stranger))).AccessToken;
        var staff = (await SessionAsync(LoginAsync(advisor.User))).AccessToken;

        await RefusedAsync(SendAsync(HttpMethod.Get, $"{path}?studentId={student.StudentId}", other), 404, "NOT_FOUND");
        await RefusedAsync(SendAsync(HttpMethod.Get, $"{path}?studentId={student.StudentId}", staff), 404, "NOT_FOUND");
        await RefusedAsync(SendAsync(HttpMethod.Get, path, other), 400, "INVALID_REQUEST");
    }

    [Fact]
    public async Task A_low_cgpa_warning_is_shown_only_after_the_cgpa_is_published()
    {
        var (student, advisor) = (await StudentAsync(), await AdvisorAsync());
        await AssignAsync(student, advisor);

        // Its own semester, because publishing affects everybody in it.
        var semester = await DbAsync(async db =>
        {
            var added = new Semester("2024/2025", Term.First, new(2024, 9, 21), new(2025, 1, 16));
            db.Add(added);
            await db.SaveChangesAsync(Token);
            db.AddRange(
                new AcademicWarning(student.StudentId, added.SemesterId, 1, WarningReason.LowCgpa, 0.87m, Now),
                new AcademicWarning(student.StudentId, added.SemesterId, 1, WarningReason.Other, 0.87m, Now.AddMinutes(1),
                    advisor.UserId));
            await db.SaveChangesAsync(Token);
            return added;
        });
        var own = (await SessionAsync(LoginAsync(student))).AccessToken;
        var staff = (await SessionAsync(LoginAsync(advisor.User))).AccessToken;

        // The advisor sees published results only, like the student.
        (string Path, string Token)[] readers =
            [("warnings?studentId=me", own), ($"warnings?studentId={student.StudentId}", staff)];
        foreach (var (path, token) in readers)
        {
            var manual = Assert.Single(await ListAsync(path, token));
            Assert.Equal(("Other", "", "False"),
                (Text(manual, "reason"), Text(manual, "cgpaAtIssue"), Text(manual, "issuedBySystem")));
        }

        await DbAsync(async db =>
        {
            var publication = new GradePublication(semester.SemesterId, ResultType.CumulativeGpa);
            publication.Publish(advisor.UserId, Now);
            db.Add(publication);
            return await db.SaveChangesAsync(Token);
        });

        foreach (var (path, token) in readers)
        {
            Assert.Equal([("Other", "0.87"), ("LowCgpa", "0.87")], (await ListAsync(path, token))
                .Select(w => (Text(w, "reason"), Text(w, "cgpaAtIssue"))));
        }
    }
}

[Trait("Task", "T10.2")]
public sealed class BackgroundJobTests(SqlServerFixture sql)
{
    [Fact]
    public async Task The_daily_check_starts_by_itself_when_the_api_runs()
    {
        // Its own database, because the check reads every student.
        await using var services = await sql.CreateApplicationAsync();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var semester = new Semester("2026/2027", Term.First, new(2026, 9, 20), new(2027, 1, 14));
        semester.Start();
        db.Add(semester);
        await db.SaveChangesAsync(Token);
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var host = new ApiHost { Clock = clock }
            .With($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", db.Database.GetConnectionString()!)
            .With("Jobs:Enabled", "true");
        using var client = host.Https();
        Assert.False(await db.RiskDetectionRuns.AnyAsync(Token));

        clock.Advance(TimeSpan.FromMinutes(10));

        for (var i = 0; i < 100 && !await db.RiskDetectionRuns.AnyAsync(r => r.FinishedAt != null, Token); i++)
        {
            await Task.Delay(100, Token);
        }

        Assert.Equal(RunTrigger.Scheduled, (await db.RiskDetectionRuns.SingleAsync(Token)).TriggerType);
        Assert.DoesNotContain(host.Logs, l => l.Level >= Serilog.Events.LogEventLevel.Error);
    }
}
