using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>A request to read state. Never changes anything.</summary>
/// <typeparam name="TResponse">The DTO returned on success.</typeparam>
public interface IQuery<TResponse>;

/// <summary>
/// Handles one query. The query and its DTO live in Application; the handler lives in
/// Infrastructure and projects straight from the database, without loading aggregates.
/// </summary>
public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken);
}