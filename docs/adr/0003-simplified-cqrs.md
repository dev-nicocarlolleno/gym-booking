# 3. Simplified CQRS: one database, read handlers in Infrastructure

**Status:** Accepted

## Context

Writes must protect invariants (capacity, waitlist order, one active booking per member), which
needs the aggregates. Reads, such as the timetable or "my booking", only need a few columns and
some counts. Loading whole aggregates for them wastes work, and shaping DTOs inside the domain
would leak presentation concerns into it.

## Decision

- **One database, two models.** No separate read store and no event-sourced projections.
- **Commands** load aggregates through repositories, call one domain method and commit through
  the unit of work (ADR 4 pipeline).
- **Queries** are defined in Application (`GetTimetableQuery` and its DTOs), so the contract
  belongs to the use case. Their handlers live in Infrastructure and project straight from the
  `DbContext` with `AsNoTracking()`, counting seats in SQL. Application stays free of EF Core.
- A command returns only an id. When the client needs more (for example whether a booking was
  confirmed or waitlisted), the controller runs the matching query after the command succeeds.

## Consequences

- Reads never lock or track aggregates and stay cheap as bookings grow.
- The seat rule ("Confirmed or CheckedIn holds a seat") exists in the domain and again in the
  query projections. Integration tests compare both through the API so they cannot drift silently.
- Query input rules that every caller must share live on the query itself (`GetTimetableQuery.Create`).
