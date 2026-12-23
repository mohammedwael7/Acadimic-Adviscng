using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;
using static AcademicAdvising.Domain.UnitTests.AcademicCalculations;
using static AcademicAdvising.Domain.UnitTests.Support;

namespace AcademicAdvising.Domain.UnitTests;

[Trait("Task", "T06.1")]
public class GradeCalculatorTests
{
    private static GradeResult Calculate(double total, double finalTheory, bool hasPractical = false) =>
        GradeCalculator.Calculate(Scale, Rules, hasPractical, (decimal)total, (decimal)finalTheory);

    [Theory]
    [InlineData(100, "أ", 5.0)]
    [InlineData(90, "أ", 4.0)]
    [InlineData(85, "أ", 3.5)]
    [InlineData(84, "ب", 3.4)]
    [InlineData(80, "ب", 3.0)]
    [InlineData(75, "ب", 2.5)]
    [InlineData(74, "ج", 2.4)]
    [InlineData(65, "ج", 1.5)]
    [InlineData(64, "د", 1.4)]
    [InlineData(62, "د", 1.2)]
    [InlineData(60, "د", 1.0)]
    public void Points_follow_the_position_inside_the_band(double total, string letter, double points) =>
        Assert.Equal((letter, (decimal)points), (Calculate(total, 50).Grade.GradeLetter, Calculate(total, 50).Points));

    [Theory]
    [InlineData(84.5, "أ", 3.5)]
    [InlineData(84.49, "ب", 3.4)]
    [InlineData(74.5, "ب", 2.5)]
    [InlineData(64.5, "ج", 1.5)]
    public void A_fraction_between_two_bands_is_rounded_to_the_nearest_number(
        double total, string letter, double points) =>
        Assert.Equal((letter, (decimal)points), (Calculate(total, 50).Grade.GradeLetter, Calculate(total, 50).Points));

    [Theory]
    [InlineData(59.99)]
    [InlineData(59.5)]
    [InlineData(50)]
    public void Rounding_never_turns_a_failure_into_a_pass(double total) =>
        Assert.Equal((GradeScale.Failed, 0m), (Calculate(total, 50).Grade.GradeLetter, Calculate(total, 50).Points));

    [Theory]
    [InlineData(false, 21, "ج")]
    [InlineData(false, 20.99, "ر")]
    [InlineData(false, 15, "ر")]
    [InlineData(true, 18, "ج")]
    [InlineData(true, 17.99, "ر")]
    public void The_final_theory_exam_needs_its_own_30_percent(bool hasPractical, double finalTheory, string letter) =>
        Assert.Equal(letter, Calculate(65, finalTheory, hasPractical).Grade.GradeLetter);

    [Theory]
    [InlineData(101, 50, false)]
    [InlineData(-1, 50, false)]
    [InlineData(90, 71, false)]
    [InlineData(90, 61, true)]
    [InlineData(40, 50, false)]
    public void An_impossible_score_is_refused(double total, double finalTheory, bool hasPractical) =>
        AssertRefused("INVALID_VALUE", () => Calculate(total, finalTheory, hasPractical));

    [Fact]
    public void Missing_the_final_exam_is_the_absent_grade() => Assert.Equal(
        (GradeScale.Absent, 0m),
        (GradeCalculator.Absent(Scale).Grade.GradeLetter, GradeCalculator.Absent(Scale).Points));

    [Fact]
    public void The_pass_mark_comes_from_the_rules()
    {
        var rules = RulesWith(Int(AcademicRuleCodes.MinPassTotalPct, 65));

        Assert.Equal(GradeScale.Failed, GradeCalculator.Calculate(Scale, rules, false, 64, 50).Grade.GradeLetter);
    }

    [Fact]
    public void The_most_specific_rule_wins_because_it_comes_last()
    {
        var rules = new RuleSet([Int("X", 1), Int("X", 2)]);

        Assert.Equal(2, rules.Int("X"));
        AssertRefused("RULE_MISSING", () => rules.Int("Y"));
    }
}
