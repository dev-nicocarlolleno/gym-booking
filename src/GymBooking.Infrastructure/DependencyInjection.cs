using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Infrastructure.Jobs;
using GymBooking.Infrastructure.Persistence.InMemory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Infrastructure layer: the clock, background job settings and (for now) an
    /// in-memory store; EF Core persistence, read-side query handlers, identity and the outbox later.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // One clock for the whole app. Tests swap it for FakeTimeProvider.
        services.AddSingleton(TimeProvider.System);

        // Temporary: replaced by EF Core and SQL Server in v0.2 step 3.
        services.AddSingleton<InMemoryStore>();
        services.AddScoped<InMemoryRequestLock>();
        services.AddScoped<IGymRepository, InMemoryGymRepository>();
        services.AddScoped<IMemberRepository, InMemoryMemberRepository>();
        services.AddScoped<IClassSessionRepository, InMemoryClassSessionRepository>();
        services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();

        services.AddOptions<BackgroundJobsOptions>()
            .Bind(configuration.GetSection(BackgroundJobsOptions.SectionName))
            .Validate(
                options => options.All().All(job => job.Options.Interval > TimeSpan.Zero),
                "Every background job interval must be greater than zero.")
            .ValidateOnStart();

        return services;
    }
}