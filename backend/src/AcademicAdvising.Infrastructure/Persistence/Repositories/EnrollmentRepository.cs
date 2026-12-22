using AcademicAdvising.Application.Common.Persistence;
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

    public Task<int> CountSeatsTakenAsync(int offeringId, CancellationToken cancellationToken = default) =>
        context.Enrollments.CountAsync(
            e => e.OfferingId == offeringId && e.Status != EnrollmentStatus.Dropped, cancellationToken);

    public void Add(Enrollment enrollment) => context.Enrollments.Add(enrollment);
}
