using AcademicAdvising.Application.Notifications;

namespace AcademicAdvising.Api.Jobs;

/// <summary>
/// Sends the emails of <see cref="IEmailQueue"/>. It is part of the sign-in and not a scheduled job, so the setting
/// Jobs:Enabled does not stop it.
/// </summary>
public sealed class EmailQueueWorker(IEmailQueue queue, IEmailSender sender, ILogger<EmailQueueWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await sender.SendAsync(message, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // Without the exception and the message: the answer of a mail server may repeat the text of the email.
                logger.LogError("An email could not be sent: {Reason}",
                    (exception.InnerException ?? exception).GetType().Name);
            }
        }
    }
}
