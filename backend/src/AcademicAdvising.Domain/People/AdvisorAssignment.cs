using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.People;

/// <summary>Links a student to an advisor for a period (Art. 12). A change ends one row and adds another.</summary>
public sealed class AdvisorAssignment
{
    private AdvisorAssignment() { }

    public AdvisorAssignment(
        int studentId, int advisorId, DateOnly effectiveFrom, int assignedByUserId, string? reason = null)
    {
        StudentId = studentId;
        AdvisorId = advisorId;
        EffectiveFrom = effectiveFrom;
        AssignedByUserId = assignedByUserId;
        Reason = Guard.Optional(reason, 300, nameof(Reason));
    }

    public int AssignmentId { get; private set; }
    public int StudentId { get; private set; }
    public int AdvisorId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    /// <summary>Null means the current advisor. The database allows one such row per student.</summary>
    public DateOnly? EffectiveTo { get; private set; }

    public int AssignedByUserId { get; private set; }
    public string? Reason { get; private set; }

    public Student Student { get; private set; } = null!;
    public Advisor Advisor { get; private set; } = null!;

    public bool IsCurrent => EffectiveTo is null;

    public void End(DateOnly date)
    {
        Guard.That(EffectiveTo is null, Guard.InvalidState, "The advisor assignment has already ended.");
        Guard.That(date >= EffectiveFrom, Guard.InvalidValue, "The end date is before the start date.");
        EffectiveTo = date;
    }
}
