using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;

namespace AcademicAdvising.Application.Catalog;

/// <summary>A whole study plan. A draft is not found, because nobody studies by it yet.</summary>
public sealed record GetStudyPlan(int StudyPlanId);

internal sealed class GetStudyPlanHandler(ICatalogRepository catalog) : IQueryHandler<GetStudyPlan, StudyPlanView>
{
    public async Task<Result<StudyPlanView>> HandleAsync(GetStudyPlan request, CancellationToken cancellationToken) =>
        (await catalog.GetStudyPlansAsync([request.StudyPlanId], cancellationToken)).SingleOrDefault() is { } plan
            ? plan
            : Error.NotFound("الخطة الدراسية غير موجودة");
}
