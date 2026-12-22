using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Identity;

/// <summary>
/// Technical table (decision T-4), outside the 53 documented tables. Only the token's hash is stored,
/// so a leaked database does not leak sessions.
/// </summary>
public sealed class RefreshToken : ICreatedAt
{
    private RefreshToken() { }

    public RefreshToken(int userId, string tokenHash, DateTime now, DateTime expiresAt)
    {
        Guard.That(Guard.Utc(expiresAt, nameof(expiresAt)) > Guard.Utc(now, nameof(now)), Guard.InvalidValue,
            "A refresh token must expire in the future.");
        UserId = userId;
        TokenHash = Guard.Required(tokenHash, 128, nameof(TokenHash));
        CreatedAt = now;
        ExpiresAt = expiresAt;
    }

    public long RefreshTokenId { get; private set; }
    public int UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsActiveAt(DateTime now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>Safe to call twice: the first revocation time is kept.</summary>
    public void Revoke(DateTime now) => RevokedAt ??= Guard.Utc(now, nameof(now));
}
