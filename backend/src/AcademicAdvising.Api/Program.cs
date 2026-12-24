using System.Text.Json.Serialization;
using AcademicAdvising.Api.Auth;
using AcademicAdvising.Api.Configuration;
using AcademicAdvising.Api.ErrorHandling;
using AcademicAdvising.Api.Jobs;
using AcademicAdvising.Api.Observability;
using AcademicAdvising.Application;
using AcademicAdvising.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddApiLogging(builder.Configuration, builder.Environment);
builder.Services.AddApiErrors();
builder.Services.AddApiVersions();
builder.Services.AddApiCors();
builder.Services.AddApiRateLimiting();
builder.Services.AddApiAuth();
builder.Services.AddApiJobs();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

// The order matters. Logging is outermost, so it sees the final status of every request. CORS comes before the
// rate limiter, so the browser lets the frontend read a 429.
app.UseApiLogging();
app.UseApiErrors();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
if (app.Environment.IsDevelopment())
{
    // After the redirect, because a browser drops the token when a request moves from http to https.
    app.UseSwaggerPage();
}

app.UseCors();
app.UseRateLimiter();
app.UseApiAuth();

// Closed by default: an endpoint is public only when it says [AllowAnonymous].
app.MapControllers().RequireAuthorization();
app.MapApiHealth();

app.Run();
