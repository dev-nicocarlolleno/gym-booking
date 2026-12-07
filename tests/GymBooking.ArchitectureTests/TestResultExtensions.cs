using TestResult = NetArchTest.Rules.TestResult;

namespace GymBooking.ArchitectureTests;

internal static class TestResultExtensions
{
    /// <summary>Fails with the names of the offending types, so a broken rule is easy to fix.</summary>
    public static void ShouldPass(this TestResult result)
    {
        var failing = result.FailingTypes?.Select(type => type.FullName) ?? [];

        result.IsSuccessful.ShouldBeTrue($"Types breaking the rule: {string.Join(", ", failing)}");
    }
}