# Gym Booking

A class and membership booking system for gyms, built with **.NET 10** and **React**.
Members book classes, join a waitlist when a class is full, and get promoted when a seat opens.
Staff schedule sessions and check members in.

The project exists to show backend design done properly: Clean Architecture, tactical DDD,
CQRS without a mediator library, and tests that keep the architecture honest.

> **Status: v0.2 done.** A working HTTP API on SQL Server: staff schedule classes and check
> members in, members book, join the waitlist and cancel, and anyone can read the public
> timetable. Parallel bookings of the last seat are tested against a real database. Sign-in is a
> Development-only stand-in until Keycloak in v0.3. See the [release plan](#release-plan).

## Architecture

```
Api  ->  Infrastructure  ->  Application  ->  Domain
```

Dependencies point inward only, and architecture tests fail the build if one points outward.

| Project | Responsibility | Depends on |
| --- | --- | --- |
| `GymBooking.Domain` | Aggregates, value objects, domain events, `Result` and `Error` | nothing |
| `GymBooking.Application` | Use cases (commands and queries) and the ports they need | Domain |
| `GymBooking.Infrastructure` | EF Core, read-side query handlers, identity, outbox, background jobs | Application |
| `GymBooking.Api` | Composition root; controllers for the business API, minimal APIs for edge endpoints | Infrastructure |

Key decisions, each with an ADR in [`docs/adr`](docs/adr):

- **No mediator library.** Handlers are plain interfaces; logging, validation and transactions
  are DI decorators.
- **Result pattern** for expected failures, mapped to RFC 9457 problem responses in one place.
- **Simplified CQRS.** One database. Commands go through aggregates; queries project straight to DTOs.
- **Controllers and minimal APIs side by side**, sharing the same error mapping.
- **Background jobs are off by default**, so the app fits Azure free tiers.

More detail in [`docs/architecture.md`](docs/architecture.md).

## Tech stack

.NET 10, ASP.NET Core, EF Core with SQL Server, Keycloak, FluentValidation, OpenAPI 3.1 with
Scalar, React with TypeScript, xUnit v3, Shouldly, NetArchTest, GitHub Actions.

## Run it

Requires the .NET 10 SDK and Docker.

```bash
docker compose up -d          # SQL Server on localhost:1433 (local-only throwaway password)
dotnet build
dotnet test                   # integration tests start their own SQL Server container
dotnet run --project src/GymBooking.Api
```

In Development the API applies migrations and seeds a sample gym, members and classes on startup.
Then open `http://localhost:5106/scalar` for the API reference, or `http://localhost:5106/health/ready`.

Try it:

```bash
curl http://localhost:5106/api/public/gyms/downtown-fitness/timetable
# Book as a member (Development only; any seeded member id from the Members table):
curl -X POST http://localhost:5106/api/class-sessions/{sessionId}/bookings -H "X-Member-Id: {memberId}"
```

Staff endpoints take `X-Staff-Gym-Id: {gymId}` and act only on that gym's classes. In Scalar, each
operation shows the header it needs under Authentication.
The full endpoint list is in [`docs/architecture.md`](docs/architecture.md#http-api).

In Visual Studio, open `GymBooking.slnx` and run the `GymBooking.Api` project.

## Release plan

| Version | Scope |
| --- | --- |
| v0.1 | Skeleton: layers, building blocks, composition root, architecture tests, CI |
| **v0.2** | Domain model and use cases, EF Core with SQL Server, HTTP API, public timetable |
| v0.3 | Keycloak sign-in and the React app |
| v0.4 | Transactional outbox and background jobs (shipped switched off) |
| v0.5 | Deployment to Azure free tiers |
