using GymBooking.Api.Errors;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Gyms.Queries.GetTimetable;

namespace GymBooking.Api.Endpoints;

/// <summary>
/// Public, read-only and anonymous: a small edge endpoint, so a minimal API rather than a
/// controller. It calls the same kind of handler and shares the same problem mapping.
/// </summary>
internal sealed class TimetableEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/api/public/gyms/{slug}/timetable", GetTimetableAsync)
            .WithName("GetPublicTimetable")
            .WithTags("Public")
            .WithSummary("The public timetable of a gym")
            .WithDescription("Classes starting from 'from' (default: now) for 'days' days (default 7, at most 31), with free seats. No sign-in needed.")
            .Produces<TimetableResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();

    internal static async Task<IResult> GetTimetableAsync(
        string slug,
        DateTimeOffset? from,
        int? days,
        IQueryHandler<GetTimetableQuery, TimetableResponse> handler,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var query = GetTimetableQuery.Create(slug, from ?? clock.GetUtcNow(), days ?? GetTimetableQuery.DefaultDays);
        if (query.IsFailure)
        {
            return query.ToProblem();
        }

        var result = await handler.HandleAsync(query.Value, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }
}