using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace AcademicAdvising.Infrastructure.Email;

/// <summary>The mail server. Without a host, emails are recorded as skipped and nothing is sent.</summary>
public sealed class EmailSettings
{
    public const string Section = "Email";

    public string Host { get; init; } = "";

    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    /// <summary>StartTls for port 587, SslOnConnect for port 465. None only for a server on the same machine.</summary>
    public SecureSocketOptions Security { get; init; } = SecureSocketOptions.StartTls;

    /// <summary>Empty when the server needs no sign-in.</summary>
    public string UserName { get; init; } = "";

    /// <summary>A secret: User Secrets or an environment variable.</summary>
    public string Password { get; init; } = "";

    public string FromAddress { get; init; } = "";

    public string FromName { get; init; } = "نظام الإرشاد الأكاديمي";

    [Range(1, 60)]
    public int TimeoutSeconds { get; init; } = 10;

    /// <summary>No document gives these two numbers (OQ-13), so they are temporary.</summary>
    [Range(1, 10)]
    public int MaxAttempts { get; init; } = 5;

    [Range(1, 1440)]
    public int FirstRetryMinutes { get; init; } = 5;

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Host);

    public bool HasSender() => !IsEnabled || new EmailAddressAttribute().IsValid(FromAddress);
}
