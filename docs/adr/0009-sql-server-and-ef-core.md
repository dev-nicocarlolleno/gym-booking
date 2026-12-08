# 9. SQL Server and EF Core

**Status:** Accepted

## Context

The write side needs transactions, optimistic concurrency and filtered unique indexes. The
project is hosted on Azure free tiers later, where the Azure SQL Database free offer is available.

## Decision

- SQL Server, locally in Docker (`docker compose up -d`), Azure SQL Database when deployed.
- EF Core 10 with fluent configuration classes, one per aggregate. Domain types carry no EF
  attributes; each aggregate has a private parameterless constructor marked "for EF Core only".
- Strongly typed ids are stored as `uniqueidentifier` through value converters.
- Value objects: `TimeSlot`, `Membership` and `BookingPolicy` are complex properties (columns on
  the owner's table); `Capacity` and `Email` are converted to single columns.
- Bookings are an owned collection of `ClassSession`, in their own table, always loaded and saved
  with the session.
- Durations are stored as ticks (`bigint`), because SQL Server's `time` type stops at 24 hours.
- Migrations live in Infrastructure. A design-time factory lets `dotnet ef` run without the API.
  In Development the API applies migrations and seeds sample data on startup; in production
  migrations run as a deployment step.
- Integration tests use Testcontainers with the same SQL Server image, never an in-memory provider.

## Consequences

- Tests exercise the real database behavior: rowversion, filtered indexes, collation.
- Docker is needed to run the integration tests locally and in CI (GitHub's Ubuntu runners have it).
