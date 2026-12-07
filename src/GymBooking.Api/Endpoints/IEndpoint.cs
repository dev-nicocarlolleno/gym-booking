namespace GymBooking.Api.Endpoints;

/// <summary>
/// A group of minimal API routes. Implementations are found by reflection at startup, so adding
/// an endpoint means adding one class and nothing else.
/// </summary>
internal interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}