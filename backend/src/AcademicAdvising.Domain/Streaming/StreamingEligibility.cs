using AcademicAdvising.Domain.AcademicPolicy;

namespace AcademicAdvising.Domain.Streaming;

/// <summary>What a student has passed of Level 1, without university requirements.</summary>
public sealed record Level1Progress(int Courses, int Credits)
{
    public static readonly Level1Progress None = new(0, 0);
}

/// <summary>
/// Whether a student can be streamed: enough Level 1 courses or enough hours (Art. 11-2). The two numbers are
/// the ones that move a student to Level 2 (Art. 10), so both articles read the same rules.
/// </summary>
public sealed record StreamingEligibility(
    int PassedCourses, int PassedCredits, int RequiredCourses, int RequiredCredits)
{
    public bool IsEligible => PassedCourses >= RequiredCourses || PassedCredits >= RequiredCredits;

    public static StreamingEligibility Of(Level1Progress progress, RuleSet rules) => new(
        progress.Courses, progress.Credits, rules.Int(AcademicRuleCodes.Level2MinCourses),
        rules.Int(AcademicRuleCodes.Level2MinCredits));
}
