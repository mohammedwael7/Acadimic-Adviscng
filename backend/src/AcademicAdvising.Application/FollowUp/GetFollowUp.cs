using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Domain.Risk;
using FluentValidation;

namespace AcademicAdvising.Application.FollowUp;

/// <param name="StudentId">A student id, or "me".</param>
/// <param name="IsOpen">True lists the active risks only. Null adds the resolved ones, which stay as history.</param>
public sealed record GetRisks(string StudentId, bool? IsOpen = null);

/// <param name="RiskId">The id.</param>
/// <param name="Type">The type of risk.</param>
/// <param name="CourseId">The course, when the risk is about one.</param>
/// <param name="SemesterId">The semester it was found in.</param>
/// <param name="Severity">Low, Medium or High.</param>
/// <param name="Status">New, Ongoing, Escalated or Resolved.</param>
/// <param name="Reason">Why, in Arabic.</param>
/// <param name="NextStep">What the student can do.</param>
/// <param name="MetricName">What was measured, such as CGPA.</param>
/// <param name="MetricValue">Its value at the last check.</param>
/// <param name="DetectedAt">When it was found.</param>
/// <param name="ResolvedAt">When it ended.</param>
public sealed record RiskItem(
    long RiskId, RiskType Type, int? CourseId, int SemesterId, RiskSeverity Severity, RiskStatus Status, string Reason,
    string? NextStep, string? MetricName, decimal? MetricValue, DateTime DetectedAt, DateTime? ResolvedAt);

internal sealed class GetRisksValidator : AbstractValidator<GetRisks>
{
    public GetRisksValidator() => RuleFor(q => q.StudentId).NotEmpty().WithName("رقم الطالب");
}

internal sealed class GetRisksHandler(IStudentScope scope, IRiskRepository risks)
    : IQueryHandler<GetRisks, IReadOnlyList<RiskItem>>
{
    public async Task<Result<IReadOnlyList<RiskItem>>> HandleAsync(
        GetRisks request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.StudentId, cancellationToken);
        if (!student.IsSuccess)
        {
            return student.Error!;
        }

        var found = await risks.GetForStudentAsync(student.Value, request.IsOpen, cancellationToken);
        return found.Select(r => new RiskItem(
            r.RiskId, r.RiskType, int.TryParse(r.ScopeKey, out var course) ? course : null, r.SemesterId, r.Severity,
            r.Status, r.ReasonText, r.RecommendedNextStep, r.MetricName, r.MetricValue, r.DetectedAt, r.ResolvedAt))
            .ToList();
    }
}

/// <param name="StudentId">A student id, or "me".</param>
public sealed record GetWarnings(string StudentId);

/// <param name="WarningId">The id.</param>
/// <param name="Number">1 or 2 (Art. 22).</param>
/// <param name="SemesterId">The semester it was issued in.</param>
/// <param name="Reason">LowCgpa or Other.</param>
/// <param name="CgpaAtIssue">Null when there is none, or when the student may not see it yet.</param>
/// <param name="Status">Active, Resolved or Cancelled.</param>
/// <param name="IssuedBySystem">False for a warning that a person issued.</param>
/// <param name="IssuedAt">When it was issued.</param>
/// <param name="ResolvedAt">When it ended.</param>
/// <param name="ResolutionNote">Why it ended.</param>
public sealed record WarningItem(
    int WarningId, byte Number, int SemesterId, WarningReason Reason, decimal? CgpaAtIssue, WarningStatus Status,
    bool IssuedBySystem, DateTime IssuedAt, DateTime? ResolvedAt, string? ResolutionNote);

internal sealed class GetWarningsValidator : AbstractValidator<GetWarnings>
{
    public GetWarningsValidator() => RuleFor(q => q.StudentId).NotEmpty().WithName("رقم الطالب");
}

internal sealed class GetWarningsHandler(IStudentScope scope, IRequestContext context, IRiskRepository risks)
    : IQueryHandler<GetWarnings, IReadOnlyList<WarningItem>>
{
    public async Task<Result<IReadOnlyList<WarningItem>>> HandleAsync(
        GetWarnings request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.StudentId, cancellationToken);
        if (!student.IsSuccess)
        {
            return student.Error!;
        }

        // A low CGPA warning reveals the result of its semester, so a student sees it once that is published.
        var isStudent = context.Roles.Contains(RoleName.Student);
        var rows = await risks.GetWarningsAsync(student.Value, cancellationToken);
        return rows
            .Where(r => !isStudent || r.IsCgpaPublished || r.Warning.ReasonCode != WarningReason.LowCgpa)
            .Select(r => new WarningItem(
                r.Warning.WarningId, r.Warning.WarningNumber, r.Warning.SemesterId, r.Warning.ReasonCode,
                isStudent && !r.IsCgpaPublished ? null : r.Warning.CgpaAtIssue, r.Warning.Status,
                r.Warning.IssuedByUserId is null, r.Warning.IssuedAt, r.Warning.ResolvedAt, r.Warning.ResolutionNote))
            .ToList();
    }
}
