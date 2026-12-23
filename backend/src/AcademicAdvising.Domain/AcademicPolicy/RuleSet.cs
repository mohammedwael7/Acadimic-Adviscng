using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicPolicy;

/// <summary>
/// The rule values that apply to one student in one semester. A missing rule stops the calculation, because
/// continuing with an invented default would give a wrong academic result.
/// </summary>
/// <param name="rules">From the least specific to the most specific: the last row of a code wins.</param>
public sealed class RuleSet(IEnumerable<AcademicRule> rules)
{
    private readonly Dictionary<string, AcademicRule> _rules =
        rules.GroupBy(r => r.RuleCode).ToDictionary(g => g.Key, g => g.Last());

    public int Int(string ruleCode) => Find(ruleCode).AsInt();

    public decimal Decimal(string ruleCode) => Find(ruleCode).AsDecimal();

    public bool Bool(string ruleCode) => Find(ruleCode).AsBool();

    public string Text(string ruleCode) => Find(ruleCode).RuleValue;

    private AcademicRule Find(string ruleCode) => _rules.TryGetValue(ruleCode, out var rule)
        ? rule
        : throw new DomainException("RULE_MISSING", $"The academic rule {ruleCode} has no active value.");
}
