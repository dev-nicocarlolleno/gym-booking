# Architecture

## Goal

Model gym class booking with real rules (capacity, waitlist, cancellation windows, no-shows)
and keep the code organized so each rule has one obvious home.

## Layers and the dependency rule

```
src/
  GymBooking.Domain/          Abstractions/, Gyms/, Members/, ClassSessions/
  GymBooking.Application/     Abstractions/, Behaviors/ (decorators), ClassSessions/Commands|Queries/<UseCase>/, Gyms/Queries/
  GymBooking.Infrastructure/  Jobs/, Persistence/ (DbContext, Configurations/, Repositories/, Migrations/), Queries/; Outbox/ later
  GymBooking.Api/             Controllers/, Endpoints/, Errors/, Identity/, Program.cs
tests/
  GymBooking.Domain.UnitTests/
  GymBooking.Application.UnitTests/
  GymBooking.Api.IntegrationTests/
  GymBooking.ArchitectureTests/
```

- **Domain** has no project references and no NuGet packages. A test checks it references
  only the base class library.
- **Application** holds use cases and the interfaces (ports) they need. It never sees EF Core
  or ASP.NET Core.
- **Infrastructure** implements those ports. Query handlers live here so they can project
  with EF Core directly.
- **Api** is the composition root. `Program.cs` is the only file that knows every layer.

Inside each layer, code is grouped by feature (`ClassSessions/Commands/BookClassSession/`),
not by technical type.

## Domain model

Three aggregates. They reference each other by id only.

| Aggregate | Holds | Behavior |
| --- | --- | --- |
| `Gym` | Name, slug, time zone, `BookingPolicy` | `Create`, `Rename`, `ChangeBookingPolicy` |
| `Member` | Gym, user account, name, `Email`, `Membership`, status, late-cancel and no-show counts | `Register`, `CanBookAt`, `RenewMembership`, `Suspend`, `Reactivate` |
| `ClassSession` | Gym, title, instructor, `TimeSlot`, `Capacity`, status, `Booking` children | `Schedule`, `Book`, `CancelBooking`, `CheckIn`, `Complete`, `Cancel` |

`BookingPolicy` sets the booking window, the late-cancellation cutoff, the check-in window and the
waitlist size. The application passes the `Gym` (for its policy) into `ClassSession` methods
together with the current time, so the domain never looks anything up and never reads a clock.
Passing a gym that does not own the session is a bug and throws.

### Booking state machine

```
Book ─► Confirmed ─► CheckedIn
   │       ├──────► Cancelled / LateCancelled (after the cutoff)
   │       └──────► NoShow (session completed without check-in)
   │
   └─► Waitlisted ─► Confirmed (a seat freed up; first in line, same call)
           ├──────► Cancelled (never late)
           └──────► Expired (session completed while still waiting)
```

Session cancellation moves every Confirmed or Waitlisted booking to Cancelled.
Any other transition returns `ClassSession.InvalidBookingTransition`.

### Rules

- **Book:** same gym; session scheduled and not started; inside the booking window; member not
  suspended and membership active at the start; one active booking per member; a free seat
  confirms, otherwise the waitlist if it has room, otherwise `ClassSession.Full`.
- **Cancel booking:** before the start. A confirmed seat cancelled after the cutoff is late and
  raises `LateCancellationRecorded`. A freed seat goes to the first waitlisted member who can
  still book (suspended or lapsed members are skipped). After the cutoff that promotion is short notice.
- **Check in:** confirmed bookings only, inside the check-in window and before the class ends.
  A checked-in member keeps the seat.
- **Complete:** after the end. Confirmed becomes NoShow (raises `NoShowRecorded`, except for
  short-notice promotions), Waitlisted becomes Expired.
- **Cancel session:** before the start, with a reason. Raises `ClassSessionCancelled` with the
  affected members.
- **Membership renewal:** extends the end date. Renewing after a lapse starts the new period at the
  renewal, so the gap is not covered.
- **Email:** kept as typed, compared without regard to case.

Every error has a stable code in `GymErrors`, `MemberErrors` or `ClassSessionErrors`.

## Use cases

Each use case is a folder with a command, a validator and a handler:

