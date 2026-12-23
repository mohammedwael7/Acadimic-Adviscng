using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.AcademicRecords;

/// <param name="Standing">The standing after the semester.</param>
/// <param name="DismissalRisk">
/// The CGPA stayed low after the second warning. It is only a flag: the college council decides on dismissal.
/// </param>
public sealed record StandingResult(StandingCode Standing, bool DismissalRisk);

/// <summary>Good, first warning, then second warning with probation (Art. 22).</summary>
public static class StandingCalculator
{
    /// <param name="cumulativeGpa">Null when the student has no counted course yet.</param>
    /// <param name="previous">The standing of the student's previous semester. Null for the first one.</param>
    /// <param name="term">
    /// A summer semester can end a warning or start the first one, but it does not raise the first warning to
    /// the second. Art. 22-2 does not mention the summer, so this is our reading until the faculty answers OQ-06.
    /// </param>
    /// <param name="rules">Gives the threshold.</param>
    public static StandingResult AfterSemester(
        decimal? cumulativeGpa, StandingCode? previous, Term term, RuleSet rules)
    {
        if (cumulativeGpa is null || cumulativeGpa >= rules.Decimal(AcademicRuleCodes.LowCgpaThreshold))
        {
            return new(StandingCode.Good, false);
        }

        if (previous is null or StandingCode.Good)
        {
            return new(StandingCode.Warning, false);
        }

        return term == Term.Summer
            ? new(previous.Value, false)
            : new(StandingCode.Probation, previous == StandingCode.Probation);
    }
}
