using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Risk;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The list of the advisor's students (FR-ADV-01, Art. 12).</summary>
[Trait("Task", "T18.2")]
[Trait("Gate", "T18")]
public sealed class AdvisorStudentsTests(SqlServerFixture sql) : AdvisorTest(sql)
{
    private Task<JsonElement> ListAsync(string token, string query = "") => GetAsync($"advisor/students?{query}", token);

    [Fact]
    public async Task The_advisor_sees_current_students_only()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (colleague, _) = await SignedInAdvisorAsync();
        var (mine, former) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await StudentOfAsync(colleague);
        await EndAssignmentAsync(former);

        var page = await ListAsync(token);

        Assert.Equal([mine.StudentId], StudentIds(page.List("items")));
        Assert.Equal(1, page.Int("totalCount"));
    }

    [Fact]
    public async Task A_row_names_the_student_and_never_the_national_id()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        await StreamAsync(student, programId: 2);

        var page = await ListAsync(token);

        var row = Assert.Single(page.List("items"));
        Assert.Equal((student.User.FullNameAr, student.StudentNumber, 1, "Active"),
            (row.Text("fullNameAr"), row.Text("studentNumber"), row.Int("academicLevel"), row.Text("status")));
        Assert.Equal(("MATH", "علوم حاسب"),
            (row.GetProperty("division").Text("code"), row.GetProperty("program").Text("nameAr")));
        Assert.True(row.IsNull("cumulativeGpa"));
        Assert.DoesNotContain(student.NationalId, page.GetRawText());
    }

    [Fact]
    public async Task The_average_and_the_standing_are_the_last_published_ones()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        var (first, second) = (await SemesterAsync(), await SemesterAsync());
        await SummaryAsync(student, first, 3m, StandingCode.Good);
        await SummaryAsync(student, second, 0.9m, StandingCode.Warning);
        await PublishAsync(second, ResultType.Final, ResultType.SemesterGpa);

        Assert.True((await RowAsync()).IsNull("cumulativeGpa"));
        await PublishAsync(first, ResultType.CumulativeGpa);
        Assert.Equal((3m, "Good"), Figures(await RowAsync()));
        await PublishAsync(second, ResultType.CumulativeGpa);
        Assert.Equal((0.9m, "Warning"), Figures(await RowAsync()));

        async Task<JsonElement> RowAsync() => Assert.Single((await ListAsync(token)).List("items"));

        static (decimal, string?) Figures(JsonElement row) =>
            (row.Decimal("cumulativeGpa"), row.GetProperty("standing").Text("code"));
    }

    [Fact]
    public async Task An_open_risk_of_an_active_student_marks_the_student()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (atRisk, recovered, fine, graduate) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor),
            await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await RiskAsync(atRisk, RiskSeverity.High);
        await RiskAsync(recovered, resolved: true);
        await RiskAsync(graduate);
        await GraduateAsync(graduate);

        var marked = Assert.Single((await ListAsync(token, "isAtRisk=true")).List("items"));
        var others = (await ListAsync(token, "isAtRisk=false")).List("items");

        Assert.Equal((atRisk.StudentId, true), (marked.Int("studentId"), marked.GetProperty("isAtRisk").GetBoolean()));
        var risk = Assert.Single(marked.List("risks"));
        Assert.Equal(("BehindPlan", "High", "New", "سبب", "خطوة"), (risk.Text("type"), risk.Text("severity"),
            risk.Text("status"), risk.Text("reason"), risk.Text("nextStep")));
        Assert.Equal(new[] { recovered.StudentId, fine.StudentId, graduate.StudentId }.Order(),
            StudentIds(others).Order());
        Assert.All(others, o => Assert.False(o.GetProperty("isAtRisk").GetBoolean()));
        Assert.All(others, o => Assert.Empty(o.List("risks")));
    }

    [Fact]
    public async Task An_active_warning_marks_the_student_until_it_ends()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (student, graduate) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await WarningAsync(student, student.AdmissionSemesterId);
        var second = await WarningAsync(student, student.AdmissionSemesterId, number: 2);
        await WarningAsync(graduate, graduate.AdmissionSemesterId);
        await GraduateAsync(graduate);

        var row = Assert.Single((await ListAsync(token, "isAtRisk=true")).List("items"));
        Assert.Equal((student.StudentId, 2, true),
            (row.Int("studentId"), row.Int("activeWarning"), row.GetProperty("isAtRisk").GetBoolean()));
        Assert.Empty(row.List("risks"));

        await DbAsync(async db =>
        {
            foreach (var warning in await db.AcademicWarnings.Where(w => w.StudentId == student.StudentId)
                .ToListAsync(Token))
            {
                warning.Resolve(second.SemesterId, UtcNow);
            }

            return await db.SaveChangesAsync(Token);
        });
        Assert.Empty((await ListAsync(token, "isAtRisk=true")).List("items"));
        Assert.All((await ListAsync(token)).List("items"), i => Assert.True(i.IsNull("activeWarning")));
    }

    [Fact]
    public async Task A_low_cgpa_warning_marks_the_student_only_after_the_publication_for_the_own_program()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var student = await StudentOfAsync(advisor);
        await StreamAsync(student, programId: 2);
        var (hidden, shown) = (await SemesterAsync(), await SemesterAsync());
        await WarningAsync(student, hidden.SemesterId, WarningReason.LowCgpa);

        Assert.Equal(0, await MarkedAsync());

        // The row of the student's program says no, so the row for every program does not count.
        await AddAsync(new GradePublication(hidden.SemesterId, ResultType.CumulativeGpa, programId: 2));
        await PublishAsync(hidden, ResultType.CumulativeGpa);
        Assert.Equal(0, await MarkedAsync());

        await WarningAsync(student, shown.SemesterId, WarningReason.LowCgpa, number: 2);
        await PublishAsync(shown, 2, ResultType.CumulativeGpa);
        Assert.Equal(1, await MarkedAsync());

        async Task<int> MarkedAsync() => (await ListAsync(token, "isAtRisk=true")).Int("totalCount");
    }

    [Fact]
    public async Task The_risk_filters_must_all_match_the_same_risk()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (first, second) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await RiskAsync(first, RiskSeverity.High, RiskType.LowCgpa);
        await RiskAsync(first, RiskSeverity.Low, RiskType.BehindPlan);
        await RiskAsync(second, RiskSeverity.High, RiskType.BehindPlan, resolved: true);

        Assert.Equal([first.StudentId], await IdsAsync("riskSeverity=High"));
        Assert.Equal([first.StudentId], await IdsAsync("riskType=BehindPlan"));
        Assert.Empty(await IdsAsync("riskType=BehindPlan&riskSeverity=High"));
        Assert.Equal([second.StudentId], await IdsAsync("riskStatus=Resolved"));

        async Task<int[]> IdsAsync(string query) => StudentIds((await ListAsync(token, query)).List("items"));
    }

    [Fact]
    public async Task Search_level_and_program_narrow_the_list()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        var (first, second) = (await StudentOfAsync(advisor), await StudentOfAsync(advisor));
        await StreamAsync(second, programId: 2);
        await DbAsync(async db =>
        {
            (await db.Students.SingleAsync(s => s.StudentId == second.StudentId, Token)).PromoteToNextLevel();
            return await db.SaveChangesAsync(Token);
        });

        Assert.Equal([first.StudentId], await IdsAsync($"search={first.StudentNumber}"));
        Assert.Equal([second.StudentId], await IdsAsync($"search={Uri.EscapeDataString($" {second.User.FullNameAr} ")}"));
        Assert.Empty(await IdsAsync("search=%25"));
        Assert.Equal([second.StudentId], await IdsAsync("level=2"));
        Assert.Equal([second.StudentId], await IdsAsync("programId=2"));

        // The filter keeps offering every program of the advisor's students, whatever is selected now.
        var page = await ListAsync(token, "level=1");
        Assert.Equal([2], page.List("programs").Select(p => p.Int("id")));

        async Task<int[]> IdsAsync(string query) => StudentIds((await ListAsync(token, query)).List("items"));
    }

    [Fact]
    public async Task Pages_do_not_overlap_and_a_wrong_filter_is_refused()
    {
        var (advisor, token) = await SignedInAdvisorAsync();
        for (var i = 0; i < 3; i++)
        {
            await StudentOfAsync(advisor);
        }

        var (one, two) = (await ListAsync(token, "pageSize=2"), await ListAsync(token, "pageSize=2&page=2"));

        Assert.Equal((2, 1, 3), (one.List("items").Count, two.List("items").Count, two.Int("totalCount")));
        Assert.Equal(3, StudentIds(one.List("items").Concat(two.List("items"))).Distinct().Count());
        foreach (var query in new[] { "page=0", "pageSize=101", "level=5", "riskType=Unknown", "riskSeverity=9" })
        {
            await RefusedAsync(SendAsync(HttpMethod.Get, $"advisor/students?{query}", token), 400, "INVALID_REQUEST");
        }
    }

    [Theory]
    [InlineData("advisor/students")]
    [InlineData("advisor/dashboard")]
    [InlineData("advisor/profile")]
    public async Task Only_an_advisor_opens_the_portal(string path)
    {
        var student = await TokenOfAsync(await StudentAsync());
        var coordinator = (await SessionAsync(LoginAsync(await StaffAsync(RoleName.ProgramCoordinator)))).AccessToken;

        await RefusedAsync(SendAsync(HttpMethod.Get, path, student), 403, "FORBIDDEN");
        await RefusedAsync(SendAsync(HttpMethod.Get, path, coordinator), 403, "FORBIDDEN");
        await RefusedAsync(SendAsync(HttpMethod.Get, path), 401, "UNAUTHENTICATED");
    }
}
