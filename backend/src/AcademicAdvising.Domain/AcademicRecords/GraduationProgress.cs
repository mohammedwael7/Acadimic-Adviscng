using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.AcademicRecords;

public sealed record CategoryProgress(string Category, int Earned, int Required);

/// <summary>How far a student is from the hours of the degree (BR-GRAD-06 and 07).</summary>
public sealed record GraduationProgress(
    int EarnedCredits, int RequiredCredits, decimal Percentage, IReadOnlyList<CategoryProgress> Categories)
{
    /// <summary>
    /// Hours above a category's minimum do not fill another category. The target is always the whole degree,
    /// so a student without a program plan does not look closer to graduation than they are.
    /// </summary>
    public static GraduationProgress Of(
        CurriculumMap curriculum, IReadOnlySet<int> passedCourseIds, RuleSet rules)
    {
        var categories = curriculum.RequiredCredits
            .Select(requirement => new CategoryProgress(
                requirement.Key,
                curriculum.Courses
                    .Where(c => c.Category == requirement.Key && passedCourseIds.Contains(c.CourseId))
                    .Sum(c => c.CreditHours),
                requirement.Value))
            .ToList();
        var earned = categories.Sum(c => Math.Min(c.Earned, c.Required));
        var required = rules.Int(AcademicRuleCodes.TotalCredits);
        return new(earned, required, Math.Round(earned * 100m / required, 2, MidpointRounding.AwayFromZero), categories);
    }
}
