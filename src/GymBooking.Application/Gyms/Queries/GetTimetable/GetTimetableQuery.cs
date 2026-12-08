using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Abstractions;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.Gyms.Queries.GetTimetable;

/// <summary>The public timetable of one gym: classes starting in [FromUtc, ToUtc), no sign-in needed.</summary>
public sealed record GetTimetableQuery(string GymSlug, DateTimeOffset FromUtc, DateTimeOffset ToUtc) : IQuery<TimetableResponse>
{
    public const int DefaultDays = 7;
    public const int MaxDays = 31;

    /// <summary>Checks the range here, so every caller gets the same rule.</summary>
    public static Result<GetTimetableQuery> Create(string gymSlug, DateTimeOffset fromUtc, int days)
    {
        ArgumentNullException.ThrowIfNull(gymSlug);

        if (days is < 1 or > MaxDays)
        {
            return new ValidationError([Error.Validation("days", $"'days' must be between 1 and {MaxDays}.")]);
        }

        return new GetTimetableQuery(gymSlug.Trim(), fromUtc, fromUtc.AddDays(days));
    }
}

public sealed record TimetableResponse(string GymName, string GymSlug, string TimeZoneId, IReadOnlyList<TimetableEntry> Sessions);

public sealed record TimetableEntry(
    Guid Id,
    string Title,
    string InstructorName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int Capacity,
    int AvailableSeats,
    int WaitlistCount,
    ClassSessionStatus Status);