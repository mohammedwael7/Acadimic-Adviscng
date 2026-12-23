using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.Curriculum;

namespace AcademicAdvising.Domain.Registration.Rules;

/// <param name="Type">The kind of period.</param>
/// <param name="IsOpen">Whether it is open at this moment.</param>
/// <param name="MinCredits">Null means the value in AcademicRules.</param>
/// <param name="MaxCredits">Null means the value in AcademicRules.</param>
/// <param name="MaxCourses">Null means no limit.</param>
public sealed record PeriodFacts(
    PeriodType Type, bool IsOpen, byte? MinCredits = null, byte? MaxCredits = null, byte? MaxCourses = null);

/// <param name="OfferingId">The offering.</param>
/// <param name="SeatsLeft">Null means no limit.</param>
/// <param name="OnlyForRetake">In the summer, only students who failed the course may take it.</param>
public sealed record OfferFacts(int OfferingId, int? SeatsLeft, bool OnlyForRetake);

/// <param name="CourseId">The course.</param>
/// <param name="Code">Its code, for the messages.</param>
/// <param name="Title">Its Arabic title.</param>
/// <param name="CreditHours">Its hours in the student's plan, or in the catalog when it is outside the plan.</param>
/// <param name="Offer">Null when it is not offered in the semester.</param>
/// <param name="Prerequisites">
/// What the student's plan requires before it. One course of every group must be passed.
/// </param>
/// <param name="UnknownPrerequisites">Codes that the regulations print but never define, so nobody can check them.</param>
public sealed record CourseFacts(
    int CourseId, string Code, string Title, byte CreditHours, OfferFacts? Offer,
    IReadOnlyList<IReadOnlyList<int>> Prerequisites, string? UnknownPrerequisites = null);

/// <summary>
/// Everything the registration rules need to know about one student in one semester. The rules read nothing by
/// themselves, so registration and recommendations get the same answers from the same facts.
/// </summary>
public sealed record RegistrationFacts
{
    public required Term Term { get; init; }

    /// <summary>Null when no period was opened for the semester.</summary>
    public required PeriodFacts? Period { get; init; }

    public required byte AcademicLevel { get; init; }
    public required bool HasAdvisor { get; init; }

    /// <summary>Null until the student has a closed semester.</summary>
    public required decimal? Cgpa { get; init; }

    public required StandingCode? Standing { get; init; }
    public required RuleSet Rules { get; init; }
    public required CurriculumMap Curriculum { get; init; }

    /// <summary>The courses of the plan, the requested ones and their prerequisites.</summary>
    public required IReadOnlyDictionary<int, CourseFacts> Courses { get; init; }

    public required IReadOnlySet<int> PassedCourseIds { get; init; }

    /// <summary>Courses with a failing result. Some may have been passed later.</summary>
    public required IReadOnlySet<int> FailedCourseIds { get; init; }

    /// <summary>
    /// Courses taken before this semester without a published result. The rules use such a result, but no message
    /// may reveal it.
    /// </summary>
    public IReadOnlySet<int> AwaitedCourseIds { get; init; } = new HashSet<int>();

    /// <summary>What the student already holds in this semester, with its hours.</summary>
    public required IReadOnlyDictionary<int, byte> RegisteredCredits { get; init; }

    /// <summary>The council's exceptions that work now, or that a registered course of this semester relies on.</summary>
    public required IReadOnlyList<RuleOverride> Overrides { get; init; }

    /// <summary>The system's plan and the active improvement plan. Null when there is no recommendation.</summary>
    public IReadOnlySet<int>? SuggestedCourseIds { get; init; }

    public RuleOverride? OverrideOf(string ruleCode) => Overrides.FirstOrDefault(o => o.RuleCode == ruleCode);

    /// <summary>The code of a course, for a message.</summary>
    internal string CodeOf(int courseId) =>
        Courses.TryGetValue(courseId, out var course) ? course.Code : $"#{courseId}";

    /// <summary>Prerequisite groups for a message: the alternatives of a group are joined by "or".</summary>
    internal string CodesOf(IEnumerable<IReadOnlyList<int>> groups) =>
        string.Join("، ", groups.Select(oneOf => string.Join(" أو ", oneOf.Select(CodeOf))));
}
