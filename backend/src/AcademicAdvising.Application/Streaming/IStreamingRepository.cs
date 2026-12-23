using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.People;
using AcademicAdvising.Domain.Streaming;

namespace AcademicAdvising.Application.Streaming;

/// <summary>An active student without a program.</summary>
/// <param name="StudentId">The student.</param>
/// <param name="Cgpa">The official CGPA at the end of the round. Null when no summary exists.</param>
/// <param name="Progress">What the student passed of Level 1 by then.</param>
public sealed record StreamingCandidate(int StudentId, decimal? Cgpa, Level1Progress Progress);

public sealed record StreamingProgram(int ProgramId, string Code, string NameAr, bool IsActive);

/// <summary>A choice of a decided round, with what an advisor needs to read it.</summary>
public sealed record DecidedChoice(
    StudentProgramChoice Choice, int StudentUserId, string StudentNameAr, string ProgramNameAr, string AcademicYear,
    DateOnly RoundStart);

/// <summary>A round is a summer semester (Art. 11-1).</summary>
public interface IStreamingRepository
{
    Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default);

    Task<Semester?> GetSummerAsync(string academicYear, CancellationToken cancellationToken = default);

    /// <summary>
    /// The summer of the academic year that is running now. Null when it is not in the calendar yet. Between a
    /// summer and the next academic year it is still that summer.
    /// </summary>
    Task<Semester?> GetCurrentRoundAsync(CancellationToken cancellationToken = default);

    /// <summary>The first semester of the next academic year, when the program plans start.</summary>
    Task<Semester?> GetSemesterAfterAsync(Semester round, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes changes to one round wait for each other until the transaction ends, so nobody changes a choice
    /// while the distribution runs.
    /// </summary>
    Task LockRoundAsync(int roundSemesterId, CancellationToken cancellationToken = default);

    /// <summary>Whether the distribution of the round has run.</summary>
    Task<bool> IsDecidedAsync(int roundSemesterId, CancellationToken cancellationToken = default);

    /// <summary>Every choice of the round with its student, in the order of preference.</summary>
    Task<IReadOnlyList<StudentProgramChoice>> GetRoundChoicesAsync(
        int roundSemesterId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StreamingCandidate>> GetCandidatesAsync(
        Semester round, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StreamingProgram>> GetProgramsAsync(CancellationToken cancellationToken = default);

    /// <summary>How many students each program already received on that day, for example by an import.</summary>
    Task<IReadOnlyDictionary<int, int>> CountStartedAsync(
        DateOnly programStart, CancellationToken cancellationToken = default);

    /// <summary>The study plan version of each program that is in force on that day (Art. 29).</summary>
    Task<IReadOnlyDictionary<int, int>> GetProgramPlansAsync(
        DateOnly date, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentStudyPlan>> GetCurrentPlansAsync(
        IReadOnlyCollection<int> studentIds, CancellationToken cancellationToken = default);

    void Add(StudentStudyPlan plan);

    /// <summary>The programs that students of the division may choose, active ones only (Art. 11-3 and 11-4).</summary>
    Task<IReadOnlyList<StreamingProgram>> GetProgramsOfDivisionAsync(
        int divisionId, CancellationToken cancellationToken = default);

    /// <summary>Counts published results only, because the student sees the numbers (BR-PUB).</summary>
    Task<Level1Progress> GetPublishedProgressAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>The student's choices of one round, in the order of preference.</summary>
    Task<IReadOnlyList<StudentProgramChoice>> GetChoicesAsync(
        int studentId, int roundSemesterId, CancellationToken cancellationToken = default);

    /// <summary>The latest round in which the student chose something.</summary>
    Task<Semester?> GetLatestRoundAsync(int studentId, CancellationToken cancellationToken = default);

    void Add(StudentProgramChoice choice);

    void Remove(StudentProgramChoice choice);

    /// <summary>
    /// The choices of the advisor's current students who still have no program, in rounds that were decided.
    /// </summary>
    Task<IReadOnlyList<DecidedChoice>> GetUnresolvedAsync(
        int advisorUserId, CancellationToken cancellationToken = default);

    /// <summary>When each user got the in-app notification with one of these keys.</summary>
    Task<IReadOnlyDictionary<string, DateTime>> GetNoticeTimesAsync(
        IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken = default);
}
