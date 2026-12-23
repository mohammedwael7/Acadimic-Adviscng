using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicAdvising.Application.Common.Messaging;

public static class HandlerRegistration
{
    private static readonly Dictionary<Type, Type> Wrappers = new()
    {
        [typeof(ICommandHandler<,>)] = typeof(ValidatingCommandHandler<,>),
        [typeof(IQueryHandler<,>)] = typeof(ValidatingQueryHandler<,>),
    };

    /// <summary>Registers every handler and validator of the assembly. Each handler is wrapped by the input check.</summary>
    public static IServiceCollection AddHandlersFrom(this IServiceCollection services, Assembly assembly)
    {
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        var handlers =
            from type in assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && Wrappers.ContainsKey(contract.GetGenericTypeDefinition())
            select (type, contract);

        foreach (var (handler, contract) in handlers)
        {
            if (services.Any(s => s.ServiceType == contract))
            {
                throw new InvalidOperationException($"{contract} has more than one handler. One is {handler}.");
            }

            var wrapper = Wrappers[contract.GetGenericTypeDefinition()]
                .MakeGenericType(contract.GetGenericArguments());
            services.AddScoped(handler);
            services.AddScoped(contract, provider =>
                ActivatorUtilities.CreateInstance(provider, wrapper, provider.GetRequiredService(handler)));
        }

        return services;
    }
}
