using AcademicAdvising.Application.Advising;
using AcademicAdvising.Application.Advisors;
using AcademicAdvising.Application.Auth;
using AcademicAdvising.Application.Catalog;
using AcademicAdvising.Application.Common.Jobs;
using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Application.FollowUp;
using AcademicAdvising.Application.ImprovementPlans;
using AcademicAdvising.Application.Notifications;
using AcademicAdvising.Application.Recommendations;
using AcademicAdvising.Application.Registration;
using AcademicAdvising.Application.Results;
using AcademicAdvising.Application.Streaming;
using AcademicAdvising.Application.Students;
using AcademicAdvising.Infrastructure.Advising;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Email;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Persistence.Interceptors;
using AcademicAdvising.Infrastructure.Persistence.Repositories;
using AcademicAdvising.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AcademicAdvising.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The connection string is never in Git: use User Secrets locally and an environment variable elsewhere.</summary>
    public const string ConnectionStringName = "AcademicAdvising";

    /// <summary>Marks the health checks that decide whether the API can take traffic.</summary>
    public const string ReadyTag = "ready";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<EntityRulesInterceptor>();
        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseSqlServer(RequiredConnectionString(configuration))
            .AddInterceptors(provider.GetRequiredService<EntityRulesInterceptor>()));

        services.AddLogging();
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: [ReadyTag], timeout: TimeSpan.FromSeconds(5));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IRegistrationRequestRepository, RegistrationRequestRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IAcademicRuleRepository, AcademicRuleRepository>();
        services.AddScoped<ICurriculumRepository, CurriculumRepository>();
        services.AddScoped<IStudentSummaryRepository, StudentSummaryRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IStudentFileRepository, StudentFileRepository>();

        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IRegistrationReader, RegistrationReader>();
        services.AddScoped<IRegistrationStore, RegistrationStore>();
        services.AddScoped<IRecommendationRepository, RecommendationRepository>();

        services.AddScoped<IMeetingRepository, MeetingRepository>();
        services.AddScoped<IAdvisingNoteRepository, AdvisingNoteRepository>();
        services.AddScoped<IMeetingNotifier, MeetingNotifier>();
        services.AddScoped<IImprovementPlanRepository, ImprovementPlanRepository>();

        services.AddOptions<JwtSettings>().Bind(configuration.GetSection(JwtSettings.Section))
            .ValidateDataAnnotations()
            .Validate(s => s.HasStrongKey(), "Jwt:SigningKey is missing or shorter than 32 bytes. See backend/README.md.")
            .ValidateOnStart();
        services.AddOptions<LoginSettings>().Bind(configuration.GetSection(LoginSettings.Section))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(provider => ToPolicy(provider.GetRequiredService<IOptions<LoginSettings>>().Value));
        services.AddSingleton(
            provider => ToResetPolicy(provider.GetRequiredService<IOptions<LoginSettings>>().Value));
        services.AddScoped<IPasswordResetCodeRepository, PasswordResetCodeRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenIssuer, TokenIssuer>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.TryAddScoped<IRequestContext, NoRequestContext>();
        services.AddScoped<DataImporter>();
        services.AddScoped<IStreamingRepository, StreamingRepository>();
        services.AddScoped<IResultsRepository, ResultsRepository>();
        services.AddScoped<IAdvisorRepository, AdvisorRepository>();
        services.AddFollowUp(configuration);
        return services;
    }

    /// <summary>Risks, notifications, email and the background jobs behind them (T10).</summary>
    private static void AddFollowUp(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IJobLock, JobLock>();
        services.AddScoped<IRiskRepository, RiskRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddOptions<EmailSettings>().Bind(configuration.GetSection(EmailSettings.Section))
            .ValidateDataAnnotations()
            .Validate(s => s.HasSender(), "Email:FromAddress must be an email address. See backend/README.md.")
            .ValidateOnStart();
        services.AddSingleton(provider => ToPolicy(provider.GetRequiredService<IOptions<EmailSettings>>().Value));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IEmailQueue, EmailQueue>();
    }

    private static EmailPolicy ToPolicy(EmailSettings settings) => new(
        settings.IsEnabled, settings.MaxAttempts, TimeSpan.FromMinutes(settings.FirstRetryMinutes));

    private static AuthPolicy ToPolicy(LoginSettings settings) => new(
        settings.MaxFailedAttempts, TimeSpan.FromMinutes(settings.LockMinutes),
        TimeSpan.FromDays(settings.SessionDays), settings.MinPasswordLength);

    private static PasswordResetPolicy ToResetPolicy(LoginSettings settings) => new(
        TimeSpan.FromMinutes(settings.ResetCodeMinutes), settings.ResetMaxAttempts,
        TimeSpan.FromSeconds(settings.ResetResendSeconds));

    private static string RequiredConnectionString(IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString(ConnectionStringName);
        return string.IsNullOrWhiteSpace(connection)
            ? throw new InvalidOperationException(
                $"The connection string '{ConnectionStringName}' is missing. See backend/README.md.")
            : connection;
    }
}
