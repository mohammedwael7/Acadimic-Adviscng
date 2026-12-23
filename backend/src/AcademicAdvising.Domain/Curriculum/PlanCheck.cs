namespace AcademicAdvising.Domain.Curriculum;

/// <param name="Code">The course key.</param>
/// <param name="CreditHours">The course's hours in this plan.</param>
/// <param name="Category">The code of its requirement category.</param>
/// <param name="Level">Null only for a university requirement, which can be taken at any level.</param>
/// <param name="Term">1 or 2, or null together with the level.</param>
/// <param name="Group">The name of its elective group, or null for a required course.</param>
/// <param name="UnknownPrerequisites">Prerequisite codes that the regulations never define.</param>
public sealed record PlannedCourse(
    string Code, byte CreditHours, string Category, byte? Level, byte? Term, string? Group,
    string? UnknownPrerequisites = null);

/// <summary>The course needs at least one of the others.</summary>
public sealed record PlannedPrerequisite(string Course, IReadOnlyList<string> OneOf);

public sealed record PlannedGroup(string Name, byte RequiredCredits, byte? RequiredCourses);

public sealed record PlanContent(
    IReadOnlyList<PlannedCourse> Courses, IReadOnlyList<PlannedGroup> Groups,
    IReadOnlyDictionary<string, int> Requirements, int TotalCredits,
    IReadOnlyList<PlannedPrerequisite> Prerequisites);

/// <summary>
/// Checks a whole study plan before it becomes active. A plan is typed from the regulations by hand, and a
/// forgotten course or a wrong hour would later block a student from graduating.
/// </summary>
public static class PlanCheck
{
    /// <summary>Everything wrong with the plan. Empty means that it can be used.</summary>
    /// <param name="plan">The plan.</param>
    /// <param name="officialCredits">The hours that the regulations give for this kind of plan (Art. 9).</param>
    /// <param name="maxTermCredits">The highest allowed load of a term (Art. 14).</param>
    public static IReadOnlyList<string> Problems(
        PlanContent plan, int officialCredits, int maxTermCredits) =>
    [
        .. Totals(plan, officialCredits),
        .. Courses(plan),
        .. Groups(plan),
        .. Categories(plan),
        .. Terms(plan, maxTermCredits),
        .. Order(plan),
    ];

    private static IEnumerable<string> Totals(PlanContent plan, int officialCredits)
    {
        if (plan.TotalCredits != officialCredits)
        {
            yield return $"The plan says {plan.TotalCredits} hours, and the regulations say {officialCredits}.";
        }

        var required = plan.Requirements.Values.Sum();
        if (required != officialCredits)
        {
            yield return $"The requirements add up to {required} hours instead of {officialCredits}.";
        }
    }

    private static IEnumerable<string> Courses(PlanContent plan)
    {
        foreach (var repeated in plan.Courses.GroupBy(c => c.Code).Where(g => g.Count() > 1))
        {
            yield return $"Course {repeated.Key} appears more than once.";
        }

        foreach (var course in plan.Courses)
        {
            if (!plan.Requirements.ContainsKey(course.Category))
            {
                yield return $"Course {course.Code} is in category {course.Category}, which has no requirement.";
            }

            if (course.Group is not null && plan.Groups.All(g => g.Name != course.Group))
            {
                yield return $"Course {course.Code} is in group '{course.Group}', which is not defined.";
            }

            if (course.Category != CurriculumMap.UniversityCategory && (course.Level is null || course.Term is null))
            {
                yield return $"Course {course.Code} needs a level and a term.";
            }
        }
    }

    private static IEnumerable<string> Groups(PlanContent plan)
    {
        foreach (var group in plan.Groups)
        {
            var courses = plan.Courses.Where(c => c.Group == group.Name).ToList();
            var credits = courses.Sum(c => c.CreditHours);
            if (credits < group.RequiredCredits)
            {
                yield return
                    $"Group '{group.Name}' needs {group.RequiredCredits} hours, and its courses give only {credits}.";
            }

            if (courses.Count < group.RequiredCourses)
            {
                yield return $"Group '{group.Name}' needs {group.RequiredCourses} courses and has only {courses.Count}.";
            }

            // The level and category calculations treat a group as one unit.
            if (courses.DistinctBy(c => (c.Category, c.Level, c.Term)).Count() > 1)
            {
                yield return $"Group '{group.Name}' mixes categories, levels or terms.";
            }
        }
    }

    private static IEnumerable<string> Categories(PlanContent plan)
    {
        foreach (var (category, required) in plan.Requirements)
        {
            var credits = HoursToStudy(plan, c => c.Category == category);
            if (credits != required)
            {
                yield return $"{category}: the courses give {credits} hours, and the requirement is {required}.";
            }
        }
    }

    private static IEnumerable<string> Terms(PlanContent plan, int maxTermCredits)
    {
        foreach (var term in plan.Courses.Where(c => c.Level is not null).Select(c => (c.Level, c.Term)).Distinct())
        {
            var credits = HoursToStudy(plan, c => (c.Level, c.Term) == term);
            if (credits > maxTermCredits)
            {
                yield return
                    $"Level {term.Level}, term {term.Term} has {credits} hours, and the limit is {maxTermCredits}.";
            }
        }
    }

    // A course outside the plan could be passed before it, such as a Level 1 course for the plan of a program.
    private static IEnumerable<string> Order(PlanContent plan)
    {
        var positions = plan.Courses.Where(c => c.Level is not null && c.Term is not null)
            .DistinctBy(c => c.Code).ToDictionary(c => c.Code, c => (c.Level!.Value * 10) + c.Term!.Value);
        foreach (var (course, oneOf) in plan.Prerequisites)
        {
            if (positions.TryGetValue(course, out var position)
                && oneOf.All(code => positions.TryGetValue(code, out var other) && other >= position))
            {
                yield return
                    $"Course {course} comes before or together with its prerequisite {string.Join('|', oneOf)}.";
            }
        }
    }

    // A student takes every required course, and only the required hours of each choice.
    private static int HoursToStudy(PlanContent plan, Func<PlannedCourse, bool> isIncluded)
    {
        var included = plan.Courses.Where(isIncluded).ToList();
        var groups = included.Select(c => c.Group).Distinct().ToHashSet();
        return included.Where(c => c.Group is null).Sum(c => c.CreditHours)
            + plan.Groups.Where(g => groups.Contains(g.Name)).Sum(g => g.RequiredCredits);
    }
}
