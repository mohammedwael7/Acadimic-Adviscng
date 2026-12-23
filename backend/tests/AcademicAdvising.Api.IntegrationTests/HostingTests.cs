using System.Net;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using Microsoft.Extensions.Options;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T02.7")]
public sealed class HostingTests : IDisposable
{
    private readonly ApiHost _host = new();

    private static async Task<HttpResponseMessage> PreflightAsync(HttpClient client, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/probe");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return await client.SendAsync(request, Token);
    }

    [Fact]
    public async Task The_configured_frontend_may_call_the_api()
    {
        using var client = _host.Https();
        var response = await PreflightAsync(client, "https://app.test");

        Assert.Equal("https://app.test", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Any_other_site_may_not()
    {
        using var client = _host.Https();
        var response = await PreflightAsync(client, "https://evil.test");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("https://app.test/")]
    [InlineData("app.test")]
    public void A_wrong_origin_setting_stops_the_api_from_starting(string origin)
    {
        using var host = new ApiHost().With("Cors:AllowedOrigins:0", origin);

        Assert.Throws<OptionsValidationException>(() => host.Https());
    }

    [Fact]
    public async Task Too_many_logins_get_a_429_with_the_time_to_wait()
    {
        using var host = new ApiHost().With("RateLimiting:Login:PermitLimit", "2");
        using var client = host.Https();
        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/probe/limited", Token)).StatusCode);
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/probe/limited");
        request.Headers.Add("Origin", "https://app.test");
        var refused = await client.SendAsync(request, Token);

        await refused.ProblemAsync(429, "TOO_MANY_REQUESTS");
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        // Without this header the browser hides the 429 from the frontend.
        Assert.True(refused.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/probe/log", Token)).StatusCode);
    }

    [Fact]
    public void A_zero_login_limit_stops_the_api_from_starting()
    {
        using var host = new ApiHost().With("RateLimiting:Login:PermitLimit", "0");

        Assert.Throws<OptionsValidationException>(() => host.Https());
    }

    [Theory]
    [InlineData("/api/v2/probe/log")]
    [InlineData("/api/probe/log")]
    public async Task Only_version_1_exists(string path)
    {
        using var client = _host.Https();
        await (await client.GetAsync(path, Token)).ProblemAsync(404, "NOT_FOUND");
    }

    [Fact]
    public async Task The_api_description_shows_the_real_paths()
    {
        using var host = new ApiHost { EnvironmentName = "Development" };
        using var client = host.Https();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json", Token));

        Assert.Contains(document.RootElement.GetProperty("paths").EnumerateObject(), p => p.Name == "/api/v1/probe");
    }

    [Fact]
    public async Task The_api_is_alive_even_without_its_database()
    {
        using var client = _host.Https();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", Token)).StatusCode);
    }

    [Fact]
    public async Task The_api_is_not_ready_without_its_database_and_does_not_say_why()
    {
        using var client = _host.Https();
        var response = await client.GetAsync("/health/ready", Token);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync(Token));
    }

    public void Dispose() => _host.Dispose();
}
