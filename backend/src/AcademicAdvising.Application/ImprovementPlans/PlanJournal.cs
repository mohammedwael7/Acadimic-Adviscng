using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Improvement;
using AcademicAdvising.Domain.Notifications;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>Records every change of a plan and tells the student about it, together with the change (BR-IMP-04).</summary>
internal sealed class PlanJournal(
    IImprovementPlanRepository plans, INotifier notifier, IRequestContext context, TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The plan as text, for the audit entry.</summary>
    public static string Snapshot(ImprovementPlan plan) => JsonSerializer.Serialize(new
    {
        plan.Status,
        plan.Goals,
        plan.Rationale,
        plan.StartDate,
        plan.TargetDate,
        plan.OutcomeNote,
        Items = plan.Steps(),
    }, Json);

    public Task CreatedAsync(ImprovementPlan plan, int studentUserId, CancellationToken cancellationToken) =>
        RecordAsync("IMPROVEMENT_PLAN_CREATED", plan, studentUserId, null, "خطة تحسين جديدة",
            "كتب مرشدك الأكاديمي خطة تحسين لك. افتح المقررات الموصى بها لعرضها.", cancellationToken);

    public Task ChangedAsync(
        ImprovementPlan plan, int studentUserId, string before, CancellationToken cancellationToken) =>
        RecordAsync("IMPROVEMENT_PLAN_CHANGED", plan, studentUserId, before, "تغيرت خطة التحسين",
            "عدّل مرشدك الأكاديمي خطة التحسين. افتح المقررات الموصى بها لعرضها.", cancellationToken);

    public Task ClosedAsync(
        ImprovementPlan plan, int studentUserId, string before, CancellationToken cancellationToken) =>
        RecordAsync("IMPROVEMENT_PLAN_CLOSED", plan, studentUserId, before,
            plan.Status == ImprovementPlanStatus.Completed ? "اكتملت خطة التحسين" : "أُلغيت خطة التحسين",
            "أغلق مرشدك الأكاديمي خطة التحسين وكتب النتيجة.", cancellationToken);

    public Task CorrectedAsync(
        ImprovementPlan plan, int studentUserId, string before, CancellationToken cancellationToken) =>
        RecordAsync("IMPROVEMENT_PLAN_CORRECTED", plan, studentUserId, before, "تغيرت نتيجة خطة التحسين",
            "صحح مرشدك الأكاديمي نتيجة خطة تحسين مغلقة.", cancellationToken);

    private async Task RecordAsync(
        string action, ImprovementPlan plan, int studentUserId, string? before, string title, string body,
        CancellationToken cancellationToken)
    {
        plans.Add(new AuditLog(
            context.RequiredUserId(), action, nameof(ImprovementPlan), $"{plan.ImprovementPlanId}",
            AuditCategory.PlanChange, clock.GetUtcNow().UtcDateTime, studentUserId,
            correlationId: context.CorrelationId, oldValues: before, newValues: Snapshot(plan),
            ipAddress: context.IpAddress));
        await notifier.NotifyAsync(studentUserId,
            new(action, NotificationCategory.ImprovementPlan, title, body, RiskId: plan.RiskId,
                RelatedEntity: nameof(ImprovementPlan), RelatedEntityId: plan.ImprovementPlanId), cancellationToken);
    }
}
