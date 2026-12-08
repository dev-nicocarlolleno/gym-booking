using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Members;

/// <summary>An email address with a basic shape check. Ownership is proven by the identity provider, not here.</summary>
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
            && !trimmed.Contains(' ', StringComparison.Ordinal);

        return isValid ? new Email(trimmed) : MemberErrors.EmailInvalid;
    }

    public override string ToString() => Value;
}