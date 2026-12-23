using System.Text;
using AcademicAdvising.Application;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.StreamingCommand;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

const int done = 0, refused = 1, badArguments = 2;

Console.OutputEncoding = Encoding.UTF8;
if (StreamingArguments.Parse(args) is not { } options)
{
    Console.Error.WriteLine(StreamingArguments.Usage);
    return badArguments;
}

var configuration = new ConfigurationBuilder()
    .AddUserSecrets(typeof(StreamingArguments).Assembly, optional: true)
    .AddEnvironmentVariables()
    .Build();
await using var services = new ServiceCollection().AddApplication().AddInfrastructure(configuration)
    .BuildServiceProvider(validateScopes: true);
await using var scope = services.CreateAsyncScope();

var admin = await scope.ServiceProvider.GetRequiredService<IUserRepository>().GetByEmailAsync(options.AdminEmail);
if (admin is not { IsActive: true } || !admin.HasRole(RoleName.Admin))
{
    Console.Error.WriteLine($"'{options.AdminEmail}' is not an active administrator.");
    return refused;
}

var round = await scope.ServiceProvider.GetRequiredService<IStreamingRepository>()
    .GetSummerAsync(options.AcademicYear);
if (round is null)
{
    Console.Error.WriteLine($"The calendar has no summer semester for {options.AcademicYear}.");
    return refused;
}

var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<RunStreaming, StreamingRun>>()
    .HandleAsync(new(round.SemesterId, options.CheckOnly, admin.UserId), CancellationToken.None);
if (!result.IsSuccess)
{
    Console.Error.WriteLine($"{result.Error!.Code}: {result.Error.Message}");
    return refused;
}

var run = result.Value;
foreach (var program in run.Programs)
{
    Console.WriteLine(
        $"assigned {program.Assigned,4}   tied {program.Tied,4}   capacity {program.Capacity,4}   {program.NameAr}");
}

Console.WriteLine($"Assigned {run.Assigned}. Tied {run.Tied} and used-up choices {run.Exhausted}: their advisors see them.");
Console.WriteLine($"Chose but not eligible {run.NotConsidered}. Eligible but chose nothing {run.WithoutChoices}.");
Console.WriteLine(run switch
{
    { AlreadyDecided: true } => "This year was already decided. Nothing changed.",
    { Saved: true } => "Saved.",
    _ => "Check only. Nothing was saved.",
});
return done;
