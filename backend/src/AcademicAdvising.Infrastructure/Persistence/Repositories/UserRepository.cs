using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext context) : IUserRepository
{
    // Emails are stored in lower case (User.Create), so the input is lowered too.
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        context.Users.Include(u => u.UserRoles)
            .SingleOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), cancellationToken);

    public void Add(User user) => context.Users.Add(user);
}
