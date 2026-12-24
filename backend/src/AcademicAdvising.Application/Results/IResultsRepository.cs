using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Risk;

namespace AcademicAdvising.Application.Results;

/// <summary>A student with a result in the semester.</summary>
public sealed record GradedStudent(int StudentId, int UserId, int? ProgramId);

public interface IResultsRepository
{
    Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default);

    Task<Semester?> FindSemesterAsync(string academicYear, Term term, CancellationToken cancellationToken = default);

    Task<int?> FindProgramIdAsync(string code, CancellationToken cancellationToken = default);

    Task<bool> ProgramExistsAsync(int programId, CancellationToken cancellationToken = default);

    /// <summary>The registrations of the semester that still wait for a result.</summary>
    Task<int> CountWithoutResultAsync(int semesterId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GradedStudent>> GetGradedStudentsAsync(
        int semesterId, CancellationToken cancellationToken = default);

    /// <summary>All types and programs of one semester, ready to change.</summary>
    Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(
        int semesterId, CancellationToken cancellationToken = default);

    /// <summary>The published CGPAs of every semester, for reading.</summary>
    Task<IReadOnlyList<GradePublication>> GetCgpaPublicationsAsync(CancellationToken cancellationToken = default);

    /// <summary>The student's warnings, ready to change.</summary>
    Task<IReadOnlyList<AcademicWarning>> GetWarningsAsync(int studentId, CancellationToken cancellationToken = default);

    void Add(GradePublication publication);

    void Add(AcademicWarning warning);

    void Add(AuditLog entry);
}
