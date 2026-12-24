using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Risk;
using FluentValidation;

namespace AcademicAdvising.Application.Advisors;

/// <summary>The signed-in advisor's current students, ordered by name.</summary>
/// <param name="Search">Part of the name or of the university number.</param>
/// <param name="Level">1 to 4.</param>
/// <param name="ProgramId">One of the programs in the answer.</param>
/// <param name="IsAtRisk">Whether the student needs follow-up.</param>
/// <param name="RiskType">Together with the next two: a student with one risk that matches all of them.</param>
/// <param name="RiskSeverity">Low, Medium or High.</param>
/// <param name="RiskStatus">Without it only open risks count. Resolved finds the students who recovered.</param>
/// <param name="Page">Starts at 1.</param>
/// <param name="PageSize">Up to 100.</param>
public sealed record GetMyStudents(
    string? Search = null, byte? Level = null, int? ProgramId = null, bool? IsAtRisk = null,
    RiskType? RiskType = null, RiskSeverity? RiskSeverity = null, RiskStatus? RiskStatus = null, int Page = 1,
    int PageSize = 20) : IPagedQuery;

/// <param name="Items">The page.</param>
/// <param name="Page">Its number.</param>
/// <param name="PageSize">Its size.</param>
/// <param name="TotalCount">How many match the filter, on all pages.</param>
/// <param name="Programs">The programs of all the advisor's students, for the filter.</param>
public sealed record AdvisorStudentPage(
    IReadOnlyList<AdvisorStudentRow> Items, int Page, int PageSize, int TotalCount,
    IReadOnlyList<ReferenceItem> Programs);

internal sealed class GetMyStudentsValidator : PagedQueryValidator<GetMyStudents>
{
    public GetMyStudentsValidator()
    {
        RuleFor(q => q.Search).MaximumLength(100).WithName("نص البحث");
        RuleFor(q => q.Level).InclusiveBetween((byte)1, (byte)4).WithName("المستوى");
        RuleFor(q => q.RiskType).IsInEnum().WithName("نوع الخطر");
        RuleFor(q => q.RiskSeverity).IsInEnum().WithName("شدة الخطر");
        RuleFor(q => q.RiskStatus).IsInEnum().WithName("حالة الخطر");
    }
}

internal sealed class GetMyStudentsHandler(
    IRequestContext context, IAdvisorRepository advisors, StudentRowReader rows)
    : IQueryHandler<GetMyStudents, AdvisorStudentPage>
{
    public async Task<Result<AdvisorStudentPage>> HandleAsync(
        GetMyStudents request, CancellationToken cancellationToken)
    {
        var userId = context.RequiredUserId();
        var (students, total) = await advisors.SearchStudentsAsync(userId, request, cancellationToken);
        return new AdvisorStudentPage(
            await rows.ReadAsync(students, cancellationToken), request.Page, request.PageSize, total,
            [.. (await advisors.GetProgramsAsync(userId, cancellationToken)).Select(ReferenceItem.From)]);
    }
}
