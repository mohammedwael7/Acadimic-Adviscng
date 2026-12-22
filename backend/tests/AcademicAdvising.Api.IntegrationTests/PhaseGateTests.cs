using System.Net;
using System.Net.Http.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Api.Observability;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>
/// The gate of phase T02: the frontend sends one form four times, and every part of the API takes its turn on
/// one host. The other tests check each part alone.
/// </summary>
[Trait("Gate", "T02")]
public sealed class PhaseGateTests
{
    [Fact]
    public async Task A_form_goes_from_wrong_to_refused_to_accepted()
    {
        using var host = new ApiHost().With("RateLimiting:Login:PermitLimit", "1");
        using var client = host.Https();
        client.DefaultRequestHeaders.Add("Origin", "https://app.test");
        var id = Guid.NewGuid().ToString();
        client.DefaultRequestHeaders.Add(CorrelationIdMiddleware.HeaderName, id);

        await (await SendAsync(new { name = "أ", credits = "x" })).ProblemAsync(400, "INVALID_REQUEST");
        await (await SendAsync(new { name = "", credits = 15 })).ProblemAsync(400, "INVALID_REQUEST");
        await (await SendAsync(new { name = "أ", credits = 20 })).ProblemAsync(422, "RULE_VIOLATION");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(new { name = "أ", credits = 15 })).StatusCode);

        await client.GetAsync("/api/v1/probe/limited", Token);
        var limited = await client.GetAsync("/api/v1/probe/limited", Token);
        CheckHeaders(limited);
        await limited.ProblemAsync(429, "TOO_MANY_REQUESTS");

        async Task<HttpResponseMessage> SendAsync(object body)
        {
            var response = await client.PostAsJsonAsync("/api/v1/probe", body, Token);
            CheckHeaders(response);
            return response;
        }

        void CheckHeaders(HttpResponseMessage response)
        {
            Assert.Equal(id, Assert.Single(response.Headers.GetValues(CorrelationIdMiddleware.HeaderName)));
            Assert.Equal("https://app.test",
                Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        }
    }
}
