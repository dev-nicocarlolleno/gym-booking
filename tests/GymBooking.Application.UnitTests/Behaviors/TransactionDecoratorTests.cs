using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Behaviors;
using GymBooking.Application.UnitTests.Fakes;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.UnitTests.Behaviors;

public sealed class TransactionDecoratorTests
{
    private sealed record SampleCommand : ICommand;

    private sealed class CountingHandler(Result result) : ICommandHandler<SampleCommand>
    {
        public int Calls { get; private set; }

        public Task<Result> HandleAsync(SampleCommand command, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Success_IsSavedOnce()
    {
        var handler = new CountingHandler(Result.Success());
        var decorator = new TransactionCommandHandlerDecorator<SampleCommand>(handler, _unitOfWork);

        (await decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken)).IsSuccess.ShouldBeTrue();

        _unitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Failure_IsNeverSaved()
    {
        var handler = new CountingHandler(Result.Failure(Error.Conflict("Sample.Conflict", "Conflict")));
        var decorator = new TransactionCommandHandlerDecorator<SampleCommand>(handler, _unitOfWork);

        await decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken);

        _unitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task ConcurrencyConflict_DiscardsChangesAndRunsTheHandlerAgain()
    {
        _unitOfWork.ConflictsToThrow = 1;
        var handler = new CountingHandler(Result.Success());
        var decorator = new TransactionCommandHandlerDecorator<SampleCommand>(handler, _unitOfWork);

        var result = await decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        handler.Calls.ShouldBe(2);
        _unitOfWork.DiscardCount.ShouldBe(1);
    }

    [Fact]
    public async Task ConflictOnEveryAttempt_GivesUpWithAConflictError()
    {
        _unitOfWork.ConflictsToThrow = Transaction.MaxAttempts;
        var handler = new CountingHandler(Result.Success());
        var decorator = new TransactionCommandHandlerDecorator<SampleCommand>(handler, _unitOfWork);

        var result = await decorator.HandleAsync(new SampleCommand(), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(PersistenceErrors.ConcurrencyConflict);
        handler.Calls.ShouldBe(Transaction.MaxAttempts);
    }

    [Fact]
    public async Task ConflictAfterCancellation_StopsInsteadOfRunningAgain()
    {
        using var cancellation = new CancellationTokenSource();
        _unitOfWork.ConflictsToThrow = 1;
        var handler = new CountingHandler(Result.Success());
        var decorator = new TransactionCommandHandlerDecorator<SampleCommand>(handler, _unitOfWork);
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => decorator.HandleAsync(new SampleCommand(), cancellation.Token));

        handler.Calls.ShouldBe(1);
    }
}