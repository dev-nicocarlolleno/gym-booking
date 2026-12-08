using FluentValidation;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers every command handler and validator in this assembly, then wraps each handler in
    /// the pipeline: Logging, then Validation, then Transaction, then the handler itself.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var assembly = typeof(DependencyInjection).Assembly;

        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<>)).Where(IsConcreteHandler), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)).Where(IsConcreteHandler), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        services.AddValidatorsFromAssembly(assembly, ServiceLifetime.Scoped, includeInternalTypes: true);

        // Scrutor wraps in registration order, so the last decorator added runs first.
        services.Decorate(typeof(ICommandHandler<>), typeof(TransactionCommandHandlerDecorator<>));
        services.Decorate(typeof(ICommandHandler<>), typeof(ValidationCommandHandlerDecorator<>));
        services.Decorate(typeof(ICommandHandler<>), typeof(LoggingCommandHandlerDecorator<>));

        services.Decorate(typeof(ICommandHandler<,>), typeof(TransactionCommandHandlerDecorator<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(ValidationCommandHandlerDecorator<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(LoggingCommandHandlerDecorator<,>));

        return services;
    }

    /// <summary>The decorators implement the handler interfaces too, but are open generic types.</summary>
    private static bool IsConcreteHandler(Type type) => !type.IsGenericTypeDefinition;
}