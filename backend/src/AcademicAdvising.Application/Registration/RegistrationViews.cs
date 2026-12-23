using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Registration;
using AcademicAdvising.Domain.Registration.Rules;

namespace AcademicAdvising.Application.Registration;

/// <param name="MinCredits">The general limit. The limits of one student come with the eligible courses.</param>
public sealed record PeriodView(
    int PeriodId, int SemesterId, string AcademicYear, Term Term, PeriodType PeriodType, DateTime OpensAt,
    DateTime ClosesAt, int MinCredits, int MaxCredits, int? MaxCourses);

/// <param name="CourseCode">Null when the rule is about the whole request.</param>
public sealed record RuleResultView(string RuleCode, ValidationSeverity Severity, string? CourseCode, string Message)
{
    internal static RuleResultView From(RuleFinding finding, RegistrationFacts facts) => new(
        finding.RuleCode, finding.Severity,
        finding.CourseId is { } id ? facts.Courses.GetValueOrDefault(id)?.Code : null, finding.Message);
}

/// <param name="CanConfirm">False once the request is confirmed or cancelled.</param>
/// <param name="TotalCredits">The student's whole semester, with what was registered before.</param>
/// <param name="MinCredits">Null once the request is confirmed or cancelled.</param>
/// <param name="MaxCredits">Null once the request is confirmed or cancelled.</param>
/// <param name="Results">Every rule in its order, the passed ones too.</param>
public sealed record ValidationView(
    bool CanConfirm, int? TotalCredits, int? MinCredits, int? MaxCredits, IReadOnlyList<RuleResultView> Results)
{
    internal static ValidationView From(RegistrationCheck check, RegistrationFacts facts)
    {
        var (min, max) = CreditLimits.Of(facts);
        return new(check.CanConfirm, check.TotalCredits, min, max,
            [.. check.Findings.Select(f => RuleResultView.From(f, facts))]);
    }
}

/// <param name="FromRecommendation">It came from the button of the recommended plan.</param>
public sealed record RequestItemView(
    int CourseId, string CourseCode, string TitleAr, byte CreditHours, bool FromRecommendation);

/// <param name="RowVersion">Send it back with the next change.</param>
public sealed record RequestView(
    int RequestId, int StudentId, int SemesterId, int PeriodId, PeriodType PeriodType, RequestStatus Status,
    RequestMode Mode, DateTime? ConfirmedAt, IReadOnlyList<RequestItemView> Items, ValidationView Validation,
    byte[] RowVersion);
