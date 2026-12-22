using AcademicAdvising.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace AcademicAdvising.Api.Configuration;

public static class HealthSetup
{
    /// <summary>
    /// Live: the process runs, so do not restart it. Ready: the database is usable, so send traffic. Both answer
    /// with one word, and the reason goes to the log.
    /// </summary>
    public static void MapApiHealth(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(DependencyInjection.ReadyTag),
        });
    }
}
