namespace AcademicAdvising.Application.Common.Jobs;

/// <summary>
/// Lets one background job run at a time, even when the API runs on more than one server. The database holds the
/// lock, so it is freed when the process that took it dies.
/// </summary>
public interface IJobLock
{
    /// <returns>Null when somebody else holds the lock. Otherwise dispose the answer to free it.</returns>
    Task<IAsyncDisposable?> TryAcquireAsync(string job, CancellationToken cancellationToken = default);
}
