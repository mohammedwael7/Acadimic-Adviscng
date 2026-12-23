using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The gate of phase T07: one set of routes for the student and the current advisor, and for nobody else.</summary>
[Trait("Gate", "T07")]
public sealed class StudentRecordsGateTests(SqlServerFixture sql) : RecordTest(sql)
{
    public static readonly TheoryData<string> Routes = ["profile", "progress", "study-plan", "transcript", "advisor"];

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Only_the_student_and_the_current_advisor_get_an_answer(string route)
    {
        var (student, other) = (await StudentAsync(), await StudentAsync());
        var (former, current) = (await AdvisorAsync(), await AdvisorAsync());
        var ended = await AssignAsync(student, former);
        await DbAsync(async db =>
        {
            (await db.AdvisorAssignments.SingleAsync(a => a.AssignmentId == ended.AssignmentId, Token)).End(Today);
            return await db.SaveChangesAsync(Token);
        });
        await AssignAsync(student, current);
        await AssignAsync(other, former);
        var path = $"students/{student.StudentId}/{route}";
        var own = await TokenOfAsync(student);

        Assert.Equal((await GetAsync(path, own)).GetRawText(),
            (await GetAsync($"students/me/{route}", own)).GetRawText());
        await GetAsync(path, (await SessionAsync(LoginAsync(current.User))).AccessToken);

        string[] strangers =
        [
            await TokenOfAsync(other),
            (await SessionAsync(LoginAsync(former.User))).AccessToken,
            (await SessionAsync(LoginAsync(await StaffAsync(RoleName.ProgramCoordinator)))).AccessToken,
            (await SessionAsync(LoginAsync(await StaffAsync(RoleName.Admin)))).AccessToken,
        ];
        foreach (var stranger in strangers)
        {
            await RefusedAsync(SendAsync(HttpMethod.Get, path, stranger), 404, "NOT_FOUND");
        }

        await RefusedAsync(SendAsync(HttpMethod.Get, path), 401, "UNAUTHENTICATED");
    }

    [Theory]
    [InlineData("progress")]
    [InlineData("study-plan")]
    [InlineData("transcript")]
    [InlineData("profile")]
    public async Task Recording_and_closing_a_semester_changes_nothing_until_it_is_published(string route)
    {
        var student = await StudentAsync();
        var semester = await SemesterAsync();
        var (passed, failed) = (await CourseAsync(), await CourseAsync());
        await FollowAsync(student, await DivisionPlanAsync(semester, plan =>
        {
            plan.AddRequiredCourse(passed.CourseId, College, passed.CreditHours, 1, 1);
            plan.AddRequiredCourse(failed.CourseId, College, failed.CreditHours, 1, 1);
            plan.SetRequirement(College, 30);
        }));
        await EnrollAsync(student, semester, await CourseAsync());
        var (own, advisor) = (await TokenOfAsync(student), await AdvisorTokenOfAsync(student));
        var path = $"students/{student.StudentId}/{route}";

        await ResultAsync(student, semester, passed);
        await ResultAsync(student, semester, failed, "ر", 0m);
        await CloseAsync(student, semester);
        var (ownHidden, advisorHidden) = (await GetAsync(path, own), await GetAsync(path, advisor));
        await PublishAsync(semester, Everything);
        var (ownShown, advisorShown) = (await GetAsync(path, own), await GetAsync(path, advisor));

        // The advisor sees what the student sees: the documents publish results for everyone at once.
        foreach (var hidden in new[] { ownHidden, advisorHidden }.Select(json => json.GetRawText()))
        {
            Assert.DoesNotContain("\"Passed\"", hidden);
            Assert.DoesNotContain("\"Failed\"", hidden);
            Assert.DoesNotContain("\"Warning\"", hidden);
            Assert.DoesNotContain("1.5", hidden);
        }

        Assert.NotEqual(ownHidden.GetRawText(), ownShown.GetRawText());
        Assert.NotEqual(advisorHidden.GetRawText(), advisorShown.GetRawText());
    }
}
