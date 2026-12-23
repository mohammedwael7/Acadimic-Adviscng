using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.AcademicRecords;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class StudentSummaryRepository(AppDbContext context) : IStudentSummaryRepository
{
    public async Task<IReadOnlyList<StudentSemesterSummary>> GetAllAsync(
        int studentId, CancellationToken cancellationToken = default) =>
        await context.StudentSemesterSummaries.Where(s => s.StudentId == studentId).ToListAsync(cancellationToken);

    public void Add(StudentSemesterSummary summary) => context.StudentSemesterSummaries.Add(summary);
}
