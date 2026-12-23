using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;

namespace AcademicAdvising.Application.Auth;

/// <param name="UserId">The account.</param>
/// <param name="FullName">The Arabic name.</param>
/// <param name="Role">The highest role, which decides the first screen.</param>
/// <param name="MustChangePassword">True for staff with a temporary password: nothing else works until then.</param>
public sealed record SignedInUser(int UserId, string FullName, RoleName Role, bool MustChangePassword)
{
    public static SignedInUser From(User user) => new(
        user.UserId, user.FullNameAr, (RoleName)user.UserRoles.Max(r => r.RoleId), user.MustChangePassword);
}

public sealed record AuthSession(string AccessToken, int ExpiresInSeconds, string RefreshToken, SignedInUser User);

/// <summary>Creates the pair of tokens. Login, renewal and a password change all end here.</summary>
internal sealed class SessionStarter(ITokenIssuer tokens, IRefreshTokenRepository refreshTokens)
{
    public AuthSession Start(User user, DateTime now, DateTime expiresAt)
    {
        var refresh = tokens.CreateRefreshToken();
        refreshTokens.Add(new RefreshToken(user.UserId, refresh.Hash, now, expiresAt));
        var access = tokens.IssueAccessToken(user);
        return new(access.Value, access.ExpiresInSeconds, refresh.Value, SignedInUser.From(user));
    }
}
