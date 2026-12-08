namespace GymBooking.Api.Controllers.Requests;

/// <summary>
/// Body of <c>POST /api/class-sessions</c>. Times are UTC instants. The class is scheduled at the
/// signed-in staff member's own gym, so the body has no gym id.
/// </summary>
public sealed record ScheduleClassSessionRequest(
    string Title,
    string InstructorName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int Capacity);

/// <summary>Body of <c>POST /api/class-sessions/{id}/cancel</c>. The reason is sent to every booked member.</summary>
public sealed record CancelClassSessionRequest(string Reason);