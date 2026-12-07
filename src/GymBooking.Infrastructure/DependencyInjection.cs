using GymBooking.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the Infrastructure layer: the clock and background job settings now;
    /// persistence, read-side query handlers, identity and the outbox in later releases.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // One clock for the whole app. Tests swap it for FakeTimeProvider.
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<BackgroundJobsOptions>()
            .Bind(configuration.GetSection(BackgroundJobsOptions.SectionName))
            .Validate(
                options => options.All().All(job => job.Options.Interval > TimeSpan.Zero),
                "Every background job interval must be greater than zero.")
            .ValidateOnStart();

        return services;
    }
}