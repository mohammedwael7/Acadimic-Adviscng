using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Streaming;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T29.1")]
[Trait("Gate", "T29")]
public class StreamingAllocatorTests
{
    private const int A = 1, B = 2, C = 3;

    private static StreamingApplicant Student(int id, decimal cgpa, params int[] choices) => new(id, cgpa, choices);

    private static List<string> Allocate(Dictionary<int, int> seats, params StreamingApplicant[] applicants) =>
        [.. StreamingAllocator.Allocate(applicants, seats).OrderBy(p => p.StudentId)
            .Select(p => $"{p.StudentId}:{p.Kind}{(p.ProgramId is { } program ? $":{program}" : "")}")];

    [Fact]
    public void The_example_of_the_business_rules_document() => Assert.Equal(
        ["1:Assigned:1", "2:Assigned:1", "3:Assigned:2"],
        Allocate(new() { [A] = 2, [B] = 2 },
            Student(3, 3.2m, A, B), Student(1, 4.1m, A, B), Student(2, 3.6m, A, B)));

    [Fact]
    public void The_preference_comes_before_the_cgpa() => Assert.Equal(
        ["1:Assigned:1", "2:Exhausted", "3:Assigned:2"],
        Allocate(new() { [A] = 1, [B] = 1 },
            Student(1, 4.5m, A), Student(2, 4.0m, A, B), Student(3, 1.2m, B)));

    [Fact]
    public void A_tie_for_the_last_seat_keeps_the_seat_and_both_students_wait() => Assert.Equal(
        ["1:Assigned:1", "2:Tied:1", "3:Tied:1", "4:Exhausted", "5:Exhausted"],
        Allocate(new() { [A] = 2, [B] = 0 },
            Student(1, 4.0m, A), Student(2, 3.0m, A, C), Student(3, 3.0m, A), Student(4, 2.0m, A),
            Student(5, 4.9m, B, A)));

    [Fact]
    public void Equal_students_who_all_fit_are_not_a_tie() => Assert.Equal(
        ["1:Assigned:1", "2:Assigned:1", "3:Assigned:2"],
        Allocate(new() { [A] = 2, [B] = 1 }, Student(1, 3m, A), Student(2, 3m, A), Student(3, 2.9m, A, B)));

    [Fact]
    public void A_tie_can_be_about_more_than_one_seat() => Assert.Equal(
        ["1:Tied:1", "2:Tied:1", "3:Tied:1"],
        Allocate(new() { [A] = 2 }, Student(1, 3m, A), Student(2, 3m, A), Student(3, 3m, A)));

    [Fact]
    public void A_tie_can_happen_in_a_later_preference() => Assert.Equal(
        ["1:Assigned:1", "2:Tied:2", "3:Tied:2"],
        Allocate(new() { [A] = 1, [B] = 1 }, Student(1, 4m, A), Student(2, 3m, A, B), Student(3, 3m, A, B)));

    [Fact]
    public void A_program_without_seats_is_skipped() => Assert.Equal(
        ["1:Assigned:2"], Allocate(new() { [B] = 1 }, Student(1, 3m, A, B)));

    [Fact]
    public void The_order_of_the_input_changes_nothing()
    {
        var random = new Random(29);
        var applicants = Enumerable.Range(1, 200).Select(id => Student(id, random.Next(10, 50) / 10m,
            [.. Enumerable.Range(1, 8).OrderBy(_ => random.Next()).Take(random.Next(1, 6))])).ToArray();
        var seats = Enumerable.Range(1, 8).ToDictionary(p => p, _ => 15);

        var result = Allocate(seats, applicants);
        random.Shuffle(applicants);

        Assert.Equal(200, result.Count);
        Assert.Equal(result, Allocate(seats, applicants));
        Assert.Contains(result, r => r.Contains("Tied"));
        var assigned = StreamingAllocator.Allocate(applicants, seats).Where(p => p.Kind == PlacementKind.Assigned);
        Assert.All(assigned.GroupBy(p => p.ProgramId), g => Assert.True(g.Count() <= 15));
    }
}

[Trait("Task", "T29.1")]
public class StreamingChoiceTests
{
    private static List<StudentProgramChoice> Choices() =>
        [new(1, 10, 1, 5), new(1, 20, 2, 5), new(1, 30, 3, 5)];

    private static (string, bool)[] State(IEnumerable<StudentProgramChoice> choices) =>
        [.. choices.Select(c => (c.Outcome.ToString(), c.DecidedAt is not null))];

    [Fact]
    public void An_assignment_closes_every_choice()
    {
        var choices = Choices();
        StreamingDecision.Record(choices, new(1, PlacementKind.Assigned, 20), Now);

        Assert.Equal([("NotAssigned", true), ("Assigned", true), ("NotAssigned", true)], State(choices));
        Assert.Equal(StreamingResult.Assigned, StreamingDecision.Read(choices, roundDecided: true));
    }

    [Fact]
    public void A_tie_leaves_the_choice_pending_but_marks_that_the_run_reached_it()
    {
        var choices = Choices();
        StreamingDecision.Record(choices, new(1, PlacementKind.Tied, 20), Now);

        Assert.Equal([("NotAssigned", true), ("Pending", true), ("Pending", false)], State(choices));
        Assert.Equal(StreamingResult.Tied, StreamingDecision.Read(choices, roundDecided: true));
        Assert.Equal(20, StreamingDecision.TiedProgramId(choices));
    }

    [Fact]
    public void Used_up_choices_are_all_refused()
    {
        var choices = Choices();
        StreamingDecision.Record(choices, new(1, PlacementKind.Exhausted, null), Now);

        Assert.All(choices, c => Assert.Equal(ChoiceOutcome.NotAssigned, c.Outcome));
        Assert.Equal(StreamingResult.Exhausted, StreamingDecision.Read(choices, roundDecided: true));
    }

    [Fact]
    public void Untouched_choices_wait_for_the_run_and_after_it_mean_not_eligible()
    {
        Assert.Equal(StreamingResult.Waiting, StreamingDecision.Read(Choices(), roundDecided: false));
        Assert.Equal(StreamingResult.NotConsidered, StreamingDecision.Read(Choices(), roundDecided: true));
    }

    [Fact]
    public void Only_a_pending_choice_can_be_held()
    {
        var choice = Choices()[0];
        choice.Decide(assigned: false, Now);

        AssertRefused("INVALID_STATE", () => choice.HoldForFaculty(Now));
    }
}
