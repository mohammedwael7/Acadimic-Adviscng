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

    public Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default) =>
        context.Users.Include(u => u.UserRoles).SingleOrDefaultAsync(u => u.UserId == userId, cancellationToken);

    public async Task<User> GetForUpdateAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Locking a row needs a transaction.");
        }

        // The lock comes first and the values second. A user that this request loaded earlier may be out of date.
        await context.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM [Users] WITH (UPDLOCK, ROWLOCK) WHERE [UserId] = {userId}", cancellationToken);
        var user = await context.Users.Include(u => u.UserRoles)
            .SingleAsync(u => u.UserId == userId, cancellationToken);
        await context.Entry(user).ReloadAsync(cancellationToken);
        return user;
    }

    public void Add(User user) => context.Users.Add(user);
}
