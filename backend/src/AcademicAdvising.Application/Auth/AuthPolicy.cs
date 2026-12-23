namespace AcademicAdvising.Application.Auth;

/// <summary>
/// The numbers of the login rules. No document gives them (OQ-13), so they are settings and not constants.
/// </summary>
/// <param name="MaxFailedLogins">Wrong attempts before the account is locked.</param>
/// <param name="LockDuration">How long the lock lasts.</param>
/// <param name="SessionLifetime">How long a login lasts before the user must sign in again.</param>
/// <param name="MinPasswordLength">For staff passwords. Student codes come from the college.</param>
public sealed record AuthPolicy(
    int MaxFailedLogins, TimeSpan LockDuration, TimeSpan SessionLifetime, int MinPasswordLength);
