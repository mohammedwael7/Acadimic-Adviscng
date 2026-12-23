using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Common.Security;

public sealed record AccessToken(string Value, int ExpiresInSeconds);

/// <param name="Value">Goes to the client once and is never stored.</param>
/// <param name="Hash">What the database keeps.</param>
public sealed record NewRefreshToken(string Value, string Hash);

public interface ITokenIssuer
{
    /// <summary>A short signed token. It holds the user's id and roles, and no personal data.</summary>
    AccessToken IssueAccessToken(User user);

    NewRefreshToken CreateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
