using GymBooking.Application.Abstractions.Validation;

namespace GymBooking.Api.Errors;

internal static class ValidationErrorExtensions
{
    /// <summary>Groups the failures by field, the shape RFC 9457 validation problems use.</summary>
    public static Dictionary<string, string[]> ToFieldErrors(this ValidationError error) =>
        error.Errors
            .GroupBy(failure => failure.Code, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.Description).ToArray(), StringComparer.Ordinal);
}