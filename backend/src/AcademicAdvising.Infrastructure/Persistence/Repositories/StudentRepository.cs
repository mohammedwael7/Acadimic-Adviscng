using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class StudentRepository(AppDbContext context) : IStudentRepository
{
    public Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default) =>
        context.Students.SingleOrDefaultAsync(s => s.StudentId == studentId, cancellationToken);

    public Task<Student?> GetByNationalIdAsync(string nationalId, CancellationToken cancellationToken = default) =>
        context.Students.Include(s => s.User).ThenInclude(u => u.UserRoles)
            .Include(s => s.Division).Include(s => s.Program)
            .SingleOrDefaultAsync(s => s.NationalId == nationalId, cancellationToken);

    public Task<int?> GetIdByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
        context.Students.Where(s => s.UserId == userId).Select(s => (int?)s.StudentId)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsCurrentAdvisorAsync(
        int advisorUserId, int studentId, CancellationToken cancellationToken = default) =>
        context.AdvisorAssignments.AnyAsync(
            a => a.StudentId == studentId && a.EffectiveTo == null && a.Advisor.IsActive
                && a.Advisor.UserId == advisorUserId,
            cancellationToken);

    public void Add(Student student) => context.Students.Add(student);
}
