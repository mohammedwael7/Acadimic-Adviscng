using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using Serilog.Events;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T02.4")]
public sealed class ErrorTests : IDisposable
{
    private readonly ApiHost _host = new();
    private readonly HttpClient _client;

    public ErrorTests() => _client = _host.Https();

    private Task<HttpResponseMessage> GetAsync(string path) => _client.GetAsync($"/api/v1/probe/{path}", Token);

    [Theory]
    [InlineData("Unauthorized", 401, "UNAUTHENTICATED")]
    [InlineData("Forbidden", 403, "FORBIDDEN")]
    [InlineData("NotFound", 404, "NOT_FOUND")]
    [InlineData("Conflict", 409, "CONFLICT")]
    public async Task Each_error_type_has_its_status(string type, int status, string code) =>
        await (await GetAsync($"error/{type}")).ProblemAsync(status, code);

    [Fact]
    public async Task A_broken_rule_is_a_422_with_its_rule_code()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/probe", new { name = "أ", credits = 20 }, Token);

        var body = await response.ProblemAsync(422, "RULE_VIOLATION");
        Assert.Equal("لا يمكن تأكيد التسجيل", body.GetProperty("title").GetString());
        var error = Assert.Single(body.GetProperty("errors").EnumerateArray());
        Assert.Equal("CREDIT_MAX", error.GetProperty("ruleCode").GetString());
        Assert.Equal("Fail", error.GetProperty("severity").GetString());
        Assert.Contains("19", error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task An_unexpected_exception_is_a_500_that_reveals_nothing_and_is_logged()
    {
        var response = await GetAsync("throw/unexpected");

        await response.ProblemAsync(500, "INTERNAL_ERROR");
        var text = await response.Content.ReadAsStringAsync(Token);
        Assert.DoesNotContain(ProbeController.Secret, text);
        Assert.DoesNotContain("Exception", text);
        Assert.Contains(_host.Logs,
            l => l.Level == LogEventLevel.Error && l.Exception?.Message == ProbeController.Secret);
    }

    [Fact]
    public async Task A_concurrent_change_is_a_409() =>
        await (await GetAsync("throw/concurrency")).ProblemAsync(409, "CONFLICT");

    [Fact]
    public async Task A_domain_rule_is_a_422_with_its_code_but_not_its_english_message()
    {
        var response = await GetAsync("throw/domain");

        await response.ProblemAsync(422, "ALREADY_STREAMED");
        Assert.DoesNotContain(ProbeController.Secret, await response.Content.ReadAsStringAsync(Token));
    }

    [Fact]
    public async Task An_unknown_route_is_a_404_problem() =>
        await (await _client.GetAsync("/nowhere", Token)).ProblemAsync(404, "NOT_FOUND");

    [Fact]
    public async Task A_plain_NotFound_from_a_controller_has_the_same_shape() =>
        await (await GetAsync("not-found")).ProblemAsync(404, "NOT_FOUND");

    [Fact]
    public async Task A_wrong_method_is_a_problem_too() =>
        await (await _client.DeleteAsync("/api/v1/probe", Token)).ProblemAsync(405, "METHOD_NOT_ALLOWED");

    [Theory]
    [InlineData("""{ "name": "أ", "credits": "many" }""", "credits")]
    [InlineData("""{ "name": """, null)]
    public async Task Unreadable_json_is_a_400_in_the_same_shape(string json, string? field)
    {
        var response = await _client.PostAsync(
            "/api/v1/probe", new StringContent(json, Encoding.UTF8, "application/json"), Token);

        var body = await response.ProblemAsync(400, "INVALID_REQUEST");
        var text = body.GetRawText();
        Assert.DoesNotContain("System.", text);
        Assert.DoesNotContain("ProbeCommand", text);
        if (field is not null)
        {
            Assert.Contains(body.GetProperty("errors").EnumerateArray(),
                e => e.GetProperty("field").GetString() == field);
        }
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
    }
}

[Trait("Task", "T02.6")]
public sealed class ValidationEndpointTests : IDisposable
{
    private readonly ApiHost _host = new();

    [Fact]
    public async Task Invalid_input_is_a_400_that_names_the_field()
    {
        using var client = _host.Https();
        var response = await client.PostAsJsonAsync("/api/v1/probe", new { name = "", credits = 3 }, Token);

        var body = await response.ProblemAsync(400, "INVALID_REQUEST");
        var error = Assert.Single(body.GetProperty("errors").EnumerateArray());
        Assert.Equal("name", error.GetProperty("field").GetString());
    }

    [Fact]
    public async Task A_valid_request_returns_camel_case_json_with_text_enums()
    {
        using var client = _host.Https();
        var response = await client.PostAsJsonAsync("/api/v1/probe", new { name = "أ", credits = 3 }, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("Pass", body.GetProperty("severity").GetString());
    }

    public void Dispose() => _host.Dispose();
}
