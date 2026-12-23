using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.Organization;

namespace AcademicAdvising.Domain.People;

public enum ChoiceOutcome
{
    Pending,
    Assigned,
    NotAssigned,
}

/// <summary>One ranked streaming preference (Art. 11).</summary>
public sealed class StudentProgramChoice
{
    /// <summary>Owner decision DEC-02. The database CHECK uses the same limit.</summary>
    public const byte MaxPreferences = 10;

    private StudentProgramChoice() { }

    public StudentProgramChoice(int studentId, int programId, byte preferenceOrder, int roundSemesterId)
    {
        StudentId = studentId;
        ProgramId = programId;
        PreferenceOrder = Guard.InRange<byte>(preferenceOrder, 1, MaxPreferences, nameof(PreferenceOrder));
        RoundSemesterId = roundSemesterId;
    }

    public int ChoiceId { get; private set; }
    public int StudentId { get; private set; }
    public int ProgramId { get; private set; }
    public byte PreferenceOrder { get; private set; }
    public int RoundSemesterId { get; private set; }
    public ChoiceOutcome Outcome { get; private set; }

    /// <summary>When the distribution reached this choice. A tie has this time while it is still Pending.</summary>
    public DateTime? DecidedAt { get; private set; }

    public Student Student { get; private set; } = null!;
    public AcademicProgram Program { get; private set; } = null!;

    public void Decide(bool assigned, DateTime now)
    {
        Guard.State(Outcome == ChoiceOutcome.Pending, Outcome, "decide the preference");
        Outcome = assigned ? ChoiceOutcome.Assigned : ChoiceOutcome.NotAssigned;
        DecidedAt = Guard.Utc(now, nameof(now));
    }

    /// <summary>Leaves a tie for the last seat to the faculty (DEC-21).</summary>
    public void HoldForFaculty(DateTime now)
    {
        Guard.State(Outcome == ChoiceOutcome.Pending, Outcome, "hold the preference");
        DecidedAt = Guard.Utc(now, nameof(now));
    }
}