| Command | Who | What happens |
| --- | --- | --- |
| `ScheduleClassSession` | Staff | Puts a class on the timetable; returns its id |
| `BookClassSession` | Member | Confirms a seat, or a waitlist place when full; returns the booking id |
| `CancelBooking` | Member | Cancels their own booking (anyone else's is reported as not found); a freed seat goes to the waitlist |
| `CheckInMember` | Staff | Checks a confirmed member in at the door |
| `CancelClassSession` | Staff | Cancels the whole class before it starts |

Handlers load aggregates through repository ports, call one domain method and return its
`Result`. They never save: the pipeline does.

### Pipeline (no mediator library)

Every command handler is wrapped by DI decorators, registered with Scrutor in `AddApplication()`:

```
Logging  ->  Validation  ->  Transaction  ->  Handler
```

- **Logging** records the command, its outcome (with the error code on failure, or the exception
  if it threw) and its duration.
- **Validation** runs the command's FluentValidation validators. Any failure returns a
  `ValidationError` listing every broken rule, and the handler never runs.
- **Transaction** commits through `IUnitOfWork` only when the handler succeeded.

Tests resolve handlers from the real registrations to prove the order, that failures are never
saved, and that every command has a validator.

## Persistence

EF Core on SQL Server (ADR 9). One configuration class per aggregate; bookings are an owned
collection stored in their own table and always loaded with their session.

Concurrency (ADR 6): every aggregate root has a `rowversion`, and every `ClassSession` change
updates the session row, so two requests changing the same session cannot both save. The loser's
changes are discarded and its command runs again on fresh data, up to three times. A filtered
unique index keeps one active booking per member per session even if a bug slipped past the domain.

| Table | Holds |
| --- | --- |
| `Gyms` | Gym and its booking policy (durations as ticks) |
| `Members` | Member, membership dates, status, counters; unique per gym by user id and by email |
| `ClassSessions` | Session, time slot, capacity, status |
| `Bookings` | One row per booking, keyed to its session |

`/health` is liveness; `/health/ready` also checks the database.

## Building blocks

| Type | Layer | Purpose |
| --- | --- | --- |
| `Error`, `ErrorType` | Domain | An expected failure with a stable code |
| `Result`, `Result<T>` | Domain | Success or exactly one error; no exceptions for expected failures |
| `Entity<TId>` | Domain | Identity-based equality with strongly typed ids |
| `AggregateRoot<TId>` | Domain | Consistency boundary; records domain events |
| `DomainEvent` | Domain | Event base with a unique id for idempotent handling |
| `ICommandHandler`, `IQueryHandler`, `IDomainEventHandler` | Application | The use case contracts |
| `IUnitOfWork` | Application | Commits one command's changes and its outbox messages together |
| `BackgroundJobsOptions` | Infrastructure | Per-job switches, all off by default |
| `ValidationError` | Application | Every failed validation rule at once; becomes a 400 validation problem |
| `ApiController`, `ResultExtensions` | Api | One mapping from `Error` to problem responses |
| `IEndpoint` | Api | Minimal API route groups, discovered at startup |
| `GlobalExceptionHandler` | Api | Bugs and infrastructure failures become a 500 problem response |

Value objects are C# records, so there is no `ValueObject` base class.

## HTTP API

Controllers serve the business API; the anonymous public timetable is a minimal API (ADR 8).
Both call handlers and share the problem mapping. Enums travel as names (`"Waitlisted"`).

| Method and route | Who | Does |
| --- | --- | --- |
| `GET /api/public/gyms/{slug}/timetable?from=&days=` | anyone | Classes for 1 to 31 days (default 7) with free seats |
| `GET /api/class-sessions/{id}` | anyone | One class with seat and waitlist counts |
| `POST /api/class-sessions` | staff | Schedule a class at the staff member's gym; 201 with `Location` |
| `POST /api/class-sessions/{id}/cancel` | staff | Cancel the class with a reason; another gym's class is 403 |
| `POST /api/class-sessions/{id}/bookings` | member | Book; 201 says `Confirmed` or `Waitlisted` with the position |
| `GET /api/class-sessions/{id}/bookings/{bookingId}` | member | Own booking; someone else's is 404 |
| `DELETE /api/class-sessions/{id}/bookings/{bookingId}` | member | Cancel own booking; frees the seat for the waitlist |
| `POST /api/class-sessions/{id}/bookings/{bookingId}/check-in` | staff | Check in at the front desk; another gym's class is 403 |

Identity until v0.3 (ADR 14): in Development, `X-Member-Id: {guid}` acts as a member and
`X-Staff-Gym-Id: {guid}` as staff of that gym. Outside Development the headers are ignored and protected endpoints
answer 401. Controllers depend only on the `Member` and `Staff` policies, so Keycloak replaces
the scheme without touching them. Staff act only on their own gym: the use cases compare the
session's gym with the staff claim and return `Access.OtherGym` (403) otherwise.

## Error handling

- Expected failures are `Result` values with an `Error` from a per-aggregate catalog.
- `ErrorType` maps to HTTP in one place: Validation 400, Forbidden 403, NotFound 404,
  Conflict 409, anything else 422.
- Responses are RFC 9457 problem details with an `errorCode` and a `traceId`. A `ValidationError`
  becomes a validation problem with an `errors` object keyed by field. A body that cannot be read
  at all gets the same shape and the same `Validation.Failed` code.
- Exceptions are for bugs and infrastructure failures only.

## Enforced by tests

- Domain depends on no other layer and only on the base class library.
- Application depends on neither Infrastructure nor Api, and uses neither EF Core nor ASP.NET Core.
- Infrastructure does not depend on Api.
- Command, query and event handlers are sealed. Domain events are sealed.
- Concrete controllers inherit `ApiController`.
- The Development sign-in headers are ignored when the app runs as Production.
- Domain types have no public setters; state changes only through methods.
- The shipped configuration keeps every background job off.
- Parallel bookings against a real SQL Server never confirm more members than the capacity.

## Decisions

See [`adr/`](adr/).
