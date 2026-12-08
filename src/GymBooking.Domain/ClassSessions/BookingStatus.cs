namespace GymBooking.Domain.ClassSessions;

public enum BookingStatus
{
    /// <summary>Waiting for a seat. Promoted to Confirmed, in booking order, when one frees up.</summary>
    Waitlisted = 0,

    /// <summary>Holds a seat.</summary>
    Confirmed = 1,

    /// <summary>Attended. Still holds the seat.</summary>
    CheckedIn = 2,

    /// <summary>Held a seat but did not check in before the session ended.</summary>
    NoShow = 3,

    /// <summary>Cancelled in time, or cancelled because the session was cancelled.</summary>
    Cancelled = 4,

    /// <summary>A confirmed seat cancelled after the policy's cutoff.</summary>
    LateCancelled = 5,

    /// <summary>Still waitlisted when the session ended.</summary>
    Expired = 6,
}