using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicPolicy;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class AcademicRuleRepository(AppDbContext context) : IAcademicRuleRepository
{
    public async Task<IReadOnlyList<AcademicRule>> GetActiveAsync(
        int? programId, int semesterId, CancellationToken cancellationToken = default)
    {
        var rules =
            from rule in context.AcademicRules.AsNoTracking()
            join semester in context.Semesters on rule.EffectiveFromSemesterId equals semester.SemesterId into starts
            from start in starts.DefaultIfEmpty()
            where rule.IsActive && (rule.ProgramId == null || rule.ProgramId == programId)
            where start == null
                || start.StartDate <= context.Semesters.Single(s => s.SemesterId == semesterId).StartDate

            // SQL Server sorts null first: the faculty before the program, no start date before a start date.
            orderby rule.ProgramId, start.StartDate, rule.RuleId
            select rule;
        return await rules.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GradeScale>> GetGradeScaleAsync(CancellationToken cancellationToken = default) =>
        await context.GradeScales.AsNoTracking().ToListAsync(cancellationToken);
}
