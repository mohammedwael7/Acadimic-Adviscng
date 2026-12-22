using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicPolicy;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class AcademicRuleRepository(AppDbContext context) : IAcademicRuleRepository
{
    public async Task<IReadOnlyList<AcademicRule>> GetActiveAsync(
        int? programId, CancellationToken cancellationToken = default) =>
        await context.AcademicRules.AsNoTracking()
            .Where(r => r.IsActive && (r.ProgramId == null || r.ProgramId == programId))
            .ToListAsync(cancellationToken);
}
