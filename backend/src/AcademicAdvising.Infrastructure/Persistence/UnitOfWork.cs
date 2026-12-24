using AcademicAdvising.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence;

internal sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> work, CancellationToken cancellationToken = default) =>
        await TryInTransactionAsync(async token =>
        {
            await work(token);
            return true;
        }, cancellationToken);

    public async Task TryInTransactionAsync(
        Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Disposing without a commit rolls back, so an exception from the work undoes all of it.
        if (await work(cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
