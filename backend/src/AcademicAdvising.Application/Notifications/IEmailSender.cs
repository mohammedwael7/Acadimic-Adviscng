namespace AcademicAdvising.Application.Notifications;

/// <summary>The email settings the use cases need. The documents give no numbers (OQ-13), so they are temporary.</summary>
/// <param name="IsEnabled">False when no mail server is set. Emails are then recorded as skipped.</param>
/// <param name="MaxAttempts">After this many failures an email stays failed.</param>
/// <param name="FirstRetryDelay">The wait after the first failure.</param>
public sealed record EmailPolicy(bool IsEnabled, int MaxAttempts, TimeSpan FirstRetryDelay);

public sealed record EmailMessage(string To, string Subject, string Body);

public interface IEmailSender
{
    /// <exception cref="EmailDeliveryException">The mail server could not be reached or refused the email.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed class EmailDeliveryException(string message, Exception? inner = null) : Exception(message, inner);
