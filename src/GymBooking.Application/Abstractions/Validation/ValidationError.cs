using GymBooking.Domain.Abstractions;

namespace GymBooking.Application.Abstractions.Validation;

/// <summary>
/// A request that broke one or more validation rules. Carries every failure at once, so the
/// caller can fix all of them in one go. Each inner error's code is the name of the field.
/// </summary>
public sealed record ValidationError(IReadOnlyList<Error> Errors)
    : Error(ErrorCode, "One or more fields are not valid.", ErrorType.Validation)
{
    /// <summary>The code of every validation failure, wherever it was caught.</summary>
    public const string ErrorCode = "Validation.Failed";

    /// <summary>Equal when the same failures are listed in the same order, like every other <see cref="Error"/> compares by value.</summary>
    public bool Equals(ValidationError? other) =>
        other is not null && base.Equals(other) && Errors.SequenceEqual(other.Errors);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        foreach (var error in Errors)
        {
            hash.Add(error);
        }

        return hash.ToHashCode();
    }
}