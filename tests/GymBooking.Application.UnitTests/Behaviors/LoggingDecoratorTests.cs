using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Behaviors;
using GymBooking.Application.UnitTests.Fakes;
using GymBooking.Domain.Abstractions;
using Microsoft.Extensions.Logging;

namespace GymBooking.Application.UnitTests.Behaviors;

public sealed class LoggingDecoratorTests
{
    private sealed record SampleCommand : ICommand;

    private sealed class ThrowingHandler : ICommandHandler<SampleCommand>
    {
        public Task<Result> HandleAsync(SampleCommand command, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Database is down");
    }

    private sealed class FailingHandler : ICommandHandler<SampleCommand>
    {
        public Task<Result> HandleAsync(SampleCommand command, CancellationToken cancellationToken) =>
            Task.FromResult(Result.Failure(Error.Conflict("Sample.Conflict", "Conflict")));
    }

    [Fact]
    public async Task HandlerThatThrows_IsLoggedAsAnError_AndTheExceptionStillPropagates()
    {
        using var logs = new CapturingLoggerProvider();
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(logs));
        var decorator = new LoggingCommandHandlerDecorator<SampleCommand>(new ThrowingHandler(), factory, new TestWorld().Clock);

        await Should.ThrowAsync<InvalidOperationException>(() => decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken));

        var entry = logs.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Error);
        entry.Message.ShouldContain("SampleCommand threw");
        entry.Exception.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task FailedResult_IsLoggedAsAWarningWithTheErrorCode()
    {
        using var logs = new CapturingLoggerProvider();
        using var factory = LoggerFactory.Create(builder => builder.AddProvider(logs));
        var decorator = new LoggingCommandHandlerDecorator<SampleCommand>(new FailingHandler(), factory, new TestWorld().Clock);

        await decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken);

        var entry = logs.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldContain("Sample.Conflict");
    }
}