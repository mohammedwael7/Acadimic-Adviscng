using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.AcademicRecords;

public sealed record GradeResult(GradeScale Grade, decimal Points);

/// <summary>Turns scores into a grade and points (Art. 19 and 20).</summary>
public static class GradeCalculator
{
    /// <param name="scale">All rows of GradeScales.</param>
    /// <param name="rules">The pass marks and the exam's full mark.</param>
    /// <param name="hasPractical">The final theory exam has a lower full mark when the course has a practical.</param>
    /// <param name="totalPct">The total, out of 100.</param>
    /// <param name="finalTheoryScore">The mark of the final theory exam itself, not a percentage.</param>
    public static GradeResult Calculate(
        IReadOnlyCollection<GradeScale> scale, RuleSet rules, bool hasPractical, decimal totalPct,
        decimal finalTheoryScore)
    {
        var finalTheoryMax = rules.Int(
            hasPractical ? AcademicRuleCodes.FinalTheoryMaxWithPractical : AcademicRuleCodes.FinalTheoryMax);
        Guard.InRange(totalPct, 0m, 100m, nameof(totalPct));
        Guard.InRange(finalTheoryScore, 0m, finalTheoryMax, nameof(finalTheoryScore));
        Guard.That(finalTheoryScore <= totalPct, Guard.InvalidValue,
            "The final theory mark cannot be greater than the total it is part of.");

        // The pass marks are checked before rounding, so 59.99 stays a failure.
        var passed = totalPct >= rules.Int(AcademicRuleCodes.MinPassTotalPct)
            && finalTheoryScore * 100 >= rules.Int(AcademicRuleCodes.MinPassFinalTheoryPct) * finalTheoryMax;
        if (!passed)
        {
            return new(Find(scale, GradeScale.Failed), 0m);
        }

        // Art. 20 leaves a gap between bands, such as 84 to 85. OQ-05: round to the nearest whole number first.
        var pct = Math.Round(totalPct, MidpointRounding.AwayFromZero);
        var grade = scale.SingleOrDefault(g => g.IsPassing && pct >= g.MinPct && pct <= g.MaxPct)
            ?? throw new DomainException("GRADE_BAND_MISSING", $"No passing grade covers {pct}%.");
        return new(grade, PointsInside(grade, pct));
    }

    /// <summary>The student did not attend the final exam (Art. 19).</summary>
    public static GradeResult Absent(IReadOnlyCollection<GradeScale> scale) =>
        new(Find(scale, GradeScale.Absent), 0m);

    // OQ-04: the regulations give only the ends of each band, so the points grow evenly between them.
    private static decimal PointsInside(GradeScale grade, decimal pct)
    {
        var (min, max) = (grade.MinPct!.Value, grade.MaxPct!.Value);
        var share = max == min ? 0m : (pct - min) / (max - min);
        return Math.Round(
            grade.MinPoints + (share * (grade.MaxPoints - grade.MinPoints)), 2, MidpointRounding.AwayFromZero);
    }

    private static GradeScale Find(IReadOnlyCollection<GradeScale> scale, string letter) =>
        scale.Single(g => g.GradeLetter == letter);
}
