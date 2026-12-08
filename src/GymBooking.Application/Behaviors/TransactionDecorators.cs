using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Behaviors;

/// <summary>
/// Innermost decorator: commits the command's changes in one transaction, but only when the
/// handler succeeded. Handlers never save themselves. If another request changed the same data
/// first, the changes are discarded and the whole handler runs again on fresh data, so the losing
/// request sees the new state (for example "class full, you are on the waitlist").
/// </summary>
internal static class Transaction
{
    public const int MaxAttempts = 3;

    public static async Task<TResult> RunAsync<TResult>(
        Func<Task<TResult>> handle,
        IUnitOfWork unitOfWork,
        Func<Error, TResult> toFailure,
        CancellationToken cancellationToken)
        where TResult : Result
    {
        for (var attempt = 1; ; attempt++)
        {
            var result = await handle();
            if (result.IsFailure)
            {
                return result;
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return result;
            }
            catch (ConcurrencyConflictException)
            {
                unitOfWork.DiscardChanges();

                if (attempt == MaxAttempts)
                {
                    return toFailure(PersistenceErrors.ConcurrencyConflict);
                }

                cancellationToken.ThrowIfCancellationRequested();
            }
        }
    }
}

/// <inheritdoc cref="Transaction"/>
internal sealed class TransactionCommandHandlerDecorator<TCommand>(
    ICommandHandler<TCommand> inner,
    IUnitOfWork unitOfWork) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken) =>
        Transaction.RunAsync(
            () => inner.HandleAsync(command, cancellationToken),
            unitOfWork,
            Result.Failure,
            cancellationToken);
}

/// <inheritdoc cref="Transaction"/>
internal sealed class TransactionCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IUnitOfWork unitOfWork) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken) =>
        Transaction.RunAsync(
            () => inner.HandleAsync(command, cancellationToken),
            unitOfWork,
            Result.Failure<TResponse>,
            cancellationToken);
}