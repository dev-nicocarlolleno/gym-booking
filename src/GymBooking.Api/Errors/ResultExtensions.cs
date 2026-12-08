using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Api.Errors;

/// <summary>Turns a failed <see cref="Result"/> into an RFC 9457 problem response for minimal APIs.</summary>
internal static class ResultExtensions
{
    public const string ErrorCodeKey = "errorCode";

    public static IResult ToProblem(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            throw new InvalidOperationException("A successful result cannot be turned into a problem.");
        }

        if (result.Error is ValidationError validation)
        {
            return TypedResults.ValidationProblem(
                validation.ToFieldErrors(),
                detail: validation.Description,
                extensions: new Dictionary<string, object?> { [ErrorCodeKey] = validation.Code });
        }

        return TypedResults.Problem(
            detail: result.Error.Description,
            statusCode: result.Error.Type.ToStatusCode(),
            extensions: new Dictionary<string, object?> { [ErrorCodeKey] = result.Error.Code });
    }
}