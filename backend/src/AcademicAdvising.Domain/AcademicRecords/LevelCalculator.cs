using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.AcademicRecords;

/// <summary>Moving between levels (Art. 10).</summary>
public static class LevelCalculator
{
    private const byte LastLevel = 4;

    /// <summary>
    /// The level after a semester closes. A student moves up one level at most, and never down.
    /// </summary>
    public static byte AfterSemester(
        byte currentLevel, CurriculumMap curriculum, IReadOnlySet<int> passedCourseIds, RuleSet rules)
    {
        if (currentLevel >= LastLevel)
        {
            return currentLevel;
        }

        var (minCourses, minCredits) = currentLevel switch
        {
            1 => (AcademicRuleCodes.Level2MinCourses, AcademicRuleCodes.Level2MinCredits),
            2 => (AcademicRuleCodes.Level3MinCourses, AcademicRuleCodes.Level3MinCredits),
            _ => (AcademicRuleCodes.Level4MinCourses, AcademicRuleCodes.Level4MinCredits),
        };
        var passed = curriculum.OfLevel(currentLevel).Where(c => passedCourseIds.Contains(c.CourseId)).ToList();
        var enoughOfThisLevel = passed.Count >= rules.Int(minCourses)
            || passed.Sum(c => c.CreditHours) >= rules.Int(minCredits);
        var earlierLevelsDone = Enumerable.Range(1, currentLevel - 1)
            .All(level => curriculum.IsLevelComplete(level, passedCourseIds));
        return enoughOfThisLevel && earlierLevelsDone ? (byte)(currentLevel + 1) : currentLevel;
    }
}
