using AcademicAdvising.Domain.Common;

namespace AcademicAdvising.Domain.Identity;

/// <summary>
/// The one code with which a staff member sets a new password. It is a technical table like
/// <see cref="RefreshToken"/>, outside the documented ones. A user has at most one row, and only the hash is stored.
/// </summary>
public sealed class PasswordResetCode
{
    private PasswordResetCode() { }

    public PasswordResetCode(int userId, string codeHash, DateTime now, TimeSpan lifetime)
    {
        UserId = userId;
        Issue(codeHash, now, lifetime);
    }

    public int UserId { get; private set; }
    public string CodeHash { get; private set; } = null!;
    public DateTime IssuedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    /// <summary>Wrong guesses since the last code that ran out. A new code does not give new guesses.</summary>
    public byte FailedAttempts { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsUsableAt(DateTime now, int maxAttempts) => ExpiresAt > now && FailedAttempts < maxAttempts;

    /// <summary>
    /// Not right after the last one, or the button could flood a mailbox. Not after too many wrong guesses either,
    /// until the time of the code is over.
    /// </summary>
    public bool CanBeReplacedAt(DateTime now, int maxAttempts, TimeSpan resendAfter) =>
        ExpiresAt <= now || (FailedAttempts < maxAttempts && IssuedAt + resendAfter <= now);

    /// <summary>The former code stops working.</summary>
    public void Replace(string codeHash, DateTime now, TimeSpan lifetime)
    {
        if (ExpiresAt <= now)
        {
            FailedAttempts = 0;
        }

        Issue(codeHash, now, lifetime);
    }

    public void RecordFailure() => FailedAttempts++;

    private void Issue(string codeHash, DateTime now, TimeSpan lifetime)
    {
        Guard.That(lifetime > TimeSpan.Zero, Guard.InvalidValue, "A reset code must expire in the future.");
        CodeHash = Guard.Required(codeHash, 512, nameof(CodeHash));
        IssuedAt = Guard.Utc(now, nameof(now));
        ExpiresAt = now + lifetime;
    }
}
