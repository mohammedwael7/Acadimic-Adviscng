using AcademicAdvising.Application.Auth;
using AcademicAdvising.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class PasswordResetCodeRepository(AppDbContext context) : IPasswordResetCodeRepository
{
    public Task<PasswordResetCode?> GetAsync(int userId, CancellationToken cancellationToken = default) =>
        context.PasswordResetCodes.SingleOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public void Add(PasswordResetCode code) => context.PasswordResetCodes.Add(code);

    public void Remove(PasswordResetCode code) => context.PasswordResetCodes.Remove(code);
}
