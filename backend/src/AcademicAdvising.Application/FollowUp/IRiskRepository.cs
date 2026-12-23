using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Risk;

namespace AcademicAdvising.Application.FollowUp;

/// <summary>A student to check, and the people to tell.</summary>
/// <param name="Facts">What the check may use.</param>
/// <param name="ProgramId">Decides which rules apply. Null before streaming.</param>
/// <param name="UserId">The student's account.</param>
/// <param name="FullNameAr">For the advisor's notification.</param>
/// <param name="AdvisorUserId">Null when the student has no advisor now.</param>
public sealed record RiskCandidate(
    StudentFacts Facts, int? ProgramId, int UserId, string FullNameAr, int? AdvisorUserId);

/// <param name="Warning">The warning.</param>
/// <param name="IsCgpaPublished">Whether the student may see the CGPA of its semester.</param>
public sealed record WarningRow(AcademicWarning Warning, bool IsCgpaPublished);

public interface IRiskRepository
{
    /// <summary>The running semester, or the last closed one between two semesters.</summary>
    Task<Semester?> GetSemesterToCheckAsync(CancellationToken cancellationToken = default);

    Task<bool> HasFinishedRunAsync(RunTrigger trigger, DateTime since, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> GetActiveStudentIdsAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads many students at once, so that a check of the whole college stays quick.</summary>
    Task<IReadOnlyList<RiskCandidate>> GetCandidatesAsync(
        IReadOnlyCollection<int> studentIds, Semester semester, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AcademicRisk>> GetOpenAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default);

    /// <summary>Open risks first, the most severe on top, then the resolved ones.</summary>
    Task<IReadOnlyList<AcademicRisk>> GetForStudentAsync(
        int studentId, bool? isOpen, CancellationToken cancellationToken = default);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<WarningRow>> GetWarningsAsync(int studentId, CancellationToken cancellationToken = default);

    void Add(RiskDetectionRun run);

    void Add(AcademicRisk risk);
}
