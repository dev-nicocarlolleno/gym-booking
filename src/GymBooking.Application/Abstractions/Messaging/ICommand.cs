using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>A request to change state that returns no value.</summary>
public interface ICommand;

/// <summary>A request to change state that returns a value, usually the id of what was created.</summary>
/// <typeparam name="TResponse">The value returned on success.</typeparam>
public interface ICommand<TResponse>;

/// <summary>
/// Handles one command: loads the aggregate, calls its behavior and returns the result.
/// Handlers never save. Logging, validation and the transaction (which commits through
/// <see cref="Persistence.IUnitOfWork"/> only on success) are DI decorators around the handler,
/// so no mediator library is needed.
/// </summary>
public interface ICommandHandler<in TCommand>
    where TCommand : ICommand
{
    Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

/// <inheritdoc cref="ICommandHandler{TCommand}"/>
public interface ICommandHandler<in TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken);
}