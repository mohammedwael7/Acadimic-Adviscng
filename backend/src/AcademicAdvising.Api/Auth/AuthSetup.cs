using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AcademicAdvising.Api.Auth;

public static class AuthPolicies
{
    /// <summary>Everyone except students.</summary>
    public const string Staff = "staff";
}

public static class AuthSetup
{
    public static IServiceCollection AddApiAuth(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestContext, HttpRequestContext>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((bearer, settings) => Configure(bearer, settings.Value));
        services.AddAuthorizationBuilder().AddPolicy(AuthPolicies.Staff, policy => policy.RequireRole(
            nameof(RoleName.AcademicAdvisor), nameof(RoleName.ProgramCoordinator), nameof(RoleName.Admin)));
        return services;
    }

    public static void UseApiAuth(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseMiddleware<PasswordChangeMiddleware>();
    }

    private static void Configure(JwtBearerOptions bearer, JwtSettings jwt)
    {
        // Keeps the claim names as they are in the token.
        bearer.MapInboundClaims = false;

        // The header would tell a caller why a token was refused. The log has the reason.
        bearer.IncludeErrorDetails = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(jwt.KeyBytes),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = TokenClaims.UserId,
            RoleClaimType = TokenClaims.Role,

            // The default of 5 minutes would make a 15-minute token last 20.
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    }
}
