using System.Globalization;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicPolicy;

public enum RuleValueType
{
    Int,
    Decimal,
    String,
    Bool,
}

/// <summary>
/// One adjustable number of the academic rules, with its source. Code reads these rows and never
/// hard-codes the number, because councils can change it.
/// </summary>
public sealed class AcademicRule : IAuditable
{
    private AcademicRule() { }

    /// <param name="ruleCode">A code from <see cref="AcademicRuleCodes"/>.</param>
    /// <param name="valueType">How <paramref name="ruleValue"/> is read.</param>
    /// <param name="ruleValue">The value as text, in the invariant culture.</param>
    /// <param name="isOfficial">True only when the regulations state the value.</param>
    /// <param name="sourceRef">The article or decision. Required for an official value.</param>
    /// <param name="programId">Null means the whole faculty.</param>
    /// <param name="effectiveFromSemesterId">The first semester the value applies to.</param>
    /// <param name="description">Optional explanation.</param>
    public AcademicRule(
        string ruleCode, RuleValueType valueType, string ruleValue, bool isOfficial, string? sourceRef = null,
        int? programId = null, int? effectiveFromSemesterId = null, string? description = null)
    {
        RuleCode = Guard.Required(ruleCode, 50, nameof(RuleCode));
        ValueType = valueType;
        RuleValue = Guard.Required(ruleValue, 100, nameof(RuleValue));
        Guard.That(IsReadable(valueType, RuleValue), Guard.InvalidValue, $"'{RuleValue}' is not a valid {valueType}.");
        SourceRef = Guard.Optional(sourceRef, 50, nameof(SourceRef));
        Guard.That(!isOfficial || SourceRef is not null, Guard.InvalidValue,
            "An official rule must name its article.");
        IsOfficial = isOfficial;
        ProgramId = programId;
        EffectiveFromSemesterId = effectiveFromSemesterId;
        Description = Guard.Optional(description, 300, nameof(Description));
    }

    public int RuleId { get; private set; }
    public string RuleCode { get; private set; } = null!;
    public int? ProgramId { get; private set; }
    public int? EffectiveFromSemesterId { get; private set; }
    public RuleValueType ValueType { get; private set; }
    public string RuleValue { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? SourceRef { get; private set; }
    public bool IsOfficial { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public int AsInt() => Read(RuleValueType.Int, v => int.Parse(v, CultureInfo.InvariantCulture));

    public decimal AsDecimal() => Read(RuleValueType.Decimal, v => decimal.Parse(v, CultureInfo.InvariantCulture));

    public bool AsBool() => Read(RuleValueType.Bool, bool.Parse);

    public void Deactivate() => IsActive = false;

    private T Read<T>(RuleValueType expected, Func<string, T> parse)
    {
        Guard.That(ValueType == expected, Guard.InvalidValue, $"{RuleCode} is a {ValueType}, not a {expected}.");
        return parse(RuleValue);
    }

    private static bool IsReadable(RuleValueType type, string value) => type switch
    {
        RuleValueType.Int => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _),
        RuleValueType.Decimal => decimal.TryParse(
            value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _),
        RuleValueType.Bool => bool.TryParse(value, out _),
        _ => true,
    };
}
