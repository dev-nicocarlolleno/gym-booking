using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.ClassSessions.Queries.GetClassSession;
using GymBooking.Application.ClassSessions.Queries.GetMyBooking;
using GymBooking.Application.Gyms.Queries.GetTimetable;
using GymBooking.Infrastructure.Jobs;
using GymBooking.Infrastructure.Persistence;
using GymBooking.Infrastructure.Persistence.Repositories;
using GymBooking.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "GymBooking";

    /// <summary>Matches docker-compose.yml. A throwaway password for a local container, never used anywhere else.</summary>
    internal const string LocalDevelopmentConnectionString =
        "Server=localhost,1433;Database=GymBooking;User Id=sa;Password=GymBooking_Dev_Pa55word;TrustServerCertificate=True";

    /// <summary>
    /// Registers the Infrastructure layer: the clock, background job settings and EF Core
    /// persistence on SQL Server and the read-side query handlers; identity and the outbox later.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // One clock for the whole app. Tests swap it for FakeTimeProvider.
        services.AddSingleton(TimeProvider.System);

        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"The '{ConnectionStringName}' connection string is missing.");

        // No EF Core retry strategy on purpose: replaying a SaveChanges whose commit succeeded but
        // whose acknowledgement was lost would report a saved booking as failed. The transaction
        // decorator is the one retry, rerunning the whole command on fresh data (ADR 6).
        services.AddDbContext<GymBookingDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IGymRepository, GymRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IClassSessionRepository, ClassSessionRepository>();

        // Read side: query handlers project straight from the DbContext, without aggregates.
        services.AddScoped<IQueryHandler<GetClassSessionQuery, ClassSessionResponse>, GetClassSessionQueryHandler>();
        services.AddScoped<IQueryHandler<GetMyBookingQuery, BookingResponse>, GetMyBookingQueryHandler>();
        services.AddScoped<IQueryHandler<GetTimetableQuery, TimetableResponse>, GetTimetableQueryHandler>();

        services.AddHealthChecks().AddDbContextCheck<GymBookingDbContext>("database", tags: [HealthTags.Ready]);

        services.AddOptions<BackgroundJobsOptions>()
            .Bind(configuration.GetSection(BackgroundJobsOptions.SectionName))
            .Validate(
                options => options.All().All(job => job.Options.Interval > TimeSpan.Zero),
                "Every background job interval must be greater than zero.")
            .ValidateOnStart();

        return services;
    }
}

public static class HealthTags
{
    /// <summary>Checks that must pass before the app takes traffic, such as the database.</summary>
    public const string Ready = "ready";
}