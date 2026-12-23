using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Registration;

public enum ValidationSeverity
{
    Pass,

    /// <summary>Shown to the student, but does not block confirmation.</summary>
    Warning,

    Fail,
}

/// <summary>The outcome of one rule. A null item means the rule is about the whole request.</summary>
public sealed class RegistrationValidationResult
{
    private RegistrationValidationResult() { }

    public RegistrationValidationResult(
        string ruleCode, ValidationSeverity severity, string message, DateTime now,
        RegistrationRequestItem? item = null)
    {
        RuleCode = Guard.Required(ruleCode, 50, nameof(RuleCode));
        Severity = severity;
        Message = Guard.Required(message, 500, nameof(Message));
        ValidatedAt = Guard.Utc(now, nameof(now));
        Item = item;
    }

    public long ValidationId { get; private set; }
    public int RequestId { get; private set; }
    public int? ItemId { get; private set; }
    public string RuleCode { get; private set; } = null!;
    public ValidationSeverity Severity { get; private set; }
    public string Message { get; private set; } = null!;
    public DateTime ValidatedAt { get; private set; }

    public RegistrationRequestItem? Item { get; private set; }
}
