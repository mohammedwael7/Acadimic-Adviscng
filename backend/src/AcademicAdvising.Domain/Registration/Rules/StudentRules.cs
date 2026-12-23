namespace AcademicAdvising.Domain.Registration.Rules;

// The conditions that do not depend on the chosen courses.

/// <summary>Art. 12.</summary>
internal sealed class NoAdvisorRule() : RegistrationRule(RegistrationRuleCodes.NoAdvisor)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        if (!change.Facts.HasAdvisor)
        {
            yield return Fail("لا يوجد مرشد أكاديمي مسند إليك");
        }
    }
}

/// <summary>Art. 13 and 15.</summary>
internal sealed class PeriodOpenRule() : RegistrationRule(RegistrationRuleCodes.PeriodOpen)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        if (change.Facts.Period is not { IsOpen: true })
        {
            yield return Fail("فترة التسجيل غير مفتوحة الآن");
        }
    }
}
