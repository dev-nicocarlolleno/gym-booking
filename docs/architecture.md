# Architecture

## Goal

Model gym class booking with real rules (capacity, waitlist, cancellation windows, no-shows)
and keep the code organized so each rule has one obvious home.

## Layers and the dependency rule

```
src/
  GymBooking.Domain/          Abstractions/ now; Gyms/, Members/, ClassSessions/ from v0.2
  GymBooking.Application/     Abstractions/Messaging, Abstractions/Persistence; use cases per feature
  GymBooking.Infrastructure/  Jobs/ now; Persistence/, Queries/, Outbox/, Identity/ later
  GymBooking.Api/             Controllers/, Endpoints/, Errors/, Program.cs
tests/
  GymBooking.Domain.UnitTests/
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

## Building blocks (v0.1)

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
| `ApiController`, `ResultExtensions` | Api | One mapping from `Error` to problem responses |
| `IEndpoint` | Api | Minimal API route groups, discovered at startup |
| `GlobalExceptionHandler` | Api | Bugs and infrastructure failures become a 500 problem response |

Value objects are C# records, so there is no `ValueObject` base class.

## Error handling

- Expected failures are `Result` values with an `Error` from a per-aggregate catalog.
- `ErrorType` maps to HTTP in one place: Validation 400, Forbidden 403, NotFound 404,
  Conflict 409, anything else 422.
- Responses are RFC 9457 problem details with an `errorCode` and a `traceId`.
- Exceptions are for bugs and infrastructure failures only.

## Enforced by tests

- Domain depends on no other layer and only on the base class library.
- Application depends on neither Infrastructure nor Api, and uses neither EF Core nor ASP.NET Core.
- Infrastructure does not depend on Api.
- Command, query and event handlers are sealed. Domain events are sealed.
- Concrete controllers inherit `ApiController`.
- The shipped configuration keeps every background job off.

## Decisions

See [`adr/`](adr/).
