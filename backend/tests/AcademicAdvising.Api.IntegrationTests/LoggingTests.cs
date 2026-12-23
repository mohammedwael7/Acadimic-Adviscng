using System.Text.Json;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Api.Observability;
using Serilog;
using Serilog.Formatting.Compact;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

[Trait("Task", "T02.5")]
public sealed class LoggingTests : IDisposable
{
    private readonly ApiHost _host = new();
    private readonly HttpClient _client;

    public LoggingTests() => _client = _host.Https();

    private async Task<string> CorrelationIdAsync(string? sent, string path = "/api/v1/probe/log")
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (sent is not null)
        {
            request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, sent);
        }

        var response = await _client.SendAsync(request, Token);
        return Assert.Single(response.Headers.GetValues(CorrelationIdMiddleware.HeaderName));
    }

    [Fact]
    public async Task A_request_without_an_id_gets_a_new_one() =>
        Assert.NotEqual(Guid.Empty, Guid.Parse(await CorrelationIdAsync(null)));

    [Fact]
    public async Task The_callers_id_is_returned_and_is_on_every_log_line_of_the_request()
    {
        var id = Guid.NewGuid().ToString();

        Assert.Equal(id, await CorrelationIdAsync(id));
        Assert.True(await LoggedAsync("Login"));
        Assert.True(await LoggedAsync("HTTP"));

        // The request line is written after the response has been sent, so it may arrive a moment later.
        async Task<bool> LoggedAsync(string start)
        {
            for (var i = 0; i < 100; i++)
            {
                if (_host.Logs.Any(l => l.MessageTemplate.Text.StartsWith(start)
                    && l.Properties.TryGetValue("CorrelationId", out var value) && value.ToString().Contains(id)))
                {
                    return true;
                }

                await Task.Delay(20, Token);
            }

            return false;
        }
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("forged\\nline")]
    public async Task Any_other_value_is_replaced(string sent) =>
        Assert.NotEqual(sent, await CorrelationIdAsync(sent));

    [Fact]
    public async Task A_failed_request_still_returns_its_id()
    {
        var id = Guid.NewGuid().ToString();

        Assert.Equal(id, await CorrelationIdAsync(id, "/api/v1/probe/throw/unexpected"));
    }

    [Fact]
    public async Task Personal_data_is_masked_at_any_depth()
    {
        await CorrelationIdAsync(null);

        var line = Assert.Single(_host.Logs, l => l.MessageTemplate.Text.StartsWith("Login")).RenderMessage();
        Assert.DoesNotContain("29901011234567", line);
        Assert.DoesNotContain("ZAG-1", line);
        Assert.DoesNotContain("p@ss", line);
        Assert.Contains("login", line);
    }

    [Fact]
    public void A_national_id_inside_an_exception_is_masked_and_the_line_stays_valid_json()
    {
        using var output = new StringWriter();
        using (var logger = new LoggerConfiguration().WriteTo.Sink(new WriterSink(
            new MaskingTextFormatter(new CompactJsonFormatter()), output)).CreateLogger())
        {
            logger.Error(new InvalidOperationException("The duplicate key value is (29901011234567)."),
                "Took {Elapsed}", 0.12345678901234);
        }

        var line = output.ToString();
        Assert.DoesNotContain("29901011234567", line);
        using var json = JsonDocument.Parse(line);
        Assert.Equal(0.12345678901234, json.RootElement.GetProperty("Elapsed").GetDouble());
    }

    public void Dispose()
    {
        _client.Dispose();
        _host.Dispose();
    }

    private sealed class WriterSink(Serilog.Formatting.ITextFormatter formatter, TextWriter output)
        : Serilog.Core.ILogEventSink
    {
        public void Emit(Serilog.Events.LogEvent logEvent) => formatter.Format(logEvent, output);
    }
}
