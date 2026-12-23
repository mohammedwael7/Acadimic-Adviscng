using FluentValidation;

namespace AcademicAdvising.Application.Common.Results;

/// <summary>One page of a list. Pages start at 1.</summary>
public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public interface IPagedQuery
{
    int Page { get; }

    int PageSize { get; }
}

/// <summary>The limits of every paged list. Derive the validator of a paged query from it.</summary>
internal abstract class PagedQueryValidator<T> : AbstractValidator<T> where T : IPagedQuery
{
    protected PagedQueryValidator()
    {
        // The upper limit of the page keeps the number of skipped rows inside an int.
        RuleFor(q => q.Page).InclusiveBetween(1, 1_000_000).WithName("رقم الصفحة");
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100).WithName("حجم الصفحة");
    }
}
