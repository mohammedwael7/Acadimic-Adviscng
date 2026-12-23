using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;

namespace AcademicAdvising.Application.Catalog;

public sealed record GetDepartments;

public sealed record GetDivisions;

/// <param name="DivisionId">Only the programs that this division may choose. Null for all.</param>
public sealed record GetPrograms(int? DivisionId = null);

internal sealed class GetDepartmentsHandler(ICatalogRepository catalog)
    : IQueryHandler<GetDepartments, ReferenceItem[]>
{
    public async Task<Result<ReferenceItem[]>> HandleAsync(
        GetDepartments request, CancellationToken cancellationToken) =>
        (await catalog.GetDepartmentsAsync(cancellationToken)).ToArray();
}

internal sealed class GetDivisionsHandler(ICatalogRepository catalog) : IQueryHandler<GetDivisions, ReferenceItem[]>
{
    public async Task<Result<ReferenceItem[]>> HandleAsync(
        GetDivisions request, CancellationToken cancellationToken) =>
        (await catalog.GetDivisionsAsync(cancellationToken)).ToArray();
}

internal sealed class GetProgramsHandler(ICatalogRepository catalog) : IQueryHandler<GetPrograms, ProgramItem[]>
{
    public async Task<Result<ProgramItem[]>> HandleAsync(GetPrograms request, CancellationToken cancellationToken) =>
        (await catalog.GetProgramsAsync(request.DivisionId, cancellationToken)).ToArray();
}
