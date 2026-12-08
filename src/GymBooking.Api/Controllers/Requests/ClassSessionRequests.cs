namespace GymBooking.Api.Controllers.Requests;

/// <summary>Body of <c>POST /api/class-sessions</c>. Times are UTC instants.</summary>
public sealed record ScheduleClassSessionRequest(
    Guid GymId,
    string Title,
    string InstructorName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int Capacity);

/// <summary>Body of <c>POST /api/class-sessions/{id}/cancel</c>. The reason is sent to every booked member.</summary>
public sealed record CancelClassSessionRequest(string Reason);