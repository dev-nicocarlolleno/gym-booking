using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.UnitTests.Behaviors;

public sealed class ValidationErrorTests
{
    [Fact]
    public void ValidationErrors_WithTheSameFailures_AreEqual()
    {
        var first = new ValidationError([Error.Validation("Title", "Required.")]);
        var second = new ValidationError([Error.Validation("Title", "Required.")]);

        first.ShouldBe(second);
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void ValidationErrors_WithDifferentFailures_AreNotEqual()
    {
        var first = new ValidationError([Error.Validation("Title", "Required.")]);
        var second = new ValidationError([Error.Validation("Capacity", "Out of range.")]);

        first.ShouldNotBe(second);
    }
}