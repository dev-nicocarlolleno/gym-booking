using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Members;

/// <summary>
/// An email address with a basic shape check. Ownership is proven by the identity provider, not here.
/// Kept as typed for display, but compared without regard to case, so one person cannot register twice.
/// </summary>
public sealed record Email
{
    public const int MaxLength = 254;

    private Email(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<Email> Create(string? value)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return MemberErrors.EmailRequired;
        }

        var at = trimmed.IndexOf('@', StringComparison.Ordinal);
        var isValid = trimmed.Length <= MaxLength
            && at > 0
            && at == trimmed.LastIndexOf('@')
            && at < trimmed.Length - 1
            && !trimmed.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));

        return isValid ? new Email(trimmed) : MemberErrors.EmailInvalid;
    }

    public bool Equals(Email? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Value);

    public override string ToString() => Value;
}