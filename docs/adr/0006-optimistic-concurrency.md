# 6. Optimistic concurrency: rowversion, root update and a filtered unique index

**Status:** Accepted

## Context

The sharpest race in the system: several members book the last seat of a class at the same
moment, each in its own request. Each request loads the session, sees a free seat and adds a
confirmed booking. Without protection, all of them succeed and the class is overbooked.

Locking rows for the whole request would serialize every booking and hold locks across the
network round trips. Contention is short and rare, so optimistic concurrency fits better.

## Decision

1. **Rowversion on every aggregate root.** SQL Server bumps the `rowversion` column on every
   update. EF Core adds `WHERE RowVersion = @original` to the UPDATE; if another request saved
   first, no row matches and EF Core throws `DbUpdateConcurrencyException`.
2. **Every change updates the root row.** The pitfall: a rowversion only protects rows that are
   actually updated. Adding a booking inserts into `Bookings` and leaves `ClassSessions`
   untouched, so the check would silently be skipped. Every `ClassSession` method therefore
   sets `UpdatedAtUtc`, which guarantees the session row is part of every save.
3. **Retry on fresh data.** `EfUnitOfWork` turns the EF exception into
   `ConcurrencyConflictException`. The transaction decorator discards all tracked changes and
   runs the handler again, up to three attempts. The retried request sees the new state, so the
   loser of the race gets the domain's own answer ("you are on the waitlist", or "class full").
   After three conflicts it returns `Persistence.ConcurrencyConflict` (409).
4. **A filtered unique index as a second line of defense.** `UX_Bookings_OneActiveBookingPerMember`
   on `(ClassSessionId, MemberId) WHERE Status IN ('Confirmed', 'Waitlisted')`. A violation is
   treated like a concurrency conflict, so the retry turns it into `ClassSession.AlreadyBooked`.

5. **The check never depends on the clock.** EF Core skips the session UPDATE when the new
   `UpdatedAtUtc` equals the stored one (a frozen clock, two saves in one tick). `EfUnitOfWork`
   therefore marks the session row modified whenever one of its bookings changes.
6. **No reader/writer deadlocks.** The first migration turns on `READ_COMMITTED_SNAPSHOT`, so
   loading a session never waits on, or deadlocks with, another request's write. Azure SQL
   Database has it on by default. A writer chosen as a deadlock victim was rolled back, so it is
   treated as a conflict and retried. Found by the parallel test: without snapshot reads, one
   run in about six crashed a request as a deadlock victim.
7. **One retry mechanism.** EF Core's `EnableRetryOnFailure` is deliberately not used: replaying
   a SaveChanges whose commit succeeded but whose acknowledgement was lost would tell a member
   their saved booking failed. That rare case surfaces as a 500 instead of a wrong answer.
   Only the booking index is mapped to a conflict; other unique violations are real errors.

## Consequences

- An integration test fires 20 parallel bookings at a 3-seat class on a real SQL Server and checks
  that exactly the first three successful saves are confirmed, the rest are waitlisted up to the
  limit, and every failure is `Full` or a conflict. Another sends the same member five times at
  once and checks only one booking exists.
- Under extreme contention some requests return 409 and the client must retry. For a gym class,
  that is acceptable.
- Handlers must be safe to run more than once. They are: they only load, call one domain method,
  and return.
