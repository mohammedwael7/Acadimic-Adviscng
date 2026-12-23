using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using AcademicAdvising.StreamingCommand;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static AcademicAdvising.Infrastructure.Tests.Support.StreamingWorld;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>Each test gets its own database, because a round is decided for everybody at once.</summary>
[Trait("Task", "T29.2")]
public sealed class RunStreamingTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private ServiceProvider _services = null!;
    private AsyncServiceScope _scope;
    private StreamingWorld _world = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private AppDbContext Db => _scope.ServiceProvider.GetRequiredService<AppDbContext>();

    public async ValueTask InitializeAsync()
    {
        _services = await fixture.CreateApplicationAsync();
        _scope = _services.CreateAsyncScope();
        _world = new(Db);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    private async Task<Result<StreamingRun>> TryRunAsync(bool checkOnly = false)
    {
        // Its own scope, as in the command, so nothing is answered from the memory of the test.
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<RunStreaming, StreamingRun>>()
            .HandleAsync(new(_world.Summer.SemesterId, checkOnly), Token);
    }

    private async Task<StreamingRun> RunAsync(bool checkOnly = false) => (await TryRunAsync(checkOnly)).Value;

    /// <summary>Everything the distribution can change, as text.</summary>
    private async Task<List<string>> StateAsync() =>
    [
        .. (await Db.Students.AsNoTracking().OrderBy(s => s.StudentId).ToListAsync(Token))
            .Select(s => $"student {s.StudentId}: {s.ProgramId}"),
        .. (await Db.StudentProgramChoices.AsNoTracking().OrderBy(c => c.ChoiceId).ToListAsync(Token))
            .Select(c => $"choice {c.ChoiceId}: {c.Outcome} {c.DecidedAt:O}"),
        .. (await Db.StudentStudyPlans.AsNoTracking().OrderBy(p => p.StudentStudyPlanId).ToListAsync(Token))
            .Select(p => $"plan {p.StudentId}: {p.StudyPlanId} {p.EffectiveFrom:O} {p.EffectiveTo:O}"),
        $"audit {await Db.AuditLogs.CountAsync(Token)}",
    ];

    private Task<int?> ProgramOfAsync(Student student) => Db.Students.AsNoTracking()
        .Where(s => s.StudentId == student.StudentId).Select(s => s.ProgramId).SingleAsync(Token);

    [Fact]
    public async Task A_streamed_student_gets_the_program_its_plan_and_an_audit_entry()
    {
        await _world.BuildAsync(plansFor: [Computing]);
        var student = await _world.StudentAsync(3m, choices: [Computing, Mathematics]);

        var run = await RunAsync();

        Assert.True(run.Saved);
        Assert.Equal([new ProgramSeats(Computing, "علوم حاسب", 60, 1, 0)], run.Programs);
        Assert.Equal(Computing, await ProgramOfAsync(student));
        var plans = await Db.StudentStudyPlans.AsNoTracking().Include(p => p.StudyPlan)
            .Where(p => p.StudentId == student.StudentId).OrderBy(p => p.EffectiveFrom).ToListAsync(Token);
        Assert.Equal(
            [(null, _world.Next.StartDate), (Computing, null)],
            plans.Select(p => (p.StudyPlan.ProgramId, p.EffectiveTo)));
        Assert.Equal(_world.Next.StartDate, plans[1].EffectiveFrom);
        Assert.Equal("STUDENT_STREAMED",
            (await Db.AuditLogs.SingleAsync(a => a.AffectedUserId == student.UserId, Token)).Action);
    }

    [Fact]
    [Trait("Gate", "T29")]
    public async Task Running_twice_gives_the_same_result_and_a_tie_stays_pending()
    {
        await _world.BuildAsync(plansFor: [Mathematics, Computing]);
        await _world.CapacityAsync(Computing, 2);
        await _world.CapacityAsync(Statistics, 0);

        // Computing has two seats: one for the best student, and one that two equal students want.
        var best = await _world.StudentAsync(4m, choices: [Computing]);
        var tied = await _world.StudentAsync(3m, choices: [Statistics, Computing, Mathematics]);
        var alsoTied = await _world.StudentAsync(3m, choices: [Statistics, Computing]);
        var mathematician = await _world.StudentAsync(2m, choices: [Mathematics]);
        var exhausted = await _world.StudentAsync(4.5m, choices: [Statistics]);

        var once = await RunAsync();
        var state = await StateAsync();
        var twice = await RunAsync();

        Assert.Equal((2, 2, 1), (once.Assigned, once.Tied, once.Exhausted));
        Assert.Equal((false, true), (twice.Saved, twice.AlreadyDecided));
        Assert.Equal(once.Programs, twice.Programs);
        Assert.Equal((once.Assigned, once.Tied, once.Exhausted, once.NotConsidered, once.WithoutChoices),
            (twice.Assigned, twice.Tied, twice.Exhausted, twice.NotConsidered, twice.WithoutChoices));
        Assert.Equal(state, await StateAsync());
        Assert.Equal((Computing, Mathematics), (await ProgramOfAsync(best), await ProgramOfAsync(mathematician)));
        Assert.Equal((null, null, null),
            (await ProgramOfAsync(tied), await ProgramOfAsync(alsoTied), await ProgramOfAsync(exhausted)));
        Assert.Equal([ChoiceOutcome.NotAssigned, ChoiceOutcome.Pending, ChoiceOutcome.Pending],
            await Db.StudentProgramChoices.AsNoTracking().Where(c => c.StudentId == tied.StudentId)
                .OrderBy(c => c.PreferenceOrder).Select(c => c.Outcome).ToListAsync(Token));
    }

    [Fact]
    public async Task Two_runs_at_the_same_moment_decide_the_round_once()
    {
        await _world.BuildAsync(plansFor: [Mathematics]);
        await _world.StudentAsync(3m, choices: [Mathematics]);

        var runs = await Task.WhenAll(RunAsync(), RunAsync());

        Assert.Single(runs, r => r.Saved);
        Assert.Single(runs, r => r.AlreadyDecided);
        Assert.Equal(1, await Db.AuditLogs.CountAsync(Token));
    }

    [Fact]
    public async Task Eight_courses_without_the_university_ones_are_needed()
    {
        await _world.BuildAsync(plansFor: [Mathematics]);
        var eligible = await _world.StudentAsync(1.5m, passed: 8, Mathematics);
        var notEligible = await _world.StudentAsync(4.5m, passed: 7, Mathematics);
        await _world.PassAsync(notEligible, UniversityCourse);
        await _world.StudentAsync(4m, passed: 9);

        var run = await RunAsync();

        Assert.Equal((1, 1, 1), (run.Assigned, run.NotConsidered, run.WithoutChoices));
        Assert.Equal((Mathematics, null), (await ProgramOfAsync(eligible), await ProgramOfAsync(notEligible)));
        Assert.Null((await Db.StudentProgramChoices.AsNoTracking()
            .SingleAsync(c => c.StudentId == notEligible.StudentId, Token)).DecidedAt);
    }

    [Fact]
    public async Task The_capacity_is_the_rule_of_the_program_minus_the_students_already_placed()
    {
        await _world.BuildAsync(plansFor: [Mathematics, Computing]);
        await _world.CapacityAsync(Computing, 2);

        // Placed by an import before the distribution.
        var placed = await _world.StudentAsync(1m);
        placed.AssignProgram(Computing);
        (await Db.StudentStudyPlans.SingleAsync(p => p.StudentId == placed.StudentId, Token))
            .End(_world.Next.StartDate);
        await Db.SaveChangesAsync(Token);
        var planId = await Db.StudyPlans.Where(p => p.ProgramId == Computing).Select(p => p.StudyPlanId)
            .SingleAsync(Token);
        await _world.SaveAsync(new StudentStudyPlan(placed.StudentId, planId, _world.Next.StartDate));
        var strong = await _world.StudentAsync(4m, choices: [Computing, Mathematics]);
        var weak = await _world.StudentAsync(3m, choices: [Computing, Mathematics]);

        await RunAsync();

        Assert.Equal((Computing, Mathematics), (await ProgramOfAsync(strong), await ProgramOfAsync(weak)));
    }

    [Fact]
    public async Task A_program_that_was_closed_after_the_choice_gives_no_seat()
    {
        await _world.BuildAsync(plansFor: [Mathematics, Computing]);
        var student = await _world.StudentAsync(4m, choices: [Computing, Mathematics]);
        (await Db.Programs.SingleAsync(p => p.ProgramId == Computing, Token)).Deactivate();
        await Db.SaveChangesAsync(Token);

        await RunAsync();

        Assert.Equal(Mathematics, await ProgramOfAsync(student));
    }

    [Fact]
    public async Task A_check_shows_the_result_and_saves_nothing()
    {
        await _world.BuildAsync(plansFor: [Mathematics]);
        await _world.StudentAsync(4m, choices: [Mathematics]);
        var before = await StateAsync();

        var check = await RunAsync(checkOnly: true);

        Assert.Equal((false, false, 1), (check.Saved, check.AlreadyDecided, check.Assigned));
        Assert.Equal(before, await StateAsync());
        Assert.True((await RunAsync()).Saved);
    }

    [Fact]
    public async Task It_does_not_run_before_the_summer_closes()
    {
        await _world.BuildAsync(closed: false, plansFor: [Mathematics]);

        Assert.Equal("SUMMER_NOT_CLOSED", (await TryRunAsync()).Error!.Code);
    }

    [Fact]
    public async Task Missing_data_stops_the_run_and_nothing_is_guessed()
    {
        await _world.BuildAsync(plansFor: [Mathematics]);
        await _world.StudentAsync(4m, choices: [Computing]);

        var noPlan = (await TryRunAsync()).Error!;
        Assert.Equal("PROGRAM_PLAN_MISSING", noPlan.Code);
        Assert.Contains("علوم حاسب", noPlan.Message);

        await _world.StudentAsync(cgpa: null, choices: [Mathematics]);
        Assert.Equal("SUMMARY_MISSING", (await TryRunAsync()).Error!.Code);
        Assert.False(await Db.StudentProgramChoices.AnyAsync(c => c.DecidedAt != null, Token));
    }
}

[Trait("Task", "T29.3")]
public class StreamingArgumentsTests
{
    [Fact]
    public void All_options_are_read() => Assert.Equal(
        new StreamingArguments("2025/2026", "admin@test.edu", true),
        StreamingArguments.Parse(["2025/2026", "--as", "admin@test.edu", "--check"]));

    [Theory]
    [InlineData]
    [InlineData("2025/2026")]
    [InlineData("--as", "admin@test.edu")]
    [InlineData("2025/2026", "--as")]
    [InlineData("2025/2026", "--as", "admin@test.edu", "--chek")]
    [InlineData("2025/2026", "2026/2027", "--as", "admin@test.edu")]
    public void Anything_unclear_shows_the_usage(params string[] args) => Assert.Null(StreamingArguments.Parse(args));
}
