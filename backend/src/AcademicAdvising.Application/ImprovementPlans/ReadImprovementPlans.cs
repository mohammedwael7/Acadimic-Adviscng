using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using FluentValidation;

namespace AcademicAdvising.Application.ImprovementPlans;

/// <summary>
/// The plans of a student, the closed ones too. A plan has no draft state, so the student sees it from the moment
/// the advisor saves it.
/// </summary>
/// <param name="StudentId">A student id, or "me".</param>
public sealed record ListImprovementPlans(string StudentId);

internal sealed class ListImprovementPlansValidator : AbstractValidator<ListImprovementPlans>
{
    public ListImprovementPlansValidator() => RuleFor(q => q.StudentId).NotEmpty().WithName("رقم الطالب");
}

internal sealed class ListImprovementPlansHandler(IStudentScope scope, IImprovementPlanRepository plans)
    : IQueryHandler<ListImprovementPlans, IReadOnlyList<ImprovementPlanView>>
{
    public async Task<Result<IReadOnlyList<ImprovementPlanView>>> HandleAsync(
        ListImprovementPlans request, CancellationToken cancellationToken)
    {
        var student = await scope.ResolveAsync(request.StudentId, cancellationToken);
        return student.IsSuccess ? (await plans.ListAsync(student.Value, cancellationToken)).ToList() : student.Error!;
    }
}
