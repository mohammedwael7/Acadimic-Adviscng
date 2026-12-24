using System.Collections.Concurrent;
using AcademicAdvising.Application.Notifications;

namespace AcademicAdvising.Infrastructure.Tests.Support;

/// <summary>Remembers the emails instead of sending them, and fails when a test says so.</summary>
public sealed class FakeMailServer : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = [];

    /// <summary>Refuses the emails it answers true for.</summary>
    public Func<EmailMessage, bool> Refuses { get; set; } = _ => false;

    public int Attempts { get; private set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Attempts++;
        if (Refuses(message))
        {
            throw new EmailDeliveryException(new string('x', 400));
        }

        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
