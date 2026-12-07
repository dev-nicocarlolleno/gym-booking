using GymBooking.Api.Errors;
using GymBooking.Domain.Abstractions;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.IntegrationTests;

public sealed class ErrorMappingTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Failure, 422)]
    public void ErrorType_MapsToStatusCode(ErrorType type, int expected)
    {
        type.ToStatusCode().ShouldBe(expected);
    }

    [Fact]
    public void FailedResult_BecomesProblemWithErrorCode()
    {
        var result = Result.Failure(Error.NotFound("Member.NotFound", "The member was not found."));

        var problem = result.ToProblem().ShouldBeOfType<ProblemHttpResult>();

        problem.StatusCode.ShouldBe(404);
        problem.ProblemDetails.Detail.ShouldBe("The member was not found.");
        problem.ProblemDetails.Extensions[ResultExtensions.ErrorCodeKey].ShouldBe("Member.NotFound");
    }

    [Fact]
    public void SuccessfulResult_CannotBecomeProblem()
    {
        Should.Throw<InvalidOperationException>(() => Result.Success().ToProblem());
    }
}