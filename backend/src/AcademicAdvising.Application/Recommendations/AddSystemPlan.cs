using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Registration;
using FluentValidation;

namespace AcademicAdvising.Application.Recommendations;

/// <summary>
/// Puts the system's plan into a draft as it is, also when the student has an improvement plan (DEC-25). It
/// confirms nothing (BR-REC-07).
/// </summary>
/// <param name="RequestId">The draft.</param>
/// <param name="RecommendationSetId">The plan that the user saw.</param>
/// <param name="RowVersion">The version of the draft that the user saw.</param>
public sealed record AddSystemPlan(int RequestId, int RecommendationSetId, byte[] RowVersion);

public sealed record SkippedCourseView(string CourseCode, string Reason);

/// <param name="Added">The codes of the added courses, the most important first.</param>
/// <param name="Skipped">The courses of the plan that were there already.</param>
/// <param name="Validation">What the rules say about the whole draft now.</param>
/// <param name="RowVersion">Send it back with the next change.</param>
public sealed record AddedPlanView(
    int RequestId, RequestStatus Status, IReadOnlyList<string> Added, IReadOnlyList<SkippedCourseView> Skipped,
    int? TotalCredits, IReadOnlyList<RequestItemView> Items, ValidationView Validation, byte[] RowVersion);

internal sealed class AddSystemPlanValidator : AbstractValidator<AddSystemPlan>
{
    public AddSystemPlanValidator()
    {
        RuleFor(r => r.RecommendationSetId).GreaterThan(0).WithName("الخطة المقترحة");
        RuleFor(r => r.RowVersion).NotEmpty().WithName("نسخة الطلب");
    }
}

internal sealed class AddSystemPlanHandler(
    RequestEditor editor, IRegistrationReader reader, IRecommendationRepository recommendations)
    : ICommandHandler<AddSystemPlan, AddedPlanView>
{
    public async Task<Result<AddedPlanView>> HandleAsync(AddSystemPlan command, CancellationToken cancellationToken)
    {
        var added = new List<string>();
        var skipped = new List<SkippedCourseView>();
        var changed = await editor.ChangeAsync(command.RequestId, command.RowVersion, async (request, _, token) =>
        {
            var plan = await recommendations.GetActiveAsync(request.StudentId, request.SemesterId, token);
            if (plan?.SetId != command.RecommendationSetId)
            {
                return Error.Conflict("تغيرت الخطة المقترحة. راجعها ثم أضفها مرة أخرى", "PLAN_CHANGED");
            }

            // In the add/drop week the draft is the whole semester, so a registered course belongs in it.
            var registered = request.Period.PeriodType == PeriodType.AddDrop
                ? new Dictionary<int, byte>()
                : await reader.GetRegisteredCreditsAsync(request.StudentId, request.SemesterId, token);
            var courses = await reader.GetCoursesAsync(
                request.StudentId, request.Semester, [.. plan.Items.Select(i => i.CourseId)], token);
            foreach (var item in plan.Items.OrderBy(i => i.Priority))
            {
                var code = courses[item.CourseId].Code;
                if (request.Items.Any(i => i.CourseId == item.CourseId))
                {
                    skipped.Add(new(code, "موجود في المسودة"));
                }
                else if (registered.ContainsKey(item.CourseId))
                {
                    skipped.Add(new(code, "مسجل بالفعل في هذا الفصل"));
                }
                else
                {
                    request.AddCourse(item.CourseId, item.RecItemId);
                    added.Add(code);
                }
            }

            return null;
        }, cancellationToken);
        return changed is { IsSuccess: true, Value: var view }
            ? new AddedPlanView(view.RequestId, view.Status, added, skipped, view.Validation.TotalCredits, view.Items,
                view.Validation, view.RowVersion)
            : changed.Error!;
    }
}
