# 2. Bookings inside the ClassSession aggregate

**Status:** Accepted

## Context

The core rule is "confirmed bookings never exceed a session's capacity". A related rule is that
when a seat frees up, the first member on the waitlist gets it. Both must hold even when many
members book the last seats at the same moment.

An invariant can only be enforced in one transaction if it sits inside one aggregate. If
`Booking` were its own aggregate, the capacity rule would have to live in SQL or behind a lock.

## Decision

`Booking` is a child entity of `ClassSession`. Every change to a booking goes through a
`ClassSession` method: `Book`, `CancelBooking`, `CheckIn`, `Complete` and `Cancel`.

- The booking states form a state machine (`Booking.CanTransition`). Anything not listed is rejected.
- Promotion from the waitlist happens inside `CancelBooking`, in the same call. No background job.
  The caller passes the waitlisted members, and the session skips anyone who has since been
  suspended or whose membership has lapsed.
- A seat given away after the cancellation cutoff is marked as short notice. If that member then
  does not show up, no no-show is recorded against them.
- `Book` takes the `Member` to read its id, gym and membership, and the `Gym` to read the booking
  policy. Passing another gym throws, so only the session's own rules can apply. The session keeps
  only ids; aggregates never hold references to each other.
- Booking order (`Sequence`) is worked out from the stored bookings, so it stays correct after the
  session is loaded from the database.
- Every method sets `UpdatedAtUtc` on the session, so the session row is updated whenever a
  booking changes. With a `rowversion` column (step 3) the concurrency check then covers the
  whole aggregate.

## Consequences

- The capacity and waitlist rules are plain C# with fast unit tests, no database needed.
- Loading a session loads its bookings. That is at most capacity plus waitlist (a few hundred
  rows), which is acceptable.
- Two members booking the same session at once conflict on the session row; the loser retries.
