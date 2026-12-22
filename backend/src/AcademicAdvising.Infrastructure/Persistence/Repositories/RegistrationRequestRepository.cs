using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.Registration;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class RegistrationRequestRepository(AppDbContext context) : IRegistrationRequestRepository
{
    // Two collections in one query would multiply the rows, so each one is read separately.
    public Task<RegistrationRequest?> GetDraftAsync(
        int studentId, int semesterId, CancellationToken cancellationToken = default) =>
        context.RegistrationRequests.Include(r => r.Items).Include(r => r.ValidationResults).AsSplitQuery()
            .SingleOrDefaultAsync(
                r => r.StudentId == studentId && r.SemesterId == semesterId && r.Status == RequestStatus.Draft,
                cancellationToken);

    public void Add(RegistrationRequest request) => context.RegistrationRequests.Add(request);

    public void DeleteDraft(RegistrationRequest request)
    {
        if (request.Status != RequestStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft can be deleted.");
        }

        context.RegistrationRequests.Remove(request);
    }
}
