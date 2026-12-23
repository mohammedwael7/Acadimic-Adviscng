using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Streaming;

public enum StreamingResult
{
    /// <summary>The distribution has not run yet.</summary>
    Waiting,
    Assigned,
    Tied,
    Exhausted,

    /// <summary>The distribution ran without this student, who was not eligible (Art. 11-2).</summary>
    NotConsidered,
}

/// <summary>
/// Writes a placement into a student's choices of one round, and reads it back. A tie has no outcome of its own
/// in the data dictionary: it is a choice that is still Pending although the run reached it (DecidedAt is set).
/// </summary>
public static class StreamingDecision
{
    public static void Record(
        IEnumerable<StudentProgramChoice> choices, StreamingPlacement placement, DateTime now)
    {
        foreach (var choice in choices.OrderBy(c => c.PreferenceOrder))
        {
            if (placement.Kind == PlacementKind.Tied && choice.ProgramId == placement.ProgramId)
            {
                // The later choices stay open too: the faculty may still use them.
                choice.HoldForFaculty(now);
                return;
            }

            choice.Decide(placement.Kind == PlacementKind.Assigned && choice.ProgramId == placement.ProgramId, now);
        }
    }

    /// <param name="choices">All choices of one student in one round.</param>
    /// <param name="roundDecided">Whether the distribution of that round has run.</param>
    public static StreamingResult Read(IReadOnlyCollection<StudentProgramChoice> choices, bool roundDecided)
    {
        if (choices.Any(c => c.Outcome == ChoiceOutcome.Assigned))
        {
            return StreamingResult.Assigned;
        }

        if (TiedProgramId(choices) is not null)
        {
            return StreamingResult.Tied;
        }

        if (choices.Count > 0 && choices.All(c => c.Outcome == ChoiceOutcome.NotAssigned))
        {
            return StreamingResult.Exhausted;
        }

        return roundDecided ? StreamingResult.NotConsidered : StreamingResult.Waiting;
    }

    public static int? TiedProgramId(IEnumerable<StudentProgramChoice> choices) => choices
        .SingleOrDefault(c => c.Outcome == ChoiceOutcome.Pending && c.DecidedAt is not null)?.ProgramId;
}
