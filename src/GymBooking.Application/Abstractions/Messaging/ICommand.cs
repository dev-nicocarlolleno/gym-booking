using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>A request to change state that returns no value.</summary>
public interface ICommand;

/// <summary>A request to change state that returns a value, usually the id of what was created.</summary>
/// <typeparam name="TResponse">The value returned on success.</typeparam>
public interface ICommand<TResponse>;

/// <summary>
/// Handles one command: loads the aggregate, calls its behavior and commits through
/// <see cref="Persistence.IUnitOfWork"/>. Logging, validation and transactions are added
/// around it as DI decorators, so no mediator library is needed.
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