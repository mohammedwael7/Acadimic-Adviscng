using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AcademicAdvising.Api.Configuration;

/// <summary>The page at /swagger, where a developer signs in with a token and tries the endpoints.</summary>
public static class SwaggerSetup
{
    private const string Bearer = "Bearer";

    /// <summary>Gives the page its Authorize button, and a lock on every endpoint that needs a token.</summary>
    public static void DescribeSignIn(this OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[Bearer] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "The accessToken of a login endpoint, without the word Bearer.",
            };
            return Task.CompletedTask;
        });
        options.AddOperationTransformer((operation, context, _) =>
        {
            // The same rule as in Program: closed, unless the endpoint says [AllowAnonymous].
            if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security =
                    [new() { [new OpenApiSecuritySchemeReference(Bearer, context.Document)] = [] }];
            }

            return Task.CompletedTask;
        });
    }

    public static void UseSwaggerPage(this WebApplication app) => app.UseSwaggerUI(page =>
    {
        page.SwaggerEndpoint("/openapi/v1.json", "Academic Advising API v1");
        page.DocumentTitle = "Academic Advising API";
        page.EnableFilter();
        page.DisplayRequestDuration();

        // Keeps the token after a reload of the page.
        page.EnablePersistAuthorization();
    });
}
