using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Notifications;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;
using static AcademicAdvising.Infrastructure.Tests.Support.StreamingWorld;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>A database of its own, because the current round is the same for everybody in a database.</summary>
public sealed class StreamingDatabase(SqlServerFixture sql) : IAsyncLifetime
{
    private int _year = 2024;
    private ServiceProvider _services = null!;

    public string ConnectionString { get; private set; } = "";

    /// <summary>The tests of the class run one after the other, and each one gets the next academic year.</summary>
    public int NextYear() => ++_year;

    public async ValueTask InitializeAsync()
    {
        _services = await sql.CreateApplicationAsync();
        await using var scope = _services.CreateAsyncScope();
        ConnectionString = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!;
    }

    /// <summary>Runs outside a web request, as the command does.</summary>
    public async Task DistributeAsync(int roundId)
    {
        await using var scope = _services.CreateAsyncScope();
        var run = await scope.ServiceProvider.GetRequiredService<ICommandHandler<RunStreaming, StreamingRun>>()
            .HandleAsync(new(roundId), Token);
        Assert.True(run.Value.Saved);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}

[Trait("Gate", "T29")]
public sealed class StreamingTests(StreamingDatabase database)
    : AuthTest(database.ConnectionString), IClassFixture<StreamingDatabase>
{
    private int _roundId;

    /// <summary>Builds the next academic year, which becomes the current round.</summary>
    private Task BuildAsync(Func<StreamingWorld, Task> addStudents, bool closed = true) => DbAsync(async db =>
    {
        var world = await new StreamingWorld(db).BuildAsync(database.NextYear(), closed, Mathematics, Computing);
        _roundId = world.Summer.SemesterId;
        await addStudents(world);
        return 0;
    });

    private Task BuildAsync(bool closed = true) => BuildAsync(_ => Task.CompletedTask, closed);

    private Task<HttpResponseMessage> ChooseAsync(Session session, params int[] programIds) =>
        SendAsync(HttpMethod.Put, "streaming/me/choices", session.AccessToken, new { programIds });

    private async Task<JsonElement> GetAsync(Session session, string path)
    {
        var response = await SendAsync(HttpMethod.Get, path, session.AccessToken);
        Assert.Equal(200, (int)response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    private static List<(int, string?)> Choices(JsonElement page) => [.. page.GetProperty("choices").EnumerateArray()
        .Select(c => (c.GetProperty("programId").GetInt32(), c.GetProperty("outcome").GetString()))];

    private async Task<(Student Student, Session Session)> SignedInAsync()
    {
        var student = await StudentAsync();
        return (student, await SessionAsync(LoginAsync(student)));
    }

    /// <summary>A signed-in student with 8 passed courses in the current round.</summary>
    private async Task<(Student Student, Session Session)> EligibleAsync()
    {
        // The semester has to exist first, because every student has an admission semester.
        var student = await StudentAsync();
        await BuildAsync(world => world.JoinAsync(student, 3m, passed: 8));
        return (student, await SessionAsync(LoginAsync(student)));
    }

    [Fact]
    [Trait("Task", "T29.4")]
    public async Task A_student_orders_the_programs_of_the_division_and_can_change_the_order()
    {
        await BuildAsync(closed: false);
        var (_, session) = await SignedInAsync();

        var empty = await GetAsync(session, "streaming/me");
        Assert.Equal(11, empty.GetProperty("programs").GetArrayLength());
        Assert.Equal(10, empty.GetProperty("maxChoices").GetInt32());
        Assert.Equal(_roundId, empty.GetProperty("openRound").GetProperty("semesterId").GetInt32());
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("result").ValueKind);

        Assert.Equal(204, (int)(await ChooseAsync(session, Mathematics, Computing, Statistics)).StatusCode);
        Assert.Equal(204, (int)(await ChooseAsync(session, Computing, Mathematics)).StatusCode);

        var page = await GetAsync(session, "streaming/me");
        Assert.Equal([(Computing, "Pending"), (Mathematics, "Pending")], Choices(page));
        Assert.Equal("Waiting", page.GetProperty("result").GetString());
    }

    [Fact]
    [Trait("Task", "T29.4")]
    public async Task Choices_outside_the_rules_are_refused_and_the_saved_ones_stay()
    {
        await BuildAsync(closed: false);
        var (_, session) = await SignedInAsync();
        await ChooseAsync(session, Mathematics);

        await RefusedAsync(ChooseAsync(session), 400, "INVALID_REQUEST");
        await RefusedAsync(ChooseAsync(session, Computing, Computing), 400, "INVALID_REQUEST");
        var division = await RefusedAsync(ChooseAsync(session, Computing, Zoology), 422, "RULE_VIOLATION");

        // All 11 programs of the Mathematics division.
        var tooMany = await RefusedAsync(
            ChooseAsync(session, [.. Enumerable.Range(1, 10), 13]), 422, "RULE_VIOLATION");

        Assert.Equal("STREAMING_DIVISION", Rule(division));
        Assert.Equal("MAX_STREAMING_PREFERENCES", Rule(tooMany));
        Assert.Equal([(Mathematics, "Pending")], Choices(await GetAsync(session, "streaming/me")));

        static string? Rule(JsonElement problem) =>
            Assert.Single(problem.GetProperty("errors").EnumerateArray()).GetProperty("ruleCode").GetString();
    }

    [Fact]
    [Trait("Task", "T29.4")]
    public async Task Eligibility_counts_only_results_that_were_published()
    {
        var (student, session) = await EligibleAsync();
        Assert.Equal((0, false), await EligibilityAsync());

        await DbAsync(async db =>
        {
            var publication = new GradePublication(_roundId, ResultType.Final);
            publication.Publish(student.UserId, Clock.GetUtcNow().UtcDateTime);
            db.Add(publication);
            return await db.SaveChangesAsync(Token);
        });

        Assert.Equal((8, true), await EligibilityAsync());

        async Task<(int, bool)> EligibilityAsync()
        {
            var part = (await GetAsync(session, "streaming/me")).GetProperty("eligibility");
            return (part.GetProperty("passedCourses").GetInt32(), part.GetProperty("isEligible").GetBoolean());
        }
    }

    [Fact]
    [Trait("Task", "T29.4")]
    public async Task After_the_distribution_the_student_sees_the_result_and_can_change_nothing()
    {
        var (_, session) = await EligibleAsync();
        var (_, late) = await SignedInAsync();
        await ChooseAsync(session, Computing, Mathematics);

        await database.DistributeAsync(_roundId);

        var page = await GetAsync(session, "streaming/me");
        Assert.Equal("Assigned", page.GetProperty("result").GetString());
        Assert.Equal(Computing, page.GetProperty("assignedProgramId").GetInt32());
        Assert.Equal(JsonValueKind.Null, page.GetProperty("openRound").ValueKind);
        await RefusedAsync(ChooseAsync(session, Mathematics), 409, "ALREADY_STREAMED");
        await RefusedAsync(ChooseAsync(late, Mathematics), 409, "STREAMING_DECIDED");
    }

    [Fact]
    [Trait("Task", "T29.4")]
    public async Task Staff_have_no_streaming_page_of_their_own()
    {
        var session = await SessionAsync(LoginAsync(await StaffAsync()));

        await RefusedAsync(SendAsync(HttpMethod.Get, "streaming/me", session.AccessToken), 404, "NOT_FOUND");
        await RefusedAsync(ChooseAsync(session, Mathematics), 404, "NOT_FOUND");
    }

    [Fact]
    [Trait("Task", "T29.5")]
    public async Task The_advisor_sees_own_open_cases_and_sends_one_notice()
    {
        var (advisor, colleague) = (await AdvisorAsync(), await AdvisorAsync());
        Student[] students = [];
        await BuildAsync(async world =>
        {
            await world.CapacityAsync(Computing, 1);
            await world.CapacityAsync(Statistics, 0);
            students =
            [
                await world.StudentAsync(3m, choices: [Computing]),
                await world.StudentAsync(3m, choices: [Computing]),
                await world.StudentAsync(3m, choices: [Statistics]),
                await world.StudentAsync(3m, choices: [Mathematics]),
                await world.StudentAsync(3m, passed: 2, Mathematics),
            ];
        });
        await AssignAsync(students[0], advisor);
        await AssignAsync(students[1], colleague);
        foreach (var student in students[2..])
        {
            await AssignAsync(student, advisor);
        }

        var session = await SessionAsync(LoginAsync(advisor.User));
        Assert.Empty((await GetAsync(session, "advisor/streaming-cases")).EnumerateArray());
        await database.DistributeAsync(_roundId);

        Assert.Equal(
            [(students[0].StudentId, "Tied", "علوم حاسب", false), (students[2].StudentId, "Exhausted", null, false)],
            await CasesAsync());

        Assert.Equal(204, (int)(await NotifyAsync(students[0])).StatusCode);
        var again = await Task.WhenAll(NotifyAsync(students[0]), NotifyAsync(students[0]));
        Assert.All(again, a => Assert.Equal(204, (int)a.StatusCode));
        await RefusedAsync(NotifyAsync(students[1]), 404, "NOT_FOUND");
        await RefusedAsync(NotifyAsync(students[3]), 404, "NOT_FOUND");

        Assert.Equal([true, false], (await CasesAsync()).Select(c => c.Notified));
        var sent = await DbAsync(db => db.Notifications.Where(n => n.Category == NotificationCategory.Streaming)
            .OrderBy(n => n.Channel).ToListAsync(Token));
        Assert.Equal([(students[0].UserId, NotificationChannel.Email), (students[0].UserId, NotificationChannel.InApp)],
            sent.Select(n => (n.UserId, n.Channel)));
        Assert.All(sent, n => Assert.Contains("مجلس الكلية أو شؤون الطلاب", n.Body));

        Task<HttpResponseMessage> NotifyAsync(Student student) => SendAsync(
            HttpMethod.Post, $"advisor/streaming-cases/{student.StudentId}/notify", session.AccessToken);

        async Task<List<(int Id, string? Reason, string? Program, bool Notified)>> CasesAsync() =>
        [
            .. (await GetAsync(session, "advisor/streaming-cases")).EnumerateArray().Select(c => (
                c.GetProperty("studentId").GetInt32(), c.GetProperty("reason").GetString(),
                c.GetProperty("tiedProgramNameAr").GetString(),
                c.GetProperty("notifiedAt").ValueKind != JsonValueKind.Null)),
        ];
    }

    [Fact]
    [Trait("Task", "T29.5")]
    public async Task A_student_cannot_open_the_cases()
    {
        var student = await StudentAsync();
        var session = await SessionAsync(LoginAsync(student));

        await RefusedAsync(
            SendAsync(HttpMethod.Get, "advisor/streaming-cases", session.AccessToken), 403, "FORBIDDEN");
        await RefusedAsync(SendAsync(
            HttpMethod.Post, $"advisor/streaming-cases/{student.StudentId}/notify", session.AccessToken),
            403, "FORBIDDEN");
    }
}
