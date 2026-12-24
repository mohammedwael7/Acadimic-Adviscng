using System.Net;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The page to try the endpoints by hand. It exists in Development only.</summary>
[Trait("Task", "T02.8")]
[Trait("Gate", "T02")]
public sealed class SwaggerTests
{
    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task The_page_exists_in_development_only(string environment, HttpStatusCode expected)
    {
        using var host = new ApiHost { EnvironmentName = environment };
        using var client = host.Https();

        Assert.Equal(expected, (await client.GetAsync("/swagger/index.html", Token)).StatusCode);
    }

    [Fact]
    public async Task Only_the_endpoints_that_need_a_token_ask_for_one()
    {
        using var host = new ApiHost { EnvironmentName = "Development" };
        using var client = host.Https();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json", Token));

        var scheme = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal(("http", "bearer"), (scheme.GetProperty("type").GetString(), scheme.GetProperty("scheme").GetString()));

        var paths = document.RootElement.GetProperty("paths");
        var closed = paths.GetProperty("/api/v1/students/me/contact").GetProperty("put");
        Assert.True(Assert.Single(closed.GetProperty("security").EnumerateArray()).TryGetProperty("Bearer", out _));
        var open = paths.GetProperty("/api/v1/auth/staff/login").GetProperty("post");
        Assert.False(open.TryGetProperty("security", out _));
        Assert.Equal("Signs an advisor, a coordinator or an admin in.", open.GetProperty("summary").GetString());
    }
}
