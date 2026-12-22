using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Application;

public static class DependencyInjection
{
    /// <summary>Registers the use-case handlers. Feature threads add theirs here.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services) => services;
}
