namespace GymBooking.Domain.Gyms;

/// <summary>Identifies a gym. Every other aggregate carries it, which makes the gym the tenant.</summary>
public readonly record struct GymId(Guid Value)
{
    public static GymId New() => new(Guid.CreateVersion7());
}