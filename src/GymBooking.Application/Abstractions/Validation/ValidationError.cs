using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Validation;

/// <summary>
/// A request that broke one or more validation rules. Carries every failure at once, so the
/// caller can fix all of them in one go. Each inner error's code is the name of the field.
/// </summary>
public sealed record ValidationError(IReadOnlyList<Error> Errors)
    : Error("Validation.Failed", "One or more fields are not valid.", ErrorType.Validation);