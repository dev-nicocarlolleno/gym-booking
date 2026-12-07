using GymBooking.Domain.Abstractions;

namespace GymBooking.Api.Errors;

internal static class ErrorTypeExtensions
{
    /// <summary>The one place that maps an expected failure to an HTTP status code.</summary>
    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status422UnprocessableEntity,
    };
}