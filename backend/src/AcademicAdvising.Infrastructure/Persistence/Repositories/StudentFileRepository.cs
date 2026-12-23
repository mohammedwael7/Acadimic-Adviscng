using AcademicAdvising.Application.Students;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using AcademicAdvising.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class StudentFileRepository(AppDbContext context) : IStudentFileRepository
{
    public Task<Student> GetStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.Students.AsNoTracking().Include(s => s.User).Include(s => s.Division)
            .Include(s => s.Program!.Department).Include(s => s.AdmissionSemester)
            .SingleAsync(s => s.StudentId == studentId, cancellationToken);

    public Task<Advisor?> GetAdvisorAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.Advisors.AsNoTracking().Include(a => a.User).Include(a => a.Department)
            .SingleOrDefaultAsync(a => a.IsActive && context.AdvisorAssignments.Any(
                s => s.AdvisorId == a.AdvisorId && s.StudentId == studentId && s.EffectiveTo == null),
                cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetAttemptsAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.Enrollments.AsNoTracking()
            .Include(e => e.Course).Include(e => e.Semester).Include(e => e.Grade)
            .Where(e => e.StudentId == studentId && e.Status != EnrollmentStatus.Dropped)
            .OrderBy(e => e.Semester.StartDate).ThenBy(e => e.EnrollmentId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudentSemesterSummary>> GetSummariesAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.StudentSemesterSummaries.AsNoTracking().Include(s => s.Standing)
            .Where(s => s.StudentId == studentId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GradePublication>> GetPublicationsAsync(
        int? programId, CancellationToken cancellationToken = default) =>
        await context.GradePublications.AsNoTracking()
            .Where(p => p.ProgramId == null || p.ProgramId == programId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssignedPlan>> GetPlansAsync(
        int studentId, CancellationToken cancellationToken = default)
    {
        // The choice of CurriculumRepository: the latest plan of each kind, whether or not it has ended.
        var assigned = await context.StudentStudyPlans.Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.EffectiveFrom).ThenByDescending(p => p.StudentStudyPlanId)
            .Select(p => new { p.StudyPlanId, IsCurrent = p.EffectiveTo == null, OfProgram = p.StudyPlan.ProgramId != null })
            .ToListAsync(cancellationToken);
        return [.. assigned.DistinctBy(p => p.OfProgram).OrderBy(p => p.OfProgram)
            .Select(p => new AssignedPlan(p.StudyPlanId, p.IsCurrent))];
    }

    public async Task<IReadOnlyDictionary<string, string>> GetCategoryNamesAsync(
        CancellationToken cancellationToken = default) =>
        await context.RequirementCategories.ToDictionaryAsync(c => c.Code, c => c.NameAr, cancellationToken);

    public Task<int?> GetCurrentSemesterIdAsync(DateOnly today, CancellationToken cancellationToken = default) =>
        context.Semesters.Where(s => s.StartDate <= today).OrderByDescending(s => s.StartDate)
            .Select(s => (int?)s.SemesterId).FirstOrDefaultAsync(cancellationToken);
}
