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
            .SingleOrDefaultAsync(s => s.NationalId == nationalId, cancellationToken);

    public void Add(Student student) => context.Students.Add(student);
}
