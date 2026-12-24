using System.Text;
using AcademicAdvising.Application;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.Results;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.ResultsCommand;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

const int done = 0, refused = 1, badArguments = 2;

Console.OutputEncoding = Encoding.UTF8;
if (ResultsArguments.Parse(args) is not { } options)
{
    Console.Error.WriteLine(ResultsArguments.Usage);
    return badArguments;
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets(typeof(ResultsArguments).Assembly, optional: true)
    .AddEnvironmentVariables()
    .Build();
await using var services = new ServiceCollection().AddApplication().AddInfrastructure(configuration)
    .BuildServiceProvider(validateScopes: true);
await using var scope = services.CreateAsyncScope();

var admin = await scope.ServiceProvider.GetRequiredService<IUserRepository>().GetByEmailAsync(options.AdminEmail);
if (admin is not { IsActive: true } || !admin.HasRole(RoleName.Admin))
{
    return Refuse($"'{options.AdminEmail}' is not an active administrator.");
}

var results = scope.ServiceProvider.GetRequiredService<IResultsRepository>();
if (await results.FindSemesterAsync(options.AcademicYear, options.Term) is not { } semester)
{
    return Refuse($"The calendar has no semester {options.AcademicYear} {options.Term}.");
}

int? programId = null;
if (options.ProgramCode is { } code && (programId = await results.FindProgramIdAsync(code)) is null)
{
    return Refuse($"There is no program '{code}'.");
}

return options.Action == ResultsAction.Close ? await CloseAsync() : await PublishAsync();

async Task<int> CloseAsync()
{
    var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<CloseSemester, SemesterClosing>>()
        .HandleAsync(new(semester.SemesterId, options.CheckOnly, admin.UserId), CancellationToken.None);
    if (!result.IsSuccess)
    {
        return RefuseError(result.Error!);
    }

    var closing = result.Value;
    Console.WriteLine($"Students with results {closing.Students}.");
    Console.WriteLine($"New first warnings {closing.FirstWarnings}. New second warnings {closing.SecondWarnings}.");
    Console.WriteLine($"Warnings ended {closing.WarningsResolved}. Warnings cancelled by a correction {closing.WarningsCancelled}.");
    Console.WriteLine($"Still low after the second warning {closing.DismissalRisks}: the college council decides.");
    if (closing.AlreadyClosed)
    {
        Console.WriteLine("The semester was already closed. The figures were calculated again.");
    }

    return Finish(closing.Saved, closing.RisksChecked, "Saved. Students see nothing until you publish.");
}

async Task<int> PublishAsync()
{
    var publish = options.Action == ResultsAction.Publish;
    var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<PublishResults, ResultsPublication>>()
        .HandleAsync(
            new(semester.SemesterId, options.Types, publish, programId, options.CheckOnly, admin.UserId),
            CancellationToken.None);
    if (!result.IsSuccess)
    {
        return RefuseError(result.Error!);
    }

    var publication = result.Value;
    Console.WriteLine(publication.Changed.Count == 0
        ? "The results were already like this. Nothing changed."
        : $"{(publish ? "Published" : "Withdrawn")}: {string.Join(", ", publication.Changed)}.");
    Console.WriteLine($"Students notified {publication.StudentsNotified}.");
    return Finish(publication.Saved, publication.RisksChecked, "Saved.");
}

int Finish(bool saved, bool risksChecked, string message)
{
    Console.WriteLine(saved ? message : "Check only. Nothing was saved.");
    if (saved && !risksChecked)
    {
        Console.WriteLine("The risks were not checked, because another check is running. The daily one will do it.");
    }

    return done;
}

int RefuseError(Error error) => Refuse($"{error.Code}: {error.Message}");

int Refuse(string message)
{
    Console.Error.WriteLine(message);
    return refused;
}
