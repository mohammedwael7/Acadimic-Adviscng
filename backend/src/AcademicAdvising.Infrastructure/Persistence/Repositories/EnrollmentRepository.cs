using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicCalendar;
using AcademicAdvising.Domain.AcademicRecords;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class EnrollmentRepository(AppDbContext context) : IEnrollmentRepository
{
    public async Task<IReadOnlySet<int>> GetPassedCourseIdsAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.Enrollments
            .Where(e => e.StudentId == studentId && e.Status == EnrollmentStatus.Completed && e.Grade!.IsPassing)
            .Select(e => e.CourseId)
            .ToHashSetAsync(cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetClosedRecordAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.Enrollments.AsNoTracking().Include(e => e.Semester)
            .Where(e => e.StudentId == studentId && e.GradeLetter != null
                && e.Semester.Status == SemesterStatus.Closed)
            .OrderBy(e => e.Semester.StartDate).ThenBy(e => e.EnrollmentId)
            .ToListAsync(cancellationToken);

    public Task<int> CountSeatsTakenAsync(int offeringId, CancellationToken cancellationToken = default) =>
        context.Enrollments.CountAsync(
            e => e.OfferingId == offeringId && e.Status != EnrollmentStatus.Dropped, cancellationToken);

    public void Add(Enrollment enrollment) => context.Enrollments.Add(enrollment);
}
