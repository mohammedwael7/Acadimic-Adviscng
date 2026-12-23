using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Results;
using AcademicAdvising.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace AcademicAdvising.Api.ErrorHandling;

/// <summary>The last stop for exceptions. The log gets the details, and the client gets a safe answer.</summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client left, so nobody reads an answer and nothing is wrong with the server.
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var problem = exception switch
        {
            ConcurrencyConflictException => ApiProblem.From(httpContext, Error.Conflict()),
            // The message of a DomainException is English and for developers, so only its code goes out.
            DomainException domain => ApiProblem.From(
                httpContext, StatusCodes.Status422UnprocessableEntity, domain.Code),
            BadHttpRequestException bad => ApiProblem.From(httpContext, bad.StatusCode),
            _ => ApiProblem.From(httpContext, StatusCodes.Status500InternalServerError),
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogWarning(exception, "The request was refused with {Status}", problem.Status);
        }

        await ApiProblem.WriteAsync(httpContext, problem);
        return true;
    }
}
