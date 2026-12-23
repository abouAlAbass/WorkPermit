using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using WorkPermit.Application.Common.Behaviors;
using WorkPermit.Application.Common.Cqrs;

namespace WorkPermit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddScoped<IDispatcher, Dispatcher>();

        RegisterHandlers(services, assembly, typeof(ICommandHandler<,>));
        RegisterHandlers(services, assembly, typeof(IQueryHandler<,>));

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Pipeline execution order:
        // 1. Logging -> 2. ExceptionHandling -> 3. Authorization -> 4. Validation -> 5. Transaction
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ExceptionHandlingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

        return services;
    }

    private static void RegisterHandlers(IServiceCollection services, Assembly assembly, Type openHandlerInterface)
    {
        var handlerTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .Select(t => new
            {
                Implementation = t,
                Interfaces = t.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openHandlerInterface)
                    .ToArray()
            })
            .Where(x => x.Interfaces.Length > 0);

        foreach (var entry in handlerTypes)
        {
            foreach (var serviceInterface in entry.Interfaces)
            {
                services.AddScoped(serviceInterface, entry.Implementation);
            }
        }
    }
}
