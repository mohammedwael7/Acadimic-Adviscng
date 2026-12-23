using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicPolicy;

public enum OverrideStatus
{
    Active,
    Used,
    Revoked,
    Expired,
}

/// <summary>
/// A documented exception to one rule for one student in one semester. It needs a council decision and
/// does not switch the rule off for anyone else.
/// </summary>
public sealed class RuleOverride
{
    private RuleOverride() { }

    public RuleOverride(
        int studentId, int semesterId, string ruleCode, string reason, string decisionRef, int grantedByUserId,
        DateTime now, DateTime? expiresAt = null)
    {
        GrantedAt = Guard.Utc(now, nameof(now));
        Guard.That(expiresAt is null || Guard.Utc(expiresAt.Value, nameof(expiresAt)) > now, Guard.InvalidValue,
            "An override must expire in the future.");
        StudentId = studentId;
        SemesterId = semesterId;
        RuleCode = Guard.Required(ruleCode, 50, nameof(RuleCode));
        Reason = Guard.Required(reason, 500, nameof(Reason));
        DecisionRef = Guard.Required(decisionRef, 100, nameof(DecisionRef));
        GrantedByUserId = grantedByUserId;
        ExpiresAt = expiresAt;
    }

    public int OverrideId { get; private set; }
    public int StudentId { get; private set; }
    public int SemesterId { get; private set; }
    public string RuleCode { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public string DecisionRef { get; private set; } = null!;
    public int GrantedByUserId { get; private set; }
    public DateTime GrantedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public OverrideStatus Status { get; private set; }

    public bool IsUsableAt(DateTime now) => Status == OverrideStatus.Active && (ExpiresAt is null || ExpiresAt > now);

    public void Use(DateTime now)
    {
        Guard.That(IsUsableAt(now), Guard.InvalidState, $"The override cannot be used. Its status is {Status}.");
        Status = OverrideStatus.Used;
    }

    public void Revoke()
    {
        Guard.State(Status == OverrideStatus.Active, Status, "revoke the override");
        Status = OverrideStatus.Revoked;
    }

    public void Expire(DateTime now)
    {
        Guard.State(Status == OverrideStatus.Active, Status, "expire the override");
        Guard.That(ExpiresAt <= now, Guard.InvalidState, "The override has not reached its expiry time.");
        Status = OverrideStatus.Expired;
    }
}
