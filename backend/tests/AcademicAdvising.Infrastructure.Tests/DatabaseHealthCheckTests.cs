using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T02.7")]
public sealed class DatabaseHealthCheckTests(SqlServerFixture fixture)
{
    private static Task<HealthCheckResult> CheckAsync(AppDbContext context) => new DatabaseHealthCheck(context)
        .CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_migrated_database_is_ready()
    {
        await using var scope = fixture.CreateScope();

        Assert.Equal(HealthStatus.Healthy,
            (await CheckAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>())).Status);
    }

    [Fact]
    public async Task A_database_that_misses_a_migration_is_not_ready()
    {
        await using var context = fixture.CreateContextForEmptyDatabase();
        await context.GetService<IRelationalDatabaseCreator>().CreateAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, (await CheckAsync(context)).Status);
    }
}
