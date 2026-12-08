using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.ClassSessions;

/// <summary>How many confirmed seats a class has.</summary>
public sealed record Capacity
{
    public const int Min = 1;
    public const int Max = 200;

    private Capacity(int value)
    {
        Value = value;
    }

    public int Value { get; }

    public static Result<Capacity> Create(int value) =>
        value is < Min or > Max ? ClassSessionErrors.InvalidCapacity : new Capacity(value);
}