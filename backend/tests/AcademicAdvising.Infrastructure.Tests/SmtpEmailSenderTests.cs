using System.Net;
using System.Net.Sockets;
using System.Text;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AcademicAdvising.Infrastructure.Tests;

/// <summary>The real sender against a small SMTP server on this machine.</summary>
[Trait("Task", "T10.4")]
public sealed class SmtpEmailSenderTests
{
    private static readonly EmailMessage Message = new("student@test.edu", "خطر أكاديمي جديد", "نص الرسالة");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IServiceProvider Services(params (string Key, string Value)[] settings) =>
        new ServiceCollection().AddInfrastructure(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => KeyValuePair.Create(s.Key, (string?)s.Value))).Build())
            .BuildServiceProvider();

    private static IEmailSender Sender(int port) => Services(
        ("Email:Host", "127.0.0.1"), ("Email:Port", $"{port}"), ("Email:Security", "None"),
        ("Email:FromAddress", "advising@test.edu")).GetRequiredService<IEmailSender>();

    [Fact]
    public async Task An_arabic_email_arrives_complete()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var receiving = ReceiveAsync(listener);

        await Sender(((IPEndPoint)listener.LocalEndpoint).Port).SendAsync(Message, Token);

        using var mail = await MimeMessage.LoadAsync(new MemoryStream(Encoding.ASCII.GetBytes(await receiving)), Token);
        Assert.Equal((Message.Subject, Message.Body), (mail.Subject, mail.TextBody!.TrimEnd()));
        Assert.Equal(("advising@test.edu", Message.To),
            (mail.From.Mailboxes.Single().Address, mail.To.Mailboxes.Single().Address));
    }

    [Fact]
    public async Task A_server_that_does_not_answer_is_a_delivery_failure()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        await Assert.ThrowsAsync<EmailDeliveryException>(() => Sender(port).SendAsync(Message, Token));
    }

    [Fact]
    public void A_mail_server_needs_a_sender_address() => Assert.Throws<OptionsValidationException>(
        () => Services(("Email:Host", "mail.test")).GetRequiredService<EmailPolicy>());

    private static async Task<string> ReceiveAsync(TcpListener listener)
    {
        using var client = await listener.AcceptTcpClientAsync(Token);
        using var reader = new StreamReader(client.GetStream(), Encoding.ASCII);
        await using var writer = new StreamWriter(client.GetStream(), Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
        await writer.WriteLineAsync("220 test");
        var mail = new StringBuilder();
        while (await reader.ReadLineAsync(Token) is { } line)
        {
            if (line == "DATA")
            {
                await writer.WriteLineAsync("354 go");
                while (await reader.ReadLineAsync(Token) is { } text && text != ".")
                {
                    mail.Append(text).Append("\r\n");
                }
            }

            await writer.WriteLineAsync(line == "QUIT" ? "221 bye" : "250 ok");
            if (line == "QUIT")
            {
                break;
            }
        }

        return mail.ToString();
    }
}
