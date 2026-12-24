using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Notifications;
using Microsoft.Extensions.Options;

namespace AcademicAdvising.Api.Jobs;

/// <summary>
/// Runs one use case again and again, each time in its own scope. A failure is logged and the next time comes as
/// usual, because one bad moment of the database must not stop the job for good.
/// </summary>
public abstract class PeriodicJob(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<JobSettings> settings, ILogger logger) : BackgroundService
{
    protected JobSettings Settings { get; } = settings.Value;

    protected abstract TimeSpan Period { get; }

    protected abstract Task<Error?> RunAsync(IServiceProvider services, CancellationToken cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!Settings.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(Period, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await RunAsync(scope.ServiceProvider, stoppingToken) is { } error)
                {
                    logger.LogWarning("{Job} was refused with {ErrorCode}", GetType().Name, error.Code);
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "{Job} failed. It runs again in {Period}", GetType().Name, Period);
            }
        }
    }
}

public sealed class RiskDetectionJob(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<JobSettings> settings, ILogger<RiskDetectionJob> logger)
    : PeriodicJob(scopes, clock, settings, logger)
{
    protected override TimeSpan Period => TimeSpan.FromMinutes(Settings.RiskDetectionPollMinutes);

    protected override async Task<Error?> RunAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        (await services.GetRequiredService<ICommandHandler<DetectRisksDaily, Done>>()
            .HandleAsync(new(Settings.RiskDetectionAt), cancellationToken)).Error;
}

public sealed class EmailJob(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<JobSettings> settings, ILogger<EmailJob> logger)
    : PeriodicJob(scopes, clock, settings, logger)
{
    protected override TimeSpan Period => TimeSpan.FromMinutes(Settings.EmailPollMinutes);

    protected override async Task<Error?> RunAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        (await services.GetRequiredService<ICommandHandler<SendDueEmails, EmailBatch>>()
            .HandleAsync(new(), cancellationToken)).Error;
}

public static class JobSetup
{
    public static IServiceCollection AddApiJobs(this IServiceCollection services)
    {
        services.AddOptions<JobSettings>().BindConfiguration(JobSettings.Section)
            .ValidateDataAnnotations().ValidateOnStart();
        return services.AddHostedService<RiskDetectionJob>().AddHostedService<EmailJob>()
            .AddHostedService<EmailQueueWorker>();
    }
}
