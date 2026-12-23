namespace AcademicAdvising.Domain.Curriculum;

/// <param name="CourseId">The course.</param>
/// <param name="Level">Null for a course without a fixed level, such as a university requirement.</param>
/// <param name="CreditHours">The course's hours in the plan.</param>
/// <param name="Category">The code of its requirement category.</param>
/// <param name="ElectiveGroupId">Null for a required course.</param>
public sealed record CurriculumCourse(
    int CourseId, byte? Level, byte CreditHours, string Category, int? ElectiveGroupId);

public sealed record CurriculumGroup(int ElectiveGroupId, byte RequiredCredits, byte? RequiredCourses);

/// <summary>
/// Everything one student has to study: the division plan together with the program plan, once there is one.
/// </summary>
/// <param name="Courses">The courses of the plans.</param>
/// <param name="Groups">The choices inside the plans.</param>
/// <param name="RequiredCredits">The minimum hours of each category code.</param>
public sealed record CurriculumMap(
    IReadOnlyList<CurriculumCourse> Courses, IReadOnlyList<CurriculumGroup> Groups,
    IReadOnlyDictionary<string, int> RequiredCredits)
{
    public const string UniversityCategory = "UNIV";

    /// <summary>The courses that decide the level. University requirements never do (Art. 10).</summary>
    public IEnumerable<CurriculumCourse> OfLevel(int level) =>
        Courses.Where(c => c.Level == level && c.Category != UniversityCategory);

    /// <summary>All required courses are passed, and every choice of the level is filled.</summary>
    public bool IsLevelComplete(int level, IReadOnlySet<int> passedCourseIds)
    {
        var courses = OfLevel(level).ToList();
        return courses.Count > 0
            && courses.Where(c => c.ElectiveGroupId is null).All(c => passedCourseIds.Contains(c.CourseId))
            && courses.Where(c => c.ElectiveGroupId is not null).GroupBy(c => c.ElectiveGroupId)
                .All(choice => IsFilled(Groups.Single(g => g.ElectiveGroupId == choice.Key),
                    [.. choice.Where(c => passedCourseIds.Contains(c.CourseId))]));
    }

    internal static bool IsFilled(CurriculumGroup group, IReadOnlyCollection<CurriculumCourse> passed) =>
        passed.Sum(c => c.CreditHours) >= group.RequiredCredits && passed.Count >= (group.RequiredCourses ?? 0);
}
