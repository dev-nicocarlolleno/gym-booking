using FluentValidation;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Behaviors;
using GymBooking.Application.ClassSessions.Commands.CancelClassSession;
using GymBooking.Application.ClassSessions.Commands.ScheduleClassSession;
using GymBooking.Domain.ClassSessions;
using GymBooking.Domain.Gyms;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application.UnitTests.Behaviors;

/// <summary>Runs commands through the real <see cref="DependencyInjection.AddApplication"/> registrations.</summary>
public sealed class PipelineTests : IDisposable
{
    private readonly TestWorld _world = new();
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public PipelineTests()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(_world.Clock)
            .AddSingleton<IGymRepository>(_world.Gyms)
            .AddSingleton<IMemberRepository>(_world.Members)
            .AddSingleton<IClassSessionRepository>(_world.ClassSessions)
            .AddSingleton<IUnitOfWork>(_world.UnitOfWork)
            .AddApplication();

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        _scope = _provider.CreateScope();
    }

    private ICommandHandler<ScheduleClassSessionCommand, ClassSessionId> Schedule =>
        _scope.ServiceProvider.GetRequiredService<ICommandHandler<ScheduleClassSessionCommand, ClassSessionId>>();

    private ScheduleClassSessionCommand ValidCommand(GymId? gymId = null) =>
        new(gymId ?? _world.Gym.Id, "Spin", "Jo Tan", TestWorld.Now.AddDays(2), TestWorld.Now.AddDays(2).AddHours(1), 12);

    [Fact]
    public void ResolvedHandler_IsWrappedLoggingFirst()
    {
        Schedule.ShouldBeOfType<LoggingCommandHandlerDecorator<ScheduleClassSessionCommand, ClassSessionId>>();
        _scope.ServiceProvider.GetRequiredService<ICommandHandler<CancelClassSessionCommand>>()
            .ShouldBeOfType<LoggingCommandHandlerDecorator<CancelClassSessionCommand>>();
    }

    [Fact]
    public async Task ValidCommand_RunsTheHandlerAndSavesOnce()
    {
        var result = await Schedule.HandleAsync(ValidCommand(), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _world.ClassSessions.Items.ShouldHaveSingleItem();
        _world.UnitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsEveryFailure_AndNeverReachesTheHandler()
    {
        var invalid = ValidCommand() with { Title = "", Capacity = 0 };

        var result = await Schedule.HandleAsync(invalid, TestContext.Current.CancellationToken);

        var error = result.Error.ShouldBeOfType<ValidationError>();
        error.Errors.Select(failure => failure.Code).ShouldBe(["Title", "Capacity"], ignoreOrder: true);
        _world.ClassSessions.Items.ShouldBeEmpty();
        _world.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task FailedCommand_IsNotSaved()
    {
        var result = await Schedule.HandleAsync(ValidCommand(gymId: GymId.New()), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(GymErrors.NotFound);
        _world.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public void EveryCommand_HasAValidator()
    {
        var commandTypes = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(type => type.GetInterfaces().Any(IsCommandInterface) && !type.IsAbstract);

        foreach (var commandType in commandTypes)
        {
            var validatorType = typeof(IEnumerable<>).MakeGenericType(typeof(IValidator<>).MakeGenericType(commandType));
            var validators = (IEnumerable<object>)_scope.ServiceProvider.GetRequiredService(validatorType);

            validators.ShouldNotBeEmpty($"{commandType.Name} has no validator");
        }
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }

    private static bool IsCommandInterface(Type type) =>
        type == typeof(ICommand) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommand<>));
}