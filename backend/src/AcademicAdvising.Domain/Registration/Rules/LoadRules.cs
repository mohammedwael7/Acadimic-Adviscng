using AcademicAdvising.Domain.AcademicCalendar;

namespace AcademicAdvising.Domain.Registration.Rules;

/// <summary>Art. 14-1. No exception of the council lowers it. For the last term see <see cref="CreditLimits"/>.</summary>
internal sealed class CreditMinRule() : RegistrationRule(RegistrationRuleCodes.CreditMin)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        var min = CreditLimits.Of(change.Facts).Min;
        if (change.TotalCredits < min)
        {
            yield return Fail($"العبء {change.TotalCredits} ساعة، والحد الأدنى {min} ساعة");
        }
    }
}

/// <summary>Art. 14 and 22. The summer has its own limit in <see cref="SummerEligibleRule"/>.</summary>
internal sealed class CreditMaxRule() : RegistrationRule(RegistrationRuleCodes.CreditMax)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        var max = CreditLimits.Of(change.Facts).Max;
        if (change.Facts.Term != Term.Summer && change.TotalCredits > max)
        {
            yield return Fail($"العبء {change.TotalCredits} ساعة، والحد الأقصى {max} ساعة");
        }
    }
}

internal sealed class MaxCoursesRule() : RegistrationRule(RegistrationRuleCodes.MaxCourses)
{
    public override IEnumerable<RuleFinding> Check(RegistrationChange change)
    {
        if (change.Semester.Count > change.Facts.Period?.MaxCourses)
        {
            yield return Fail(
                $"عدد المقررات {change.Semester.Count}، والحد الأقصى في هذه الفترة {change.Facts.Period.MaxCourses}");
        }
    }
}
