using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AcademicAdvising.Infrastructure.Security;

/// <summary>How access tokens are signed. The key is a secret: User Secrets or an environment variable.</summary>
public sealed class JwtSettings
{
    public const string Section = "Jwt";

    // HMAC-SHA256 is only as strong as its key, so a shorter one is refused.
    private const int MinKeyBytes = 32;

    [Required]
    public string Issuer { get; init; } = "academic-advising-api";

    [Required]
    public string Audience { get; init; } = "academic-advising-web";

    public string SigningKey { get; init; } = "";

    [Range(1, 60)]
    public int AccessTokenMinutes { get; init; } = 15;

    public byte[] KeyBytes => Encoding.UTF8.GetBytes(SigningKey);

    public bool HasStrongKey() => KeyBytes.Length >= MinKeyBytes;
}

/// <summary>No document gives these numbers (OQ-13), so all of them are temporary.</summary>
public sealed class LoginSettings
{
    public const string Section = "Login";

    [Range(1, 100)]
    public int MaxFailedAttempts { get; init; } = 5;

    [Range(1, 1440)]
    public int LockMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int SessionDays { get; init; } = 7;

    [Range(8, 64)]
    public int MinPasswordLength { get; init; } = 8;

    [Range(1, 1440)]
    public int ResetCodeMinutes { get; init; } = 15;

    [Range(1, 100)]
    public int ResetMaxAttempts { get; init; } = 5;

    [Range(0, 3600)]
    public int ResetResendSeconds { get; init; } = 60;
}
