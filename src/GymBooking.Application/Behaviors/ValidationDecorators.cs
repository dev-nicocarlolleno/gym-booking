using FluentValidation;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Behaviors;

/// <summary>
/// Runs every FluentValidation validator for the command. On failure the handler never runs and
/// the caller gets a <see cref="ValidationError"/> listing every broken rule.
/// </summary>
internal sealed class ValidationCommandHandlerDecorator<TCommand>(
    ICommandHandler<TCommand> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var error = await CommandValidation.ValidateAsync(command, validators, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        return await inner.HandleAsync(command, cancellationToken);
    }
}

/// <inheritdoc cref="ValidationCommandHandlerDecorator{TCommand}"/>
internal sealed class ValidationCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var error = await CommandValidation.ValidateAsync(command, validators, cancellationToken);
        if (error is not null)
        {
            return error;
        }

        return await inner.HandleAsync(command, cancellationToken);
    }
}

internal static class CommandValidation
{
    public static async Task<ValidationError?> ValidateAsync<TCommand>(
        TCommand command,
        IEnumerable<IValidator<TCommand>> validators,
        CancellationToken cancellationToken)
    {
        var failures = new List<Error>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(command, cancellationToken);
            failures.AddRange(result.Errors.Select(failure => Error.Validation(failure.PropertyName, failure.ErrorMessage)));
        }

        return failures.Count == 0 ? null : new ValidationError(failures);
    }
}