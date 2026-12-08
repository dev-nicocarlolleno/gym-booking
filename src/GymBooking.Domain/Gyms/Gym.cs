using System.Text.RegularExpressions;
using GymBooking.Domain.Abstractions;

namespace GymBooking.Domain.Gyms;

/// <summary>A gym: the tenant that owns members and class sessions, and sets the booking rules.</summary>
public sealed partial class Gym : AggregateRoot<GymId>
{
    public const int MaxNameLength = 100;

    private Gym(GymId id, string name, string slug, string timeZoneId, BookingPolicy bookingPolicy)
        : base(id)
    {
        Name = name;
        Slug = slug;
        TimeZoneId = timeZoneId;
        BookingPolicy = bookingPolicy;
    }

    /// <summary>For EF Core only. The ORM sets every property after construction.</summary>
    private Gym()
    {
        Name = null!;
        Slug = null!;
        TimeZoneId = null!;
        BookingPolicy = null!;
    }

    public string Name { get; private set; }

    /// <summary>URL-friendly name used by the public timetable, for example <c>downtown-fitness</c>.</summary>
    public string Slug { get; }

    /// <summary>Used to show times in the gym's local time. All stored times are UTC.</summary>
    public string TimeZoneId { get; }

    public BookingPolicy BookingPolicy { get; private set; }

    public static Result<Gym> Create(string name, string slug, string timeZoneId, BookingPolicy bookingPolicy)
    {
        ArgumentNullException.ThrowIfNull(bookingPolicy);

        var nameResult = ValidateName(name);
        if (nameResult.IsFailure)
        {
            return nameResult.Error;
        }

        if (string.IsNullOrEmpty(slug) || !SlugPattern().IsMatch(slug))
        {
            return GymErrors.InvalidSlug;
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
        {
            return GymErrors.UnknownTimeZone;
        }

        return new Gym(GymId.New(), nameResult.Value, slug, timeZoneId, bookingPolicy);
    }

    public Result Rename(string name)
    {
        var nameResult = ValidateName(name);
        if (nameResult.IsFailure)
        {
            return nameResult.Error;
        }

        Name = nameResult.Value;
        return Result.Success();
    }

    /// <summary>Applies to bookings made, cancelled or checked in from now on.</summary>
    public void ChangeBookingPolicy(BookingPolicy bookingPolicy)
    {
        ArgumentNullException.ThrowIfNull(bookingPolicy);
        BookingPolicy = bookingPolicy;
    }

    private static Result<string> ValidateName(string name)
    {
        var trimmed = name?.Trim();

        return string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxNameLength
            ? GymErrors.NameRequired
            : trimmed;
    }

    [GeneratedRegex("^(?=.{3,50}$)[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}