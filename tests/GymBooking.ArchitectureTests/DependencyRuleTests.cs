using NetArchTest.Rules;

namespace GymBooking.ArchitectureTests;

/// <summary>Dependencies point inward only: Api -> Infrastructure -> Application -> Domain.</summary>
public sealed class DependencyRuleTests
{
    [Fact]
    public void Domain_DependsOnNoOtherLayer()
    {
        var result = Types.InAssembly(Layers.Domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                Layers.ApplicationNamespace,
                Layers.InfrastructureNamespace,
                Layers.ApiNamespace,
                Layers.EntityFrameworkCore,
                Layers.AspNetCore)
            .GetResult();

        result.ShouldPass();
    }

    [Fact]
    public void Domain_ReferencesOnlyTheBaseClassLibrary()
    {
        var references = Layers.Domain.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty);

        references.ShouldAllBe(name => name.StartsWith("System", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DependsOnNeitherInfrastructureNorApi()
    {
        var result = Types.InAssembly(Layers.Application)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.InfrastructureNamespace, Layers.ApiNamespace)
            .GetResult();

        result.ShouldPass();
    }

    [Fact]
    public void Application_DoesNotUseEntityFrameworkOrAspNetCore()
    {
        var result = Types.InAssembly(Layers.Application)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.EntityFrameworkCore, Layers.AspNetCore)
            .GetResult();

        result.ShouldPass();
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnApi()
    {
        var result = Types.InAssembly(Layers.Infrastructure)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.ApiNamespace)
            .GetResult();

        result.ShouldPass();
    }
}