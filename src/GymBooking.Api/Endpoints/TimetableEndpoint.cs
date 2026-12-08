using System.Globalization;
using GymBooking.Api.Errors;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Gyms.Queries.GetTimetable;
using GymBooking.Domain.Abstractions;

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
            .WithDescription("Classes starting from 'from' (an ISO 8601 instant; default: now) for 'days' days (default 7, at most 31), with free seats. No sign-in needed.")
            .Produces<TimetableResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();

    /// <remarks>
    /// <paramref name="from"/> and <paramref name="days"/> are bound as text and parsed here. Typed
    /// binding would answer bad input such as <c>?days=abc</c> with an exception (Development) or a
    /// bare 400 (elsewhere) instead of the usual validation problem.
    /// </remarks>
    internal static async Task<IResult> GetTimetableAsync(
        string slug,
        string? from,
        string? days,
        IQueryHandler<GetTimetableQuery, TimetableResponse> handler,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var failures = new List<Error>();

        var fromUtc = clock.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(from)
            && !DateTimeOffset.TryParse(from, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out fromUtc))
        {
            failures.Add(Error.Validation("from", "'from' must be an ISO 8601 date and time, for example 2026-12-09T00:00:00Z."));
        }

        var dayCount = GetTimetableQuery.DefaultDays;
        if (!string.IsNullOrWhiteSpace(days)
            && !int.TryParse(days, NumberStyles.Integer, CultureInfo.InvariantCulture, out dayCount))
        {
            failures.Add(Error.Validation("days", $"'days' must be a whole number between 1 and {GetTimetableQuery.MaxDays}."));
        }

        if (failures.Count > 0)
        {
            return Result.Failure(new ValidationError(failures)).ToProblem();
        }

        var query = GetTimetableQuery.Create(slug, fromUtc, dayCount);
        if (query.IsFailure)
        {
            return query.ToProblem();
        }

        var result = await handler.HandleAsync(query.Value, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblem();
    }
}