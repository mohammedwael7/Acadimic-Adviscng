using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;

namespace AcademicAdvising.Application.Students;

public sealed record AssignedPlan(int StudyPlanId, bool IsCurrent);

/// <summary>
/// Reads one student's file. The enrollments and summaries here are raw: only <see cref="StudentRecordReader"/>
/// may turn them into an answer, because it removes what is not published.
/// </summary>
public interface IStudentFileRepository
{
    /// <summary>The student with the account, the division, the program, its department and the first semester.</summary>
    Task<Student> GetStudentAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>The current advisor with the account and the department.</summary>
    Task<Advisor?> GetAdvisorAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>All enrollments except dropped ones, with course, semester and grade, oldest semester first.</summary>
    Task<IReadOnlyList<Enrollment>> GetAttemptsAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>The official figures with their standing.</summary>
    Task<IReadOnlyList<StudentSemesterSummary>> GetSummariesAsync(
        int studentId, CancellationToken cancellationToken = default);

    /// <summary>The publications for every program together with those of this one.</summary>
    Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(
        int? programId, CancellationToken cancellationToken = default);

    /// <summary>The division plan, then the program plan. The same plans that the calculations use.</summary>
    Task<IReadOnlyList<AssignedPlan>> GetPlansAsync(int studentId, CancellationToken cancellationToken = default);

    /// <summary>The Arabic names of the requirement categories by their code.</summary>
    Task<IReadOnlyDictionary<string, string>> GetCategoryNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>The semester that started last. Null before the first one.</summary>
    Task<int?> GetCurrentSemesterIdAsync(DateOnly today, CancellationToken cancellationToken = default);
}
