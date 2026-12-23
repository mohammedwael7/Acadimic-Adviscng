using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.Registration.Rules;

/// <summary>
/// What a list of courses would do to the student's semester. In the add/drop week the list is the whole
/// semester, so a missing course is dropped. In every other period the list only adds.
/// </summary>
internal sealed class RegistrationChange
{
    public RegistrationChange(RegistrationFacts facts, IEnumerable<int> requestedCourseIds)
    {
        Facts = facts;
        Requested = [.. requestedCourseIds.Distinct()];
        var isWholeList = facts.Period?.Type == PeriodType.AddDrop;
        var registered = facts.RegisteredCredits;
        Repeated = isWholeList ? [] : [.. Requested.Where(registered.ContainsKey)];
        Added = [.. Requested.Where(c => !registered.ContainsKey(c))];
        Dropped = isWholeList ? [.. registered.Keys.Except(Requested)] : [];
        Semester = [.. registered.Keys.Except(Dropped), .. Added];
        TotalCredits = Semester.Sum(c => registered.TryGetValue(c, out var hours)
            ? hours
            : facts.Courses.GetValueOrDefault(c)?.CreditHours ?? 0);
    }

    public RegistrationFacts Facts { get; }
    public IReadOnlyList<int> Requested { get; }

    /// <summary>Requested although already registered.</summary>
    public IReadOnlyList<int> Repeated { get; }

    public IReadOnlyList<int> Added { get; }
    public IReadOnlyList<int> Dropped { get; }

    /// <summary>Every course of the student's semester after the change.</summary>
    public IReadOnlyList<int> Semester { get; }

    public int TotalCredits { get; }

    /// <summary>The added courses that are in the student's plan.</summary>
    public IEnumerable<CurriculumCourse> AddedFromPlan =>
        from id in Added
        let course = Facts.Curriculum.Courses.FirstOrDefault(c => c.CourseId == id)
        where course is not null
        select course;

    /// <summary>The prerequisite groups of a course of which the student has passed no course.</summary>
    public IReadOnlyList<IReadOnlyList<int>> MissingPrerequisites(int courseId) =>
        [.. (Facts.Courses.GetValueOrDefault(courseId)?.Prerequisites ?? [])
            .Where(oneOf => !oneOf.Any(Facts.PassedCourseIds.Contains))];
}
