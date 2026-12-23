using System.Text.Json.Serialization;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AcademicAdvising.Api.ErrorHandling;

public static class ErrorHandlingSetup
{
    public static IServiceCollection AddApiErrors(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = c => ApiProblem.Unify(c.HttpContext, c.ProblemDetails));
        // PostConfigure, because AddControllers sets its own factory whatever the order of the calls.
        services.PostConfigure<ApiBehaviorOptions>(
            options => options.InvalidModelStateResponseFactory = Unreadable);
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        return services;
    }

    public static void UseApiErrors(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(context => ApiProblem.WriteAsync(
            context.HttpContext, ApiProblem.From(context.HttpContext, context.HttpContext.Response.StatusCode)));
    }

    /// <summary>
    /// The body could not be read at all, so no validator saw it. The framework's own messages are English and
    /// name C# types, so only the field is passed on.
    /// </summary>
    private static ObjectResult Unreadable(ActionContext context)
    {
        var fields = context.ModelState
            .Where(entry => entry.Value?.ValidationState == ModelValidationState.Invalid)
            .Select(entry => entry.Key)
            .Where(key => key.StartsWith("$.", StringComparison.Ordinal))
            .Select(key => new FieldError(JsonPath.Of(key[2..]), "القيمة غير صالحة"))
            .ToList();
        var problem = ApiProblem.From(context.HttpContext, Error.Validation(fields));
        return new ObjectResult(problem) { StatusCode = problem.Status };
    }
}
