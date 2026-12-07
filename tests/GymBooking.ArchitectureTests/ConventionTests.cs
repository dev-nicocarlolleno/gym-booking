using GymBooking.Api.Controllers;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.Abstractions;
using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>Coding conventions that keep the layers honest as features are added.</summary>
public sealed class ConventionTests
{
    public static TheoryData<Type> HandlerInterfaces =>
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
        typeof(IDomainEventHandler<>),
    ];

    [Theory]
    [MemberData(nameof(HandlerInterfaces))]
    public void Handlers_AreSealed(Type handlerInterface)
    {
        var result = Types.InAssemblies([Layers.Application, Layers.Infrastructure])
            .That()
            .ImplementInterface(handlerInterface)
            .Should()
            .BeSealed()
            .GetResult();

        result.ShouldPass();
    }

    [Fact]
    public void DomainEvents_AreSealed()
    {
        var result = Types.InAssembly(Layers.Domain)
            .That()
            .Inherit<DomainEvent>()
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .GetResult();

        result.ShouldPass();
    }

    [Fact]
    public void Controllers_InheritApiController()
    {
        var result = Types.InAssembly(Layers.Api)
            .That()
            .ResideInNamespace("GymBooking.Api.Controllers")
            .And()
            .AreNotAbstract()
            .And()
            .HaveNameEndingWith("Controller")
            .Should()
            .Inherit<ApiController>()
            .GetResult();

        result.ShouldPass();
    }
}