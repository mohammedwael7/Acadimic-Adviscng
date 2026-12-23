using Serilog.Context;

namespace AcademicAdvising.Api.Observability;

/// <summary>
/// Gives each request one id that is on all its log lines and in its response, so a complaint can be traced.
/// Only a GUID is accepted from the caller: it fits AuditLogs.CorrelationId and cannot forge a log line.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    /// <summary>The id of the request, for the audit entries it writes.</summary>
    public static Guid? Of(HttpContext context) => context.Items[HeaderName] as Guid?;

    public async Task InvokeAsync(HttpContext context)
    {
        var id = Guid.TryParse(context.Request.Headers[HeaderName], out var sent) ? sent : Guid.NewGuid();
        context.Items[HeaderName] = id;

        // The error handler clears the headers, so this one is added at the last moment.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = id.ToString();
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", id))
        {
            await next(context);
        }
    }
}
