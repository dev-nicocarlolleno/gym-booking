using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.UnitTests.Abstractions;

public sealed class ResultTests
{
    private static readonly Error SampleError = Error.Conflict("Sample.Conflict", "Something conflicts.");

    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Failure_CarriesTheError()
    {
        var result = Result.Failure(SampleError);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SampleError);
    }

    [Fact]
    public void Failure_WithNoError_Throws()
    {
        Should.Throw<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void SuccessWithValue_ExposesTheValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
    }

    [Fact]
    public void FailureWithValue_ReadingTheValue_Throws()
    {
        var result = Result.Failure<int>(SampleError);

        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void ImplicitConversions_FromValueAndError_BuildTheMatchingResult()
    {
        Result<string> fromValue = "booked";
        Result<string> fromError = SampleError;
        Result plainFromError = SampleError;

        fromValue.Value.ShouldBe("booked");
        fromError.Error.ShouldBe(SampleError);
        plainFromError.IsFailure.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErrorType.Validation)]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Failure)]
    public void ErrorFactories_SetTheType(ErrorType type)
    {
        var error = type switch
        {
            ErrorType.Validation => Error.Validation("Code", "Description"),
            ErrorType.NotFound => Error.NotFound("Code", "Description"),
            ErrorType.Conflict => Error.Conflict("Code", "Description"),
            ErrorType.Forbidden => Error.Forbidden("Code", "Description"),
            _ => Error.Failure("Code", "Description"),
        };

        error.Type.ShouldBe(type);
    }
}