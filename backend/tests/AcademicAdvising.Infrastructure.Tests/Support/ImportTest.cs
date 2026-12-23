using System.Text;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>Each test gets its own database and folder, because an import commits its own transaction.</summary>
public abstract class ImportTest(SqlServerFixture fixture) : IAsyncLifetime
{
    protected const string Admin = "admin@demo.example.edu";

    protected static readonly string Level1 = Path.Combine(AppContext.BaseDirectory, "data", "level1");
    protected static readonly string Demo = Path.Combine(AppContext.BaseDirectory, "data", "demo");

    private readonly string _folder = Directory.CreateTempSubdirectory("import-test-").FullName;
    private ServiceProvider _services = null!;

    protected string PasswordsFile => Path.Combine(_folder, "passwords.txt");

    protected IPasswordHasher Hasher => _services.GetRequiredService<IPasswordHasher>();

    protected static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _services = await fixture.CreateApplicationAsync();

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        Directory.Delete(_folder, recursive: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Writes a file into the test's own folder and returns the folder.</summary>
    protected string Write(string file, string content, Encoding? encoding = null)
    {
        File.WriteAllText(Path.Combine(_folder, file), content.ReplaceLineEndings("\n"), encoding ?? Encoding.UTF8);
        return _folder;
    }

    protected Task<ImportReport> LoadAsync(params string[] folders) =>
        ImportAsync(new(folders, Admin, PasswordsFile: Path.Combine(_folder, $"{Guid.NewGuid():N}.txt")));

    protected async Task<ImportReport> ImportAsync(ImportOptions options)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<DataImporter>().ImportAsync(options, Token);
    }

    protected async Task<T> ReadAsync<T>(Func<AppDbContext, Task<T>> read)
    {
        await using var scope = _services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected async Task LoadLevel1AndDemoAsync() => AssertSaved(await LoadAsync(Level1, Demo));

    protected static void AssertSaved(ImportReport report)
    {
        Assert.Empty(report.Errors);
        Assert.True(report.Saved);
    }

    protected static void AssertRefused(ImportReport report, params string[] errors)
    {
        Assert.Equal(errors, report.Errors.Select(e => e.ToString()));
        Assert.False(report.Saved);
    }
}
