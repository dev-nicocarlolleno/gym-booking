using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Application layer: command and query handlers and the decorator pipeline
    /// (logging, validation, transaction). Use cases are added from v0.2.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }
}