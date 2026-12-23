using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.DataLoading;

/// <param name="DivisionCredits">
/// 38: the 30 hours of the college and the 8 of the university. The university hours sit in the division plan,
/// because every student has one.
/// </param>
/// <param name="ProgramCredits">108.</param>
/// <param name="MaxTermCredits">19.</param>
internal sealed record PlanLimits(int DivisionCredits, int ProgramCredits, int MaxTermCredits)
{
    public static async Task<PlanLimits> ReadAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var rules = new RuleSet(await db.AcademicRules.AsNoTracking()
            .Where(r => r.IsActive && r.ProgramId == null).OrderBy(r => r.EffectiveFromSemesterId).ThenBy(r => r.RuleId)
            .ToListAsync(cancellationToken));
        return new(
            rules.Int(AcademicRuleCodes.CollegeCredits) + rules.Int(AcademicRuleCodes.UniversityCredits),
            rules.Int(AcademicRuleCodes.MajorCredits),
            rules.Int(AcademicRuleCodes.MaxCreditLoad));
    }
}
