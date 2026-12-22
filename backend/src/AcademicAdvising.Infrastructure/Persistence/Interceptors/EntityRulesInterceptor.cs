using AcademicAdvising.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AcademicAdvising.Infrastructure.Persistence.Interceptors;

/// <summary>Fills UpdatedAt and blocks changes to append-only rows, for every save in the system.</summary>
internal sealed class EntityRulesInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context!);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context!);
        return ValueTask.FromResult(result);
    }

    private void Apply(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is IAppendOnly && entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} rows cannot be changed or deleted.");
            }

            if (entry is { Entity: IAuditable, State: EntityState.Modified })
            {
                entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = clock.GetUtcNow().UtcDateTime;
            }
        }
    }
}
