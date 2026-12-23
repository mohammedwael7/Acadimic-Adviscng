using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AcademicAdvising.Infrastructure.Security;

/// <summary>The claims of an access token. Anyone who holds a token can read them, so they hold no personal data.</summary>
public static class TokenClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Role = "role";

    /// <summary>Present while a temporary password has to be changed.</summary>
    public const string MustChangePassword = "pwd_change";
}

internal sealed class TokenIssuer(IOptions<JwtSettings> settings, TimeProvider clock) : ITokenIssuer
{
    private const int RefreshTokenBytes = 32;

    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public AccessToken IssueAccessToken(User user)
    {
        var jwt = settings.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new ClaimsIdentity([new Claim(TokenClaims.UserId, user.UserId.ToString())]);
        claims.AddClaims(user.UserRoles.Select(r => new Claim(TokenClaims.Role, ((RoleName)r.RoleId).ToString())));
        if (user.MustChangePassword)
        {
            claims.AddClaim(new Claim(TokenClaims.MustChangePassword, "true", ClaimValueTypes.Boolean));
        }

        var lifetime = TimeSpan.FromMinutes(jwt.AccessTokenMinutes);
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + lifetime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(jwt.KeyBytes), SecurityAlgorithms.HmacSha256),
        });
        return new(token, (int)lifetime.TotalSeconds);
    }

    public NewRefreshToken CreateRefreshToken()
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RefreshTokenBytes));
        return new(value, HashRefreshToken(value));
    }

    // A fast hash is enough here: the token is 256 random bits, so there is nothing to guess.
    public string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
