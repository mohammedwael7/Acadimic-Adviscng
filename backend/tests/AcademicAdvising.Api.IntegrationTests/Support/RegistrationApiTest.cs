using System.Text.Json;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests.Support;

/// <summary>
/// The registration endpoints on a real database. Each test has its own semester, and names it in its requests,
/// because other tests have open periods at the same time.
/// </summary>
public abstract class RegistrationApiTest : AuthTest
{
    protected RegistrationApiTest(SqlServerFixture sql)
        : base(sql)
    {
    }

    /// <summary>For a test with a database of its own, where its period is the only open one.</summary>
    protected RegistrationApiTest(string connection)
        : base(connection)
    {
    }

    protected RegistrationScenario Scenario { get; private set; } = null!;

    protected int SemesterId => Scenario.Semester.SemesterId;

    protected DateTime UtcNow => Clock.GetUtcNow().UtcDateTime;

    protected Task PrepareAsync(Term term = Term.First, PeriodType period = PeriodType.Regular) => DbAsync(async db =>
        Scenario = await RegistrationScenario.CreateAsync(db, UtcNow, term, period));

    /// <summary>Runs one step of the scenario on its own connection.</summary>
    protected Task ArrangeAsync(Func<RegistrationScenario, Task> step) => DbAsync(async db =>
    {
        await step(Scenario.On(db));
        return true;
    });

    /// <summary>Publishes the results of a semester for every program.</summary>
    protected Task PublishAsync(Semester semester, Student student) => DbAsync(async db =>
    {
        var publication = new GradePublication(semester.SemesterId, ResultType.Final);
        publication.Publish(student.UserId, UtcNow);
        db.Add(publication);
        return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    });

    protected async Task<(Student Student, Session Session)> JoinedStudentAsync(Advisor? advisor = null)
    {
        var student = await StudentAsync();
        advisor ??= await AdvisorAsync();
        await ArrangeAsync(s => s.JoinAsync(student, advisor));
        return (student, await SessionAsync(LoginAsync(student)));
    }

    protected async Task<JsonElement> OkAsync(
        HttpMethod method, string path, Session session, object? body = null)
    {
        var response = await SendAsync(method, path, session.AccessToken, body);
        var content = await response.Content.ReadAsStringAsync(Token);
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {content}");
        return JsonDocument.Parse(content).RootElement;
    }

    protected Task<JsonElement> RefusedAsync(
        HttpMethod method, string path, Session session, int status, string code, object? body = null) =>
        RefusedAsync(SendAsync(method, path, session.AccessToken, body), status, code);

    /// <summary>The codes of the rules that refuse, from a validation or an error.</summary>
    protected static string[] Fails(JsonElement results) =>
        [.. results.EnumerateArray().Where(r => r.GetProperty("severity").GetString() == "Fail")
            .Select(r => r.GetProperty("ruleCode").GetString()!)];
}
