using Serilog;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Compact;
using Serilog.Formatting.Display;

namespace AcademicAdvising.Api.Observability;

public static class LoggingSetup
{
    /// <summary>Levels come from appsettings. The output is code, so that no setting can turn the masking off.</summary>
    public static IServiceCollection AddApiLogging(
        this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        ITextFormatter format = environment.IsDevelopment()
            ? new MessageTemplateTextFormatter(
                "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {CorrelationId}{NewLine}{Exception}")
            : new CompactJsonFormatter();
        return services.AddSerilog((provider, logger) => logger
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(provider)
            .Enrich.FromLogContext()
            .Enrich.With<SensitiveDataEnricher>()
            .WriteTo.Console(new MaskingTextFormatter(format)), preserveStaticLogger: true);
    }

    /// <summary>One line per request. The query string is not logged, because it may hold personal data.</summary>
    public static void UseApiLogging(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseSerilogRequestLogging(options =>
        {
            // The default is the static Log.Logger, which this application does not use.
            options.Logger = app.Services.GetRequiredService<Serilog.ILogger>();
            options.GetLevel = (context, _, exception) =>
                context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Debug
                : exception is not null || context.Response.StatusCode >= 500 ? LogEventLevel.Error
                : LogEventLevel.Information;
        });
    }
}
