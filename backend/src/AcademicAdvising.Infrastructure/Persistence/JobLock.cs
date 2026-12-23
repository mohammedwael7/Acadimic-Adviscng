using AcademicAdvising.Application.Common.Jobs;
using Microsoft.EntityFrameworkCore;

namespace AcademicAdvising.Infrastructure.Persistence;

/// <summary>A SQL Server application lock that belongs to the connection, which stays open while the lock is held.</summary>
internal sealed class JobLock(AppDbContext context) : IJobLock
{
    public async Task<IAsyncDisposable?> TryAcquireAsync(string job, CancellationToken cancellationToken = default)
    {
        await context.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var answer = await context.Database.SqlQuery<int>($"""
                DECLARE @answer int;
                EXEC @answer = sp_getapplock @Resource = {job}, @LockMode = 'Exclusive', @LockOwner = 'Session',
                    @LockTimeout = 0;
                SELECT @answer AS [Value];
                """).ToListAsync(cancellationToken);

            // 0 means granted and -1 means that it is taken.
            if (answer.Single() >= 0)
            {
                return new Held(context, job);
            }
        }
        catch
        {
            await context.Database.CloseConnectionAsync();
            throw;
        }

        await context.Database.CloseConnectionAsync();
        return null;
    }

    private sealed class Held(AppDbContext context, string job) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await context.Database.ExecuteSqlAsync(
                    $"EXEC sp_releaseapplock @Resource = {job}, @LockOwner = 'Session'");
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }
    }
}
