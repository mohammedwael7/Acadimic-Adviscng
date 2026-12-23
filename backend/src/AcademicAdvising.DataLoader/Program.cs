using AcademicAdvising.Application;
using AcademicAdvising.DataLoader;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.DataLoading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

const int saved = 0, refused = 1, badArguments = 2;

if (LoaderArguments.Parse(args) is not { } options)
{
    Console.Error.WriteLine(LoaderArguments.Usage);
    return badArguments;
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets(typeof(LoaderArguments).Assembly, optional: true)
    .AddEnvironmentVariables()
    .Build();
await using var services = new ServiceCollection().AddApplication().AddInfrastructure(configuration)
    .BuildServiceProvider(validateScopes: true);
await using var scope = services.CreateAsyncScope();
var report = await scope.ServiceProvider.GetRequiredService<DataImporter>().ImportAsync(options);

foreach (var file in report.Files)
{
    Console.WriteLine(
        $"{file.File,-28} added {file.Added,5}   updated {file.Updated,5}   unchanged {file.Unchanged,5}");
}

foreach (var error in report.Errors)
{
    Console.Error.WriteLine(error);
}

if (report.Errors.Count > 0)
{
    Console.Error.WriteLine($"{report.Errors.Count} errors. Nothing was saved.");
    return refused;
}

Console.WriteLine(report.Saved
    ? $"Saved. The summaries of {report.Recalculated} students were rebuilt."
    : "Check only. Nothing was saved.");
return saved;
