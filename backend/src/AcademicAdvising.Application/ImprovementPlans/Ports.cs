using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Improvement;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <param name="CourseCode">Null for a step without a course.</param>
/// <param name="ChangeType">Added to or Removed from the system's plan. Null for a step that changes no course.</param>
public sealed record PlanItemView(
    int PlanItemId, ImprovementAction ActionType, int? CourseId, string? CourseCode, string? CourseTitleAr,
    int? TargetSemesterId, string? TargetAcademicYear, Term? TargetTerm, string ReasonText, PlanChange? ChangeType);

public sealed record ImprovementPlanView(
    int ImprovementPlanId, int StudentId, int AdvisorId, string AdvisorName, ImprovementPlanStatus Status, long? RiskId,
    int? WarningId, string? Rationale, string Goals, DateOnly StartDate, DateOnly? TargetDate, DateTime CreatedAt,
    DateTime? UpdatedAt, DateTime? ClosedAt, string? OutcomeNote, IReadOnlyList<PlanItemView> Items);

public interface IImprovementPlanRepository
{
    /// <summary>The active plan first, then the newest.</summary>
    Task<IReadOnlyList<ImprovementPlanView>> ListAsync(int studentId, CancellationToken cancellationToken = default);

    Task<ImprovementPlanView?> FindAsync(int planId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads the plan with its steps and student, and keeps other requests from changing it until the transaction
    /// ends.
    /// </summary>
    Task<ImprovementPlan?> GetForUpdateAsync(int planId, CancellationToken cancellationToken = default);

    Task<bool> HasActiveAsync(int studentId, CancellationToken cancellationToken = default);

    Task<bool> IsOpenRiskAsync(long riskId, int studentId, CancellationToken cancellationToken = default);

    void Add(ImprovementPlan plan);

    void Add(AuditLog entry);
}
