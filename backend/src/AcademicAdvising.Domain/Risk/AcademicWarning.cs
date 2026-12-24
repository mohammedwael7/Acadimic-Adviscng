using AcademicAdvising.Domain.Common;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Domain.Risk;

public enum WarningReason
{
    LowCgpa,
    Other,
}

public enum WarningStatus
{
    Active,
    Resolved,
    Cancelled,
}

/// <summary>An official warning (Art. 22). The regulations have a first and a second one.</summary>
public sealed class AcademicWarning : IAuditable
{
    private AcademicWarning() { }

    /// <param name="studentId">The student.</param>
    /// <param name="semesterId">The semester of the warning.</param>
    /// <param name="warningNumber">1 or 2.</param>
    /// <param name="reasonCode">Why it was issued.</param>
    /// <param name="cgpaAtIssue">The CGPA at that time. Required for LowCgpa.</param>
    /// <param name="now">The time of issue, in UTC.</param>
    /// <param name="issuedByUserId">Null means the system.</param>
    /// <param name="riskId">The related risk, if any.</param>
    public AcademicWarning(
        int studentId, int semesterId, byte warningNumber, WarningReason reasonCode, decimal? cgpaAtIssue,
        DateTime now, int? issuedByUserId = null, long? riskId = null)
    {
        Guard.That(reasonCode != WarningReason.LowCgpa || cgpaAtIssue is not null, Guard.InvalidValue,
            "A low CGPA warning must record the CGPA.");
        StudentId = studentId;
        SemesterId = semesterId;
        WarningNumber = Guard.InRange<byte>(warningNumber, 1, 2, nameof(WarningNumber));
        ReasonCode = reasonCode;
        CgpaAtIssue = cgpaAtIssue;
        IssuedAt = Guard.Utc(now, nameof(now));
        IssuedByUserId = issuedByUserId;
        RiskId = riskId;
    }

    public int WarningId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public byte WarningNumber { get; private set; }
    public long? RiskId { get; private set; }
    public WarningReason ReasonCode { get; private set; }
    public decimal? CgpaAtIssue { get; private set; }
    public WarningStatus Status { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public int? IssuedByUserId { get; private set; }
    public int? ResolvedSemesterId { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? ResolutionNote { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public Student Student { get; private set; } = null!;

    public void Resolve(int semesterId, DateTime now, string? note = null)
    {
        Guard.State(Status == WarningStatus.Active, Status, "resolve the warning");
        Status = WarningStatus.Resolved;
        ResolvedSemesterId = semesterId;
        ResolvedAt = Guard.Utc(now, nameof(now));
        ResolutionNote = Guard.Optional(note, 500, nameof(ResolutionNote));
    }

    /// <summary>Takes back the end of a warning, after a corrected grade or a withdrawn publication.</summary>
    public void Reopen()
    {
        Guard.State(Status == WarningStatus.Resolved, Status, "reopen the warning");
        Status = WarningStatus.Active;
        (ResolvedSemesterId, ResolvedAt, ResolutionNote) = (null, null, null);
    }

    public void Cancel(string note)
    {
        Guard.State(Status == WarningStatus.Active, Status, "cancel the warning");
        ResolutionNote = Guard.Required(note, 500, nameof(ResolutionNote));
        Status = WarningStatus.Cancelled;
    }
}
