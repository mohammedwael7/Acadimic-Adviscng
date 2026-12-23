using System.Net.Sockets;
using AcademicAdvising.Application.Notifications;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AcademicAdvising.Infrastructure.Email;

internal sealed class SmtpEmailSender(IOptions<EmailSettings> options) : IEmailSender
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            using var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            mail.To.Add(MailboxAddress.Parse(message.To));
            mail.Subject = message.Subject;
            mail.Body = new TextPart("plain") { Text = message.Body };

            using var client = new SmtpClient();
            client.Timeout = _settings.TimeoutSeconds * 1000;
            await client.ConnectAsync(_settings.Host, _settings.Port, _settings.Security, cancellationToken);
            if (_settings.UserName.Length > 0)
            {
                await client.AuthenticateAsync(_settings.UserName, _settings.Password, cancellationToken);
            }

            await client.SendAsync(mail, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception exception) when (exception is SocketException or IOException or TimeoutException
            or ParseException or AuthenticationException or SslHandshakeException or ServiceNotConnectedException
            or CommandException or ProtocolException or NotSupportedException)
        {
            throw new EmailDeliveryException($"{exception.GetType().Name}: {exception.Message}", exception);
        }
    }
}
