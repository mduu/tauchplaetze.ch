using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Tauchplaetze.Core.CrossCutting.UseCases;

internal static class HandlerRegistration
{
    public static IServiceCollection AddHandlers(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(IsUseCase))
        {
            foreach (var contract in type.GetInterfaces().Where(IsHandlerContract))
            {
                services.AddScoped(contract, type);
            }
        }

        return services;
    }

    /// <summary>
    /// Ein Use Case: eine konkrete, nicht generische Klasse mit einem Handler-Contract.
    /// Offene generische Klassen sind Decorators um Use Cases (<see cref="Caching.CommandCacheEviction"/>), keine eigenen.
    /// </summary>
    public static bool IsUseCase(Type type) =>
        type is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false } && type.GetInterfaces().Any(IsHandlerContract);

    public static bool IsHandlerContract(Type candidate)
    {
        if (!candidate.IsGenericType)
        {
            return false;
        }

        var definition = candidate.GetGenericTypeDefinition();
        return definition == typeof(ICommandHandler<,>) || definition == typeof(IQueryHandler<,>);
    }
}
