using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.ClassSessions;

namespace GymBooking.Application.ClassSessions.Queries.GetClassSession;

/// <summary>One class session with its seat counts, for staff and for the member app.</summary>
public sealed record GetClassSessionQuery(ClassSessionId ClassSessionId) : IQuery<ClassSessionResponse>;

public sealed record ClassSessionResponse(
    Guid Id,
    Guid GymId,
    string Title,
    string InstructorName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int Capacity,
    int SeatsTaken,
    int AvailableSeats,
    int WaitlistCount,
    ClassSessionStatus Status,
    string? CancellationReason);