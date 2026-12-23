using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicRecords;

/// <summary>The part of a finished enrollment that the calculations need.</summary>
public sealed record CourseResult(int CourseId, byte CreditHours, decimal Points, bool Passed, bool CountsInGpa)
{
    /// <summary>Null when the enrollment has no result: it is still running, or the course was dropped.</summary>
    public static CourseResult? From(Enrollment enrollment, IReadOnlyCollection<GradeScale> scale)
    {
        if (enrollment.GradeLetter is null)
        {
            return null;
        }

        var grade = scale.Single(g => g.GradeLetter == enrollment.GradeLetter);

        // BR-GPA-05: an exempted course adds hours and stays out of the average.
        return new(enrollment.CourseId, enrollment.CreditHoursAtEnrollment, enrollment.GradePoints!.Value,
            grade.IsPassing, grade.CountsInGpa && enrollment.RegistrationMode != EnrollmentMode.Exempted);
    }
}

/// <param name="Gpa">Null when no counted hours exist.</param>
/// <param name="AttemptedCredits">The hours the average is divided by.</param>
/// <param name="EarnedCredits">The hours passed.</param>
public sealed record GpaFigures(decimal? Gpa, short AttemptedCredits, short EarnedCredits);

/// <summary>GPA = sum of (points x hours) / sum of hours, with two decimals (Art. 20).</summary>
public static class GpaCalculator
{
    private const string FailOncePlusPass = "FailOnce_PlusPass";

    public static GpaFigures Semester(IReadOnlyCollection<CourseResult> results)
    {
        var counted = results.Where(r => r.CountsInGpa).ToList();
        return Figures(counted, counted.Where(r => r.Passed));
    }

    /// <summary>
    /// Art. 20-2: failing the same course again counts once, and passing it later adds the pass beside that
    /// one failure.
    /// </summary>
    public static GpaFigures Cumulative(IReadOnlyCollection<CourseResult> results, RuleSet rules)
    {
        var mode = rules.Text(AcademicRuleCodes.CgpaFailCountMode);
        Guard.That(mode == FailOncePlusPass, "RULE_NOT_SUPPORTED",
            $"{AcademicRuleCodes.CgpaFailCountMode} = {mode} has no implementation.");

        var counted = results.Where(r => r.CountsInGpa).ToList();
        var failuresOnce = counted.Where(r => !r.Passed).DistinctBy(r => r.CourseId);
        return Figures(
            [.. counted.Where(r => r.Passed), .. failuresOnce],
            results.Where(r => r.Passed).DistinctBy(r => r.CourseId));
    }

    private static GpaFigures Figures(IReadOnlyCollection<CourseResult> counted, IEnumerable<CourseResult> earned)
    {
        var hours = counted.Sum(r => r.CreditHours);
        decimal? gpa = hours == 0
            ? null
            : Math.Round(counted.Sum(r => r.Points * r.CreditHours) / hours, 2, MidpointRounding.AwayFromZero);
        return new(gpa, (short)hours, (short)earned.Sum(r => r.CreditHours));
    }
}
