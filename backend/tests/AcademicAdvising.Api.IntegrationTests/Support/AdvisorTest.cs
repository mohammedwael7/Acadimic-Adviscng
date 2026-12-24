using System.Text.Json;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests.Support;

/// <summary>A signed-in advisor. Each test has its own, so it sees nothing of the other tests.</summary>
public abstract class AdvisorTest(SqlServerFixture sql) : RecordTest(sql)
{
    protected DateTime UtcNow => Clock.GetUtcNow().UtcDateTime;

    protected async Task<(Advisor Advisor, string Token)> SignedInAdvisorAsync()
    {
        var advisor = await AdvisorAsync();
        return (advisor, (await SessionAsync(LoginAsync(advisor.User))).AccessToken);
    }

    protected async Task<Student> StudentOfAsync(Advisor advisor)
    {
        var student = await StudentAsync();
        await AssignAsync(student, advisor);
        return student;
    }

    protected Task EndAssignmentAsync(Student student) => DbAsync(async db =>
    {
        (await db.AdvisorAssignments.SingleAsync(a => a.StudentId == student.StudentId && a.EffectiveTo == null, Token))
            .End(new DateOnly(2026, 10, 1));
        return await db.SaveChangesAsync(Token);
    });

    protected Task RiskAsync(
        Student student, RiskSeverity severity = RiskSeverity.Medium, RiskType type = RiskType.BehindPlan,
        bool resolved = false) => DbAsync(async db =>
    {
        var run = new RiskDetectionRun(RunTrigger.Manual, student.AdmissionSemesterId, UtcNow);
        var risk = new AcademicRisk(
            student.StudentId, student.AdmissionSemesterId, type, new(severity, "سبب", "خطوة"), run, UtcNow);
        if (resolved)
        {
            risk.Resolve(run, UtcNow);
        }

        db.Add(risk);
        return await db.SaveChangesAsync(Token);
    });

    protected Task<AcademicWarning> WarningAsync(
        Student student, int semesterId, WarningReason reason = WarningReason.Other, byte number = 1) =>
        AddAsync(new AcademicWarning(student.StudentId, semesterId, number, reason, 0.9m, UtcNow));

    protected Task GraduateAsync(Student student) => DbAsync(async db =>
    {
        (await db.Students.SingleAsync(s => s.StudentId == student.StudentId, Token)).Graduate(Today);
        return await db.SaveChangesAsync(Token);
    });

    /// <summary>The official figures of a semester. They stay hidden until the semester is published.</summary>
    protected Task SummaryAsync(Student student, Semester semester, decimal cgpa, StandingCode standing) =>
        AddAsync(new StudentSemesterSummary(
            student.StudentId, semester.SemesterId, new(cgpa, cgpa, 15, 15, 15, 15, 1, standing), UtcNow));

    protected static int[] StudentIds(IEnumerable<JsonElement> items) => [.. items.Select(i => i.Int("studentId"))];
}
