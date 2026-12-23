using AcademicAdvising.Application.Common.Persistence;
using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Infrastructure.DataLoading;
using AcademicAdvising.Infrastructure.Persistence;
using AcademicAdvising.Infrastructure.Persistence.Interceptors;
using AcademicAdvising.Infrastructure.Persistence.Repositories;
using AcademicAdvising.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<DataImporter>();
        return services;
    }

    private static string RequiredConnectionString(IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString(ConnectionStringName);
        return string.IsNullOrWhiteSpace(connection)
            ? throw new InvalidOperationException(
                $"The connection string '{ConnectionStringName}' is missing. See backend/README.md.")
            : connection;
    }
}
