using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.Registration.Rules;

/// <summary>The hours a student may take in a semester (Art. 6, 14 and 22).</summary>
public static class CreditLimits
{
    public static (int Min, int Max) Of(RegistrationFacts facts)
    {
        var (min, normalMax, lowMax) = Parts(facts);
        var extra = lowMax is null && facts.Term != Term.Summer
            && facts.OverrideOf(RegistrationRuleCodes.CreditMax) is not null
                ? facts.Rules.Int(AcademicRuleCodes.LastSemesterExtraCredits)
                : 0;
        return (min, Math.Min(normalMax, lowMax ?? int.MaxValue) + extra);
    }

    /// <summary>The limit that applies without the exception of the last semester.</summary>
    internal static int NormalMax(RegistrationFacts facts) =>
        Of(facts with { Overrides = [] }).Max;

    private static (int Min, int NormalMax, int? LowMax) Parts(RegistrationFacts facts)
    {
        var rules = facts.Rules;
        if (facts.Term == Term.Summer)
        {
            // Art. 6: studying in the summer is optional, so nothing is too little.
            return (facts.Period?.MinCredits ?? 0,
                facts.Period?.MaxCredits ?? rules.Int(AcademicRuleCodes.SummerMaxCredits), null);
        }

        int? lowMax = facts.Cgpa < rules.Decimal(AcademicRuleCodes.LowCgpaThreshold)
            ? rules.Int(AcademicRuleCodes.MaxCreditLoadLowCgpa)
            : null;
        if (facts.Standing == StandingCode.Probation)
        {
            var probation = rules.Int(AcademicRuleCodes.ProbationCreditLoad);
            lowMax = Math.Min(lowMax ?? probation, probation);
        }

        return (facts.Period?.MinCredits ?? rules.Int(AcademicRuleCodes.MinCreditLoad),
            facts.Period?.MaxCredits ?? rules.Int(AcademicRuleCodes.MaxCreditLoad), lowMax);
    }
}
