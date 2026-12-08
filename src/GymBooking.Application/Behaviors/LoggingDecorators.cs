using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace GymBooking.Application.Behaviors;

/// <summary>Outermost decorator: logs every command, its outcome (including exceptions) and how long it took.</summary>
internal sealed class LoggingCommandHandlerDecorator<TCommand>(
    ICommandHandler<TCommand> inner,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    private readonly ILogger _logger = loggerFactory.CreateLogger(CommandLog.Category);

    public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        try
        {
            var result = await inner.HandleAsync(command, cancellationToken);
            CommandLog.Outcome(_logger, typeof(TCommand).Name, result, timeProvider.GetElapsedTime(started));
            return result;
        }
        catch (Exception exception)
        {
            CommandLog.Threw(_logger, exception, typeof(TCommand).Name, timeProvider.GetElapsedTime(started).TotalMilliseconds);
            throw;
        }
    }
}

/// <inheritdoc cref="LoggingCommandHandlerDecorator{TCommand}"/>
internal sealed class LoggingCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private readonly ILogger _logger = loggerFactory.CreateLogger(CommandLog.Category);

    public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        try
        {
            var result = await inner.HandleAsync(command, cancellationToken);
            CommandLog.Outcome(_logger, typeof(TCommand).Name, result, timeProvider.GetElapsedTime(started));
            return result;
        }
        catch (Exception exception)
        {
            CommandLog.Threw(_logger, exception, typeof(TCommand).Name, timeProvider.GetElapsedTime(started).TotalMilliseconds);
            throw;
        }
    }
}

internal static partial class CommandLog
{
    public const string Category = "GymBooking.Application.Commands";

    public static void Outcome(ILogger logger, string command, Result result, TimeSpan elapsed)
    {
        if (result.IsSuccess)
        {
            Succeeded(logger, command, elapsed.TotalMilliseconds);
        }
        else
        {
            Failed(logger, command, result.Error.Code, elapsed.TotalMilliseconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Command} succeeded in {ElapsedMs:0.0} ms")]
    private static partial void Succeeded(ILogger logger, string command, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Command} failed with {ErrorCode} in {ElapsedMs:0.0} ms")]
    private static partial void Failed(ILogger logger, string command, string errorCode, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Command} threw after {ElapsedMs:0.0} ms")]
    public static partial void Threw(ILogger logger, Exception exception, string command, double elapsedMs);
}