using AcademicAdvising.Domain.Registration;

namespace AcademicAdvising.Application.Common.Results;

public enum ErrorType
{
    /// <summary>The input is missing or malformed.</summary>
    Validation,
    Unauthorized,
    Forbidden,

    /// <summary>Not there, or outside the user's scope. The two look the same on purpose.</summary>
    NotFound,
    Conflict,

    /// <summary>The input is well formed, but an academic rule refuses it.</summary>
    RuleViolation,

    /// <summary>Something the system depends on is not set up or does not answer.</summary>
    Unavailable,
}

public sealed record FieldError(string Field, string Message);

public sealed record RuleViolation(string RuleCode, ValidationSeverity Severity, string Message);

/// <summary>
/// An expected failure. <see cref="Code"/> is stable and for the program, <see cref="Message"/> is Arabic and
/// for the person.
/// </summary>
public sealed record Error
{
    private Error(ErrorType type, string code, string message) => (Type, Code, Message) = (type, code, message);

    public ErrorType Type { get; }
    public string Code { get; }
    public string Message { get; }
    public IReadOnlyList<FieldError> Fields { get; private init; } = [];
    public IReadOnlyList<RuleViolation> Violations { get; private init; } = [];

    public static Error Validation(IReadOnlyList<FieldError> fields) =>
        new(ErrorType.Validation, "INVALID_REQUEST", "البيانات المرسلة غير صحيحة") { Fields = fields };

    public static Error Unauthorized(
        string message = "يجب تسجيل الدخول أولًا", string code = "UNAUTHENTICATED") =>
        new(ErrorType.Unauthorized, code, message);

    public static Error Forbidden(string message = "غير مصرح لك بهذا الإجراء", string code = "FORBIDDEN") =>
        new(ErrorType.Forbidden, code, message);

    public static Error NotFound(string message = "غير موجود", string code = "NOT_FOUND") =>
        new(ErrorType.NotFound, code, message);

    public static Error Conflict(
        string message = "تغيرت البيانات. أعد التحميل ثم حاول مرة أخرى", string code = "CONFLICT") =>
        new(ErrorType.Conflict, code, message);

    public static Error Unavailable(string message, string code) => new(ErrorType.Unavailable, code, message);

    public static Error RuleViolation(string message, IReadOnlyList<RuleViolation> violations) =>
        violations.Count > 0
            ? new(ErrorType.RuleViolation, "RULE_VIOLATION", message) { Violations = violations }
            : throw new ArgumentException("A rule error must name the rule.", nameof(violations));
}
