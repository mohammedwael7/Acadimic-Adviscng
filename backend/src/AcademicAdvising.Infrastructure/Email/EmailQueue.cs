using System.Threading.Channels;
using AcademicAdvising.Application.Notifications;

namespace AcademicAdvising.Infrastructure.Email;

/// <summary>Bounded, so that a mail server that hangs cannot fill the memory. The oldest code matters least.</summary>
internal sealed class EmailQueue : IEmailQueue
{
    private const int Capacity = 1000;

    private readonly Channel<EmailMessage> _waiting = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(EmailMessage message) => _waiting.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken) =>
        _waiting.Reader.ReadAllAsync(cancellationToken);
}
