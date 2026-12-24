using AcademicAdvising.Domain.Improvement;
using FluentValidation;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <param name="ActionType">The kind of step.</param>
/// <param name="ReasonText">Why, as the student reads it.</param>
/// <param name="CourseId">Optional, unless the step changes a course.</param>
/// <param name="TargetSemesterId">Optional, unless the step changes a course.</param>
/// <param name="ChangeType">The difference from the system's plan for that semester.</param>
public sealed record PlanStep(
    ImprovementAction? ActionType, string? ReasonText, int? CourseId = null, int? TargetSemesterId = null,
    PlanChange? ChangeType = null);

/// <summary>What the advisor writes, in a new plan and in a changed one.</summary>
public interface IPlanContent
{
    string? Goals { get; }
    string? Rationale { get; }
    DateOnly? StartDate { get; }
    DateOnly? TargetDate { get; }
    IReadOnlyList<PlanStep>? Items { get; }
}

internal static class PlanContentRules
{
    public static void CheckContent<T>(this AbstractValidator<T> validator) where T : IPlanContent
    {
        // The column of the goals has no limit. This one only keeps a single request from filling the database.
        validator.RuleFor(r => r.Goals).NotEmpty().MaximumLength(4000).WithName("الأهداف");
        validator.RuleFor(r => r.Rationale).MaximumLength(1000).WithName("سبب الخطة");
        validator.RuleFor(r => r.StartDate).NotNull().WithName("تاريخ البداية");
        validator.RuleFor(r => r.TargetDate).GreaterThanOrEqualTo(r => r.StartDate)
            .When(r => r.StartDate is not null && r.TargetDate is not null).WithName("الموعد المستهدف");
        validator.RuleFor(r => r.Items).NotEmpty().Must(items => items is null || items.Count <= 50)
            .WithMessage("خطوات الخطة مطلوبة، وعددها 50 على الأكثر").WithName("الخطوات");
        validator.RuleForEach(r => r.Items).NotNull().SetValidator(new StepValidator());
    }

    public static List<PlanStep> Steps(this IPlanContent content) =>
        [.. content.Items!.Select(s => s with { ReasonText = s.ReasonText!.Trim() })];

    public static List<PlanStep> Steps(this ImprovementPlan plan) =>
    [
        .. plan.Items.OrderBy(i => i.PlanItemId)
            .Select(i => new PlanStep(i.ActionType, i.ReasonText, i.CourseId, i.TargetSemesterId, i.ChangeType)),
    ];

    public static List<PlanStep> Steps(this ImprovementPlanView plan) =>
    [
        .. plan.Items.Select(i => new PlanStep(i.ActionType, i.ReasonText, i.CourseId, i.TargetSemesterId, i.ChangeType)),
    ];

    private sealed class StepValidator : AbstractValidator<PlanStep>
    {
        public StepValidator()
        {
            RuleFor(s => s.ActionType).NotNull().IsInEnum().WithName("نوع الخطوة");
            RuleFor(s => s.ReasonText).NotEmpty().MaximumLength(300).WithName("سبب الخطوة");
            RuleFor(s => s.ChangeType).IsInEnum().WithName("نوع التغيير");
            When(s => s.ChangeType is not null, () =>
            {
                RuleFor(s => s.CourseId).NotNull().WithName("المقرر");
                RuleFor(s => s.TargetSemesterId).NotNull().WithName("الفصل المستهدف");
            });
        }
    }
}
