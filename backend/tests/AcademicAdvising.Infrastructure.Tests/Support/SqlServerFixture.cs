using AcademicAdvising.Application;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(AcademicAdvising.Infrastructure.Tests.Support.SqlServerFixture))]

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>
/// A real SQL Server for the whole test run, because an in-memory database checks no constraint. Docker starts
/// it, unless TEST_SQL_CONNECTION names a server that is already running.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly List<string> _databases = [];
    private MsSqlContainer? _container;
    private string _server = "";
    private ServiceProvider _services = null!;

    /// <summary>A migrated database that the tests of one project share.</summary>
    public string ConnectionString { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION") ?? await StartContainerAsync();
        ConnectionString = NewDatabase();
        _services = BuildServices(ConnectionString);
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    /// <summary>The same registrations the API uses, so the tests also cover AddInfrastructure.</summary>
    public AsyncServiceScope CreateScope() => _services.CreateAsyncScope();

    /// <summary>A context for a separate, empty database.</summary>
    public AppDbContext CreateContextForEmptyDatabase() => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(NewDatabase()).Options);

    /// <summary>The whole application on its own migrated database, for work that needs its own transaction.</summary>
    public async Task<ServiceProvider> CreateApplicationAsync()
    {
        var services = BuildServices(NewDatabase());
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        return services;
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        if (_container is not null)
        {
            await _container.DisposeAsync();
            return;
        }

        foreach (var name in _databases)
        {
            await using var context = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionTo(name)).Options);
            await context.Database.EnsureDeletedAsync();
        }
    }

    private async Task<string> StartContainerAsync()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await _container.StartAsync();
        return _container.GetConnectionString();
    }

    private string NewDatabase()
    {
        var name = $"AcademicAdvising_{Guid.NewGuid():N}";
        _databases.Add(name);
        return ConnectionTo(name);
    }

    private string ConnectionTo(string database) =>
        new SqlConnectionStringBuilder(_server) { InitialCatalog = database }.ConnectionString;

    private static ServiceProvider BuildServices(string connection)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connection)])
            .Build();
        return new ServiceCollection().AddApplication().AddInfrastructure(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
