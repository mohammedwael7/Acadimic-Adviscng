namespace AcademicAdvising.Application.Common.Persistence;

/// <summary>
/// Saves everything the repositories changed as one unit. Repositories never save by themselves, so a use
/// case that touches several tables cannot leave half of its work behind.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Someone else changed the same row first.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the work in one transaction. Use it when a use case must save more than once, for example when a
    /// later step needs an id the database generated in an earlier one.
    /// </summary>
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> work, CancellationToken cancellationToken = default);
}
