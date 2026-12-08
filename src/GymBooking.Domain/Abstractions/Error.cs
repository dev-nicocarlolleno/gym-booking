namespace GymBooking.Domain.Abstractions;

/// <summary>The kind of an expected failure. The API maps each kind to one HTTP status.</summary>
public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
}

/// <summary>
/// An expected failure, such as "the session is full". Bugs and infrastructure failures are
/// exceptions instead. Each aggregate keeps its errors in a static catalog (for example
/// <c>ClassSessionErrors</c>) so codes are stable and easy to find. Not sealed, so the
/// Application layer can add a validation error that carries every failed rule.
/// </summary>
/// <param name="Code">Stable, machine-readable code, for example <c>ClassSession.Full</c>.</param>
/// <param name="Description">Human-readable explanation.</param>
/// <param name="Type">The kind of failure.</param>
public record Error(string Code, string Description, ErrorType Type)
{
    /// <summary>The absence of an error, carried by successful results.</summary>
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static Error Failure(string code, string description) => new(code, description, ErrorType.Failure);

    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) => new(code, description, ErrorType.Conflict);

    public static Error Forbidden(string code, string description) => new(code, description, ErrorType.Forbidden);
}