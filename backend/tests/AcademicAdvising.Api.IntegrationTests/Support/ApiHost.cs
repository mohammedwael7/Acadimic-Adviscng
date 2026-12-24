using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using AcademicAdvising.Application.Common.Messaging;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace AcademicAdvising.Api.IntegrationTests.Support;

/// <summary>The real API with the probe endpoints added and its log kept in memory.</summary>
public sealed class ApiHost : WebApplicationFactory<Program>, ILogEventSink
{
    // Nothing listens on this port, so a test that needs no database cannot reach one by accident.
    public const string NoDatabase = "Server=localhost,1;Connect Timeout=1;Encrypt=false";

    public const string SigningKey = "a-key-that-exists-only-in-the-tests-and-is-long-enough-for-hs512-too";

    private readonly Dictionary<string, string> _settings = new()
    {
        [$"ConnectionStrings:{DependencyInjection.ConnectionStringName}"] = NoDatabase,
        ["Jwt:SigningKey"] = SigningKey,
        ["Cors:AllowedOrigins:0"] = "https://app.test",

        // A test that moves the clock must not start the jobs by accident.
        ["Jobs:Enabled"] = "false",
    };

    public string EnvironmentName { get; init; } = "Production";

    /// <summary>Set it to move the time in a test.</summary>
    public TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>Set it to read the emails instead of sending them.</summary>
    public FakeMailServer? Mail { get; init; }

    public ConcurrentQueue<LogEvent> Logs { get; } = [];

    public ApiHost With(string key, string value)
    {
        _settings[key] = value;
        return this;
    }

    public void Emit(LogEvent logEvent) => Logs.Enqueue(logEvent);

    public HttpClient Https() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ILogEventSink>(this);
            services.AddSingleton(Clock);
            if (Mail is not null)
            {
                services.AddSingleton<IEmailSender>(Mail);
            }

            services.AddHandlersFrom(typeof(ApiHost).Assembly);
            services.AddControllers().AddApplicationPart(typeof(ApiHost).Assembly);
        });
    }
}

internal static class HttpExtensions
{
    public static CancellationToken Token => TestContext.Current.CancellationToken;

    public static async Task<JsonElement> ProblemAsync(this HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal(status, body.GetProperty("status").GetInt32());
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.Equal($"https://httpstatuses.io/{status}", body.GetProperty("type").GetString());
        Assert.StartsWith("00-", body.GetProperty("traceId").GetString());
        Assert.Contains(body.GetProperty("title").GetString()!, c => c is >= '\u0600' and <= '\u06FF');
        return body;
    }
}
