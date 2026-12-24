using AcademicAdvising.Domain.AcademicPolicy;
using AcademicAdvising.Domain.AcademicRecords;

namespace AcademicAdvising.Domain.Risk;

/// <param name="Issued">New warnings, to be saved.</param>
/// <param name="Resolved">How many ended because the CGPA recovered.</param>
/// <param name="Cancelled">How many a corrected grade removed.</param>
public sealed record WarningChanges(IReadOnlyList<AcademicWarning> Issued, int Resolved, int Cancelled);

/// <summary>
/// Keeps the automatic warnings of Art. 22 equal to the student's standings. A low CGPA gives the first warning
/// and a repeated one gives the second. There is no third: the college council decides from then on. It reads the
/// whole history, so running it again changes nothing, and a corrected old grade corrects the warnings too.
/// </summary>
public static class WarningLedger
{
    private const string Recovered = "ارتفع المعدل التراكمي إلى الحد المطلوب";
    private const string Corrected = "تصحيح الدرجات ألغى سبب الإنذار";

    private sealed record DueWarning(int SemesterId, byte Number, decimal? Cgpa, int? ResolvedSemesterId);

    /// <param name="studentId">The student.</param>
    /// <param name="outcomes">Every closed semester with results, oldest first.</param>
    /// <param name="existing">The student's warnings. Those that a person issued are left alone.</param>
    /// <param name="isCgpaPublished">
    /// Whether the CGPA of a semester is published. A warning that ends tells the student that the CGPA recovered,
    /// so it stays active until then (BR-PUB-02).
    /// </param>
    /// <param name="now">The time, in UTC.</param>
    public static WarningChanges Settle(
        int studentId, IReadOnlyList<SemesterOutcome> outcomes, IEnumerable<AcademicWarning> existing,
        Func<int, bool> isCgpaPublished, DateTime now)
    {
        var left = existing.Where(w => w is
        {
            IssuedByUserId: null, ReasonCode: WarningReason.LowCgpa, Status: not WarningStatus.Cancelled,
        }).ToList();
        var issued = new List<AcademicWarning>();
        var resolved = 0;
        foreach (var due in Due(outcomes, isCgpaPublished))
        {
            var warning = left.Find(w => w.SemesterId == due.SemesterId && w.WarningNumber == due.Number);
            if (warning is null)
            {
                warning = new(studentId, due.SemesterId, due.Number, WarningReason.LowCgpa, due.Cgpa, now);
                issued.Add(warning);
            }

            left.Remove(warning);
            if (warning.ResolvedSemesterId == due.ResolvedSemesterId)
            {
                continue;
            }

            if (warning.Status == WarningStatus.Resolved)
            {
                warning.Reopen();
            }

            if (due.ResolvedSemesterId is { } end)
            {
                warning.Resolve(end, now, Recovered);
                resolved++;
            }
        }

        foreach (var wrong in left)
        {
            if (wrong.Status == WarningStatus.Resolved)
            {
                wrong.Reopen();
            }

            wrong.Cancel(Corrected);
        }

        return new(issued, resolved, left.Count);
    }

    private static IEnumerable<DueWarning> Due(IReadOnlyList<SemesterOutcome> outcomes, Func<int, bool> isCgpaPublished)
    {
        StandingCode? previous = null;
        for (var i = 0; i < outcomes.Count; i++)
        {
            var (semesterId, figures) = (outcomes[i].SemesterId, outcomes[i].Figures);
            if (figures.StandingCode != previous && figures.StandingCode != StandingCode.Good)
            {
                yield return new(
                    semesterId, figures.StandingCode == StandingCode.Probation ? (byte)2 : (byte)1, figures.CumulativeGpa,
                    outcomes.Skip(i + 1)
                        .FirstOrDefault(o => o.Figures.StandingCode == StandingCode.Good && isCgpaPublished(o.SemesterId))
                        ?.SemesterId);
            }

            previous = figures.StandingCode;
        }
    }
}
