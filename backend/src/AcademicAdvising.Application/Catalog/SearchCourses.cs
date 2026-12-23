using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using FluentValidation;

namespace AcademicAdvising.Application.Catalog;

/// <summary>The active courses, ordered by code.</summary>
/// <param name="Search">Part of the title or of the code. Spaces in the code do not matter.</param>
/// <param name="Level">1 to 4.</param>
/// <param name="DepartmentId">The owner department.</param>
/// <param name="Page">Starts at 1.</param>
/// <param name="PageSize">Up to 100.</param>
public sealed record SearchCourses(
    string? Search = null, byte? Level = null, int? DepartmentId = null, int Page = 1, int PageSize = 20)
    : IPagedQuery;

internal sealed class SearchCoursesValidator : PagedQueryValidator<SearchCourses>
{
    public SearchCoursesValidator()
    {
        RuleFor(q => q.Search).MaximumLength(100).WithName("نص البحث");
        RuleFor(q => q.Level).InclusiveBetween((byte)1, (byte)4).WithName("المستوى");
    }
}

internal sealed class SearchCoursesHandler(ICatalogRepository catalog)
    : IQueryHandler<SearchCourses, Paged<CourseItem>>
{
    public async Task<Result<Paged<CourseItem>>> HandleAsync(
        SearchCourses request, CancellationToken cancellationToken) =>
        await catalog.SearchCoursesAsync(request, cancellationToken);
}
