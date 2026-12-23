using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using AcademicAdvising.Api.ErrorHandling;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AcademicAdvising.Api.Configuration;

public static class RateLimitPolicies
{
    /// <summary>For the login endpoints and the student code screen (NFR-SEC-03).</summary>
    public const string Login = "login";
}

/// <summary>The documents ask for a limit but give no number (OQ-13), so these are temporary settings.</summary>
public sealed class LoginLimitSettings
{
    [Range(1, 1000)]
    public int PermitLimit { get; init; } = 10;

    [Range(1, 3600)]
    public int WindowSeconds { get; init; } = 60;
}

public static class RateLimitingSetup
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<LoginLimitSettings>().BindConfiguration("RateLimiting:Login")
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<LoginLimitSettings>>((limiter, settings) =>
        {
            limiter.OnRejected = RefuseAsync;
            // Counted per address. The account's own lock covers guessing one account from many addresses.
            limiter.AddPolicy(RateLimitPolicies.Login, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = settings.Value.PermitLimit,
                    Window = TimeSpan.FromSeconds(settings.Value.WindowSeconds),
                }));
        });
        return services;
    }

    private static ValueTask RefuseAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return new ValueTask(ApiProblem.WriteAsync(
            context.HttpContext, ApiProblem.From(context.HttpContext, StatusCodes.Status429TooManyRequests)));
    }
}
