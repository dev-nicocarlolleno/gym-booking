namespace GymBooking.Api.Endpoints;

/// <summary>Liveness probe for the container host. Database checks are added with persistence.</summary>
internal sealed class HealthEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapHealthChecks("/health").WithDisplayName("Health");
}