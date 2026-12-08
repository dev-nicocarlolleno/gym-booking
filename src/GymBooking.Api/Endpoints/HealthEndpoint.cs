using GymBooking.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace GymBooking.Api.Endpoints;

/// <summary>
/// <c>/health</c> is liveness: the process is up, nothing else is checked.
/// <c>/health/ready</c> is readiness: the database answers too.
/// </summary>
internal sealed class HealthEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false })
            .WithDisplayName("Liveness");

        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(HealthTags.Ready) })
            .WithDisplayName("Readiness");
    }
}