using Asp.Versioning;

namespace AcademicAdvising.Api.Configuration;

public static class VersioningSetup
{
    /// <summary>The version is in the path: <c>[Route("api/v{version:apiVersion}/...")]</c> with <c>[ApiVersion(1)]</c>.</summary>
    public static IServiceCollection AddApiVersions(this IServiceCollection services)
    {
        services.AddApiVersioning(options => options.ApiVersionReader = new UrlSegmentApiVersionReader())
            .AddMvc()
            .AddApiExplorer(options =>
            {
                // Also the name of the document, so version 1 is described at /openapi/v1.json.
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            })
            .AddOpenApi(options => options.Document.DescribeSignIn());
        return services;
    }
}
