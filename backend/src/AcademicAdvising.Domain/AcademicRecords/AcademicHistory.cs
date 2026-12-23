using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.AcademicRecords;

/// <summary>One closed semester of a student, with the rules that applied in it.</summary>
public sealed record SemesterResults(int SemesterId, Term Term, RuleSet Rules, IReadOnlyList<CourseResult> Results);

public sealed record SemesterOutcome(int SemesterId, SemesterFigures Figures, bool DismissalRisk);

/// <summary>
/// Recalculates a student's semesters from the first to the last. Each one depends on the ones before it
/// (CGPA, level, standing), so a corrected old grade reaches every later figure.
/// </summary>
public static class AcademicHistory
{
    private const byte FirstLevel = 1;

    /// <param name="curriculum">The student's plans.</param>
    /// <param name="semesters">Closed semesters, oldest first. One without results gives no outcome.</param>
    public static IReadOnlyList<SemesterOutcome> Calculate(
        CurriculumMap curriculum, IEnumerable<SemesterResults> semesters)
    {
        var outcomes = new List<SemesterOutcome>();
        var allResults = new List<CourseResult>();
        var level = FirstLevel;
        StandingCode? standing = null;

        foreach (var semester in semesters.Where(s => s.Results.Count > 0))
        {
            allResults.AddRange(semester.Results);
            var term = GpaCalculator.Semester(semester.Results);
            var total = GpaCalculator.Cumulative(allResults, semester.Rules);
            var passed = allResults.Where(r => r.Passed).Select(r => r.CourseId).ToHashSet();
            level = LevelCalculator.AfterSemester(level, curriculum, passed, semester.Rules);
            var result = StandingCalculator.AfterSemester(total.Gpa, standing, semester.Term, semester.Rules);
            standing = result.Standing;
            outcomes.Add(new(
                semester.SemesterId,
                new(term.Gpa, total.Gpa, term.AttemptedCredits, term.EarnedCredits, total.AttemptedCredits,
                    total.EarnedCredits, level, result.Standing),
                result.DismissalRisk));
        }

        return outcomes;
    }
}
