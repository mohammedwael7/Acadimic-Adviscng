using System.Net;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Advisors;
using AcademicAdvising.Application.Auth;
using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Application.Recommendations;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Infrastructure;
using AcademicAdvising.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>The real API host. No test here opens a database connection.</summary>
[Trait("Task", "T02.3")]
public sealed class StartupTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    private WebApplicationFactory<Program> Host(string environment, string connection) =>
        _factory.WithWebHostBuilder(builder => builder
            .UseEnvironment(environment)
            .UseSetting("Jwt:SigningKey", ApiHost.SigningKey)
            .UseSetting($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", connection));

    [Fact]
    public async Task The_api_starts_and_describes_itself_in_development()
    {
        using var client = Host("Development", "Server=unused").CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_api_description_is_not_public_in_production()
    {
        using var client = Host("Production", "Server=unused").CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(typeof(IUnitOfWork))]
    [InlineData(typeof(IUserRepository))]
    [InlineData(typeof(IStudentRepository))]
    [InlineData(typeof(IRegistrationRequestRepository))]
    [InlineData(typeof(IEnrollmentRepository))]
    [InlineData(typeof(IAcademicRuleRepository))]
    [InlineData(typeof(IRefreshTokenRepository))]
    [InlineData(typeof(IRegistrationReader))]
    [InlineData(typeof(IRegistrationStore))]
    [InlineData(typeof(IRecommendationRepository))]
    [InlineData(typeof(IPasswordHasher))]
    [InlineData(typeof(ITokenIssuer))]
    [InlineData(typeof(IAuditTrail))]
    [InlineData(typeof(IRequestContext))]
    [InlineData(typeof(IStudentScope))]
    [InlineData(typeof(IStreamingRepository))]
    [InlineData(typeof(IMeetingRepository))]
    [InlineData(typeof(IAdvisingNoteRepository))]
    [InlineData(typeof(IMeetingNotifier))]
    [InlineData(typeof(IJobLock))]
    [InlineData(typeof(IRiskRepository))]
    [InlineData(typeof(INotifier))]
    [InlineData(typeof(INotificationRepository))]
    [InlineData(typeof(IEmailSender))]
    [InlineData(typeof(IEmailQueue))]
    [InlineData(typeof(IPasswordResetCodeRepository))]
    [InlineData(typeof(ICatalogRepository))]
    [InlineData(typeof(IStudentFileRepository))]
    [InlineData(typeof(IAdvisorRepository))]
    public void Every_port_has_an_implementation(Type port)
    {
        using var scope = Host("Development", "Server=unused").Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService(port));
    }

    [Fact]
    public void A_missing_connection_string_is_named_in_the_error()
    {
        using var scope = Host("Production", "").Services.CreateScope();

        var error = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<AppDbContext>());

        Assert.Contains(DependencyInjection.ConnectionStringName, error.Message);
    }

    public void Dispose() => _factory.Dispose();
}
