using AcademicAdvising.Application.Results;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.Auditing;
using AcademicAdvising.Domain.Risk;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class ResultsRepository(AppDbContext context) : IResultsRepository
{
    public Task<Semester?> GetSemesterAsync(int semesterId, CancellationToken cancellationToken = default) =>
        context.Semesters.SingleOrDefaultAsync(s => s.SemesterId == semesterId, cancellationToken);

    public Task<Semester?> FindSemesterAsync(
        string academicYear, Term term, CancellationToken cancellationToken = default) =>
        context.Semesters.SingleOrDefaultAsync(s => s.AcademicYear == academicYear && s.Term == term, cancellationToken);

    public Task<int?> FindProgramIdAsync(string code, CancellationToken cancellationToken = default) =>
        context.Programs.Where(p => p.Code == code).Select(p => (int?)p.ProgramId).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> ProgramExistsAsync(int programId, CancellationToken cancellationToken = default) =>
        context.Programs.AnyAsync(p => p.ProgramId == programId, cancellationToken);

    public Task<int> CountWithoutResultAsync(int semesterId, CancellationToken cancellationToken = default) =>
        context.Enrollments.CountAsync(
            e => e.SemesterId == semesterId && e.Status == EnrollmentStatus.Registered, cancellationToken);

    public async Task<IReadOnlyList<GradedStudent>> GetGradedStudentsAsync(
        int semesterId, CancellationToken cancellationToken = default) =>
        await context.Students
            .Where(s => context.Enrollments.Any(
                e => e.StudentId == s.StudentId && e.SemesterId == semesterId && e.GradeLetter != null))
            .OrderBy(s => s.StudentId)
            .Select(s => new GradedStudent(s.StudentId, s.UserId, s.ProgramId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(
        int semesterId, CancellationToken cancellationToken = default) =>
        await context.GradePublications.Where(p => p.SemesterId == semesterId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GradePublication>> GetCgpaPublicationsAsync(
        CancellationToken cancellationToken = default) =>
        await context.GradePublications.AsNoTracking().Where(p => p.ResultType == ResultType.CumulativeGpa)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AcademicWarning>> GetWarningsAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.AcademicWarnings.Where(w => w.StudentId == studentId).OrderBy(w => w.WarningId)
            .ToListAsync(cancellationToken);

    public void Add(GradePublication publication) => context.GradePublications.Add(publication);

    public void Add(AcademicWarning warning) => context.AcademicWarnings.Add(warning);

    public void Add(AuditLog entry) => context.AuditLogs.Add(entry);
}
