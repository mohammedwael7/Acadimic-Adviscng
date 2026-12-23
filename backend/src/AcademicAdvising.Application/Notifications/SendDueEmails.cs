using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;

namespace AcademicAdvising.Application.Notifications;

/// <summary>Sends the emails that wait in the database. A failed one is tried again later, up to a limit.</summary>
public sealed record SendDueEmails;

public sealed record EmailBatch(int Sent, int Failed);

internal sealed class SendDueEmailsHandler(
    INotificationRepository notifications, IEmailSender sender, EmailPolicy policy, IJobLock jobLock,
    IUnitOfWork unitOfWork, TimeProvider clock) : ICommandHandler<SendDueEmails, EmailBatch>
{
    private const int BatchSize = 100;
    private const int ReasonLength = 300;

    // That many failures in a row mean that the server is down. The rest wait for the next batch.
    private const int FailuresInARow = 3;

    public async Task<Result<EmailBatch>> HandleAsync(SendDueEmails request, CancellationToken cancellationToken)
    {
        await using var held = policy.IsEnabled
            ? await jobLock.TryAcquireAsync("email", cancellationToken)
            : null;
        if (held is null)
        {
            return new EmailBatch(0, 0);
        }

        var due = await notifications.GetDueEmailsAsync(policy, Now, BatchSize, cancellationToken);
        var (sent, failed, inARow) = (0, 0, 0);
        foreach (var email in due)
        {
            try
            {
                await sender.SendAsync(new(email.ToEmail!, email.Title, email.Body), cancellationToken);
                email.MarkSent(Now);
                sent++;
                inARow = 0;
            }
            catch (EmailDeliveryException exception)
            {
                email.MarkFailed(Shortened(exception.Message), Now);
                failed++;
                inARow++;
            }

            // One by one and without the token: an email that has left must be recorded, or it is sent twice.
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
            if (inARow == FailuresInARow)
            {
                break;
            }
        }

        return new EmailBatch(sent, failed);
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private static string Shortened(string reason) => reason.Length <= ReasonLength ? reason : reason[..ReasonLength];
}
