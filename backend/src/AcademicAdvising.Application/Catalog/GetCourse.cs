using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using FluentValidation;

namespace AcademicAdvising.Application.Catalog;

public sealed record GetCourse(int CourseId);

public sealed record GetCoursePrerequisites(int CourseId);

/// <summary>The courses offered in a semester.</summary>
public sealed record GetOfferings(int SemesterId);

internal sealed class GetOfferingsValidator : AbstractValidator<GetOfferings>
{
    public GetOfferingsValidator() => RuleFor(q => q.SemesterId).GreaterThan(0).WithName("الفصل الدراسي");
}

internal sealed class GetCourseHandler(ICatalogRepository catalog) : IQueryHandler<GetCourse, CourseDetails>
{
    public async Task<Result<CourseDetails>> HandleAsync(GetCourse request, CancellationToken cancellationToken) =>
        await catalog.GetCourseAsync(request.CourseId, cancellationToken) is { } course
            ? course
            : Error.NotFound("المقرر غير موجود");
}

internal sealed class GetCoursePrerequisitesHandler(ICatalogRepository catalog)
    : IQueryHandler<GetCoursePrerequisites, CourseLink[]>
{
    public async Task<Result<CourseLink[]>> HandleAsync(
        GetCoursePrerequisites request, CancellationToken cancellationToken) =>
        await catalog.GetCourseAsync(request.CourseId, cancellationToken) is { } course
            ? course.Prerequisites.ToArray()
            : Error.NotFound("المقرر غير موجود");
}

internal sealed class GetOfferingsHandler(ICatalogRepository catalog) : IQueryHandler<GetOfferings, OfferingItem[]>
{
    public async Task<Result<OfferingItem[]>> HandleAsync(GetOfferings request, CancellationToken cancellationToken) =>
        (await catalog.GetOfferingsAsync(request.SemesterId, cancellationToken)).ToArray();
}
