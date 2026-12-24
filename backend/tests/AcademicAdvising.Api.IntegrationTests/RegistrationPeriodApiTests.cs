using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The Admin opens the registration again for the students who came late.</summary>
[Trait("Task", "T08.5")]
public sealed class RegistrationPeriodApiTests(SqlServerFixture sql) : RegistrationApiTest(sql)
{
    private const string Reopen = "registration-periods/reopen";
    private const string Reason = "طلاب تأخروا في التسجيل بعذر";

    private object Body(double days = 3, string? reason = Reason) =>
        new { semesterId = SemesterId, closesAt = UtcNow.AddDays(days), reason };

    private async Task<Session> AdminAsync() => await SessionAsync(LoginAsync(await StaffAsync(RoleName.Admin)));

    private static string Close(JsonElement period) =>
        $"registration-periods/{period.GetProperty("periodId").GetInt32()}/close";

    [Fact]
    public async Task A_late_student_registers_after_the_admin_opens_the_registration_again()
    {
        await PrepareAsync();
        var (_, late) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());
        await RefusedAsync(
            HttpMethod.Post, "registration-requests", late, 422, "RULE_VIOLATION", new { semesterId = SemesterId });

        var period = await OkAsync(HttpMethod.Post, Reopen, await AdminAsync(), Body());
        var draft = await OkAsync(
            HttpMethod.Post, "registration-requests", late, new { semesterId = SemesterId });
        var path = $"registration-requests/{draft.GetProperty("requestId").GetInt32()}";
        draft = await OkAsync(HttpMethod.Put, $"{path}/items", late,
            new { courseIds = Scenario.FifteenHours, rowVersion = draft.GetProperty("rowVersion").GetString() });
        var confirmed = await OkAsync(HttpMethod.Post, $"{path}/confirm", late,
            new { rowVersion = draft.GetProperty("rowVersion").GetString() });

        Assert.Equal("Late", period.GetProperty("periodType").GetString());
        Assert.Equal("Confirmed", confirmed.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Opening_and_closing_are_audited_with_the_admin_and_the_reason()
    {
        await PrepareAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());
        var staff = await StaffAsync(RoleName.Admin);
        var admin = await SessionAsync(LoginAsync(staff));

        var period = await OkAsync(HttpMethod.Post, Reopen, admin, Body());
        var response = await SendAsync(HttpMethod.Post, Close(period), admin.AccessToken);

        Assert.Equal(204, (int)response.StatusCode);
        var id = $"{period.GetProperty("periodId").GetInt32()}";
        Assert.Equal([("REGISTRATION_REOPENED", staff.UserId, Reason), ("REGISTRATION_CLOSED", staff.UserId, null)],
            await DbAsync(async db => (await db.AuditLogs
                .Where(a => a.EntityName == nameof(RegistrationPeriod) && a.EntityId == id)
                .OrderBy(a => a.AuditLogId).ToListAsync(Token))
                .Select(a => (a.Action, a.UserId!.Value, a.Reason)).ToArray()));
    }

    [Fact]
    public async Task A_closed_period_stops_the_students_and_is_not_closed_twice()
    {
        await PrepareAsync();
        var (_, student) = await JoinedStudentAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());
        var admin = await AdminAsync();
        var period = await OkAsync(HttpMethod.Post, Reopen, admin, Body());
        await SendAsync(HttpMethod.Post, Close(period), admin.AccessToken);

        await RefusedAsync(
            HttpMethod.Post, "registration-requests", student, 422, "RULE_VIOLATION", new { semesterId = SemesterId });
        await RefusedAsync(HttpMethod.Post, Close(period), admin, 409, "PERIOD_NOT_OPEN");
        await RefusedAsync(HttpMethod.Post, "registration-periods/999999/close", admin, 404, "NOT_FOUND");
    }

    [Fact]
    public async Task An_open_registration_is_not_opened_again_but_the_add_drop_week_does_not_count()
    {
        await PrepareAsync();
        var admin = await AdminAsync();

        await RefusedAsync(HttpMethod.Post, Reopen, admin, 409, "PERIOD_ALREADY_OPEN", Body());

        await ArrangeAsync(s => s.MoveToPeriodAsync(PeriodType.AddDrop));
        await OkAsync(HttpMethod.Post, Reopen, admin, Body());
    }

    [Fact]
    public async Task Only_an_admin_opens_or_closes()
    {
        await PrepareAsync();
        var (_, student) = await JoinedStudentAsync();
        var close = $"registration-periods/{Scenario.Period.PeriodId}/close";
        foreach (var session in new[]
                 {
                     student, await SessionAsync(LoginAsync((await AdvisorAsync()).User)),
                     await SessionAsync(LoginAsync(await StaffAsync(RoleName.ProgramCoordinator))),
                 })
        {
            await RefusedAsync(HttpMethod.Post, Reopen, session, 403, "FORBIDDEN", Body());
            await RefusedAsync(HttpMethod.Post, close, session, 403, "FORBIDDEN");
        }
    }

    [Fact]
    public async Task The_end_and_the_reason_are_required()
    {
        await PrepareAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());
        var admin = await AdminAsync();
        foreach (var (body, field) in new[]
                 {
                     (Body(reason: " "), "reason"), (Body(days: -1), "closesAt"),
                     (new { semesterId = SemesterId, reason = Reason }, "closesAt"),
                 })
        {
            var problem = await RefusedAsync(HttpMethod.Post, Reopen, admin, 400, "INVALID_REQUEST", body);
            Assert.Equal(field, problem.GetProperty("errors")[0].GetProperty("field").GetString());
        }
    }

    [Fact]
    public async Task The_registration_ends_before_the_semester_and_a_closed_semester_stays_closed()
    {
        await PrepareAsync();
        await ArrangeAsync(s => s.ClosePeriodAsync());
        var admin = await AdminAsync();

        await RefusedAsync(HttpMethod.Post, Reopen, admin, 409, "AFTER_SEMESTER_END", Body(days: 150));
        await RefusedAsync(HttpMethod.Post, Reopen, admin, 404, "NOT_FOUND",
            new { semesterId = 999999, closesAt = UtcNow.AddDays(3), reason = Reason });

        await DbAsync(async db =>
        {
            var semester = await db.Semesters.SingleAsync(s => s.SemesterId == SemesterId, Token);
            semester.Start();
            semester.Close();
            return await db.SaveChangesAsync(Token);
        });
        await RefusedAsync(HttpMethod.Post, Reopen, admin, 409, "SEMESTER_CLOSED", Body());
    }
}
