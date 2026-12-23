using AcademicAdvising.Api.Observability;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace AcademicAdvising.Api.Configuration;

public sealed class CorsSettings
{
    /// <summary>The addresses of the frontend. Empty means that no other site may call the API from a browser.</summary>
    public string[] AllowedOrigins { get; init; } = [];

    // Browsers send the origin with no path or slash, so anything else would never match and fail silently.
    public bool AreValid() => AllowedOrigins.All(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https"
        && uri.GetLeftPart(UriPartial.Authority) == origin);
}

public static class CorsSetup
{
    public static IServiceCollection AddApiCors(this IServiceCollection services)
    {
        services.AddOptions<CorsSettings>().BindConfiguration("Cors")
            .Validate(s => s.AreValid(), "Cors:AllowedOrigins needs addresses like https://app.example.com")
            .ValidateOnStart();
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IOptions<CorsSettings>>((cors, settings) =>
            cors.AddDefaultPolicy(policy => policy
                .WithOrigins(settings.Value.AllowedOrigins)
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Authorization", "Content-Type", CorrelationIdMiddleware.HeaderName)
                .WithExposedHeaders("Retry-After", CorrelationIdMiddleware.HeaderName)));
        return services;
    }
}
