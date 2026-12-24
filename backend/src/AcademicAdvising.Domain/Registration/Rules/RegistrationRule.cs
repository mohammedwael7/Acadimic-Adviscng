namespace AcademicAdvising.Domain.Registration.Rules;

/// <param name="RuleCode">A code of <see cref="RegistrationRuleCodes"/>.</param>
/// <param name="Severity">Only a Fail blocks the confirmation.</param>
/// <param name="Message">Arabic, for the student.</param>
/// <param name="CourseId">Null when the finding is about the whole request.</param>
public sealed record RuleFinding(string RuleCode, ValidationSeverity Severity, string Message, int? CourseId = null);

/// <summary>One rule of the registration. It returns what is wrong, and nothing when all is well.</summary>
internal abstract class RegistrationRule(string code)
{
    public string Code { get; } = code;

    public abstract IEnumerable<RuleFinding> Check(RegistrationChange change);

    protected RuleFinding Fail(string message, int? courseId = null) =>
        new(Code, ValidationSeverity.Fail, message, courseId);

    /// <summary>
    /// A refusal that follows from the results of some courses. While one of them is not published, the student
    /// only learns that the course is already registered, or not available when the result is of another course.
    /// </summary>
    protected RuleFinding FailBecauseOf(
        IEnumerable<int> resultsOf, RegistrationFacts facts, string message, int courseId) =>
        !resultsOf.Any(facts.AwaitedCourseIds.Contains) ? Fail(message, courseId)
            : facts.AwaitedCourseIds.Contains(courseId)
                ? Awaiting(facts, courseId)
                : new(RegistrationRuleCodes.NotAvailableNow, ValidationSeverity.Fail,
                    $"المقرر {facts.CodeOf(courseId)} غير متاح للتسجيل حاليًا", courseId);

    /// <summary>One wording for every rule, so that a course is named once.</summary>
    protected static RuleFinding Awaiting(RegistrationFacts facts, int courseId) => new(
        RegistrationRuleCodes.AlreadyRegistered, ValidationSeverity.Fail,
        $"المقرر {facts.CodeOf(courseId)} مسجل بالفعل", courseId);
}
