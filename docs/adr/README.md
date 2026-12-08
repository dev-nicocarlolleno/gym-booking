# Architecture decision records

Numbers follow the plan in the blueprint. Records for later releases are written when that
work lands.

| # | Decision | Status |
| --- | --- | --- |
| 1 | [Clean Architecture with four projects](0001-clean-architecture.md) | Accepted |
| 2 | [Bookings inside the ClassSession aggregate](0002-bookings-inside-class-session.md) | Accepted |
| 3 | [Simplified CQRS: one database, read handlers in Infrastructure](0003-simplified-cqrs.md) | Accepted |
| 4 | [No mediator library; DI decorators](0004-no-mediator-library.md) | Accepted |
| 5 | [Result pattern for expected failures](0005-result-pattern.md) | Accepted |
| 6 | [Optimistic concurrency with root update plus filtered unique index](0006-optimistic-concurrency.md) | Accepted |
| 7 | Transactional outbox, at-least-once delivery, idempotent handlers | v0.4 |
| 8 | [Controllers for the business API, minimal APIs for edge endpoints](0008-controllers-and-minimal-apis.md) | Accepted |
| 9 | [SQL Server and EF Core](0009-sql-server-and-ef-core.md) | Accepted |
| 10 | Keycloak for identity, tenant from a token claim | v0.3 |
| 11 | [Test library choices](0011-test-libraries.md) | Accepted |
| 12 | [FluentValidation for use-case validation](0012-fluentvalidation.md) | Accepted |
| 13 | [Azure free-tier hosting; background jobs off by default](0013-free-tier-hosting-jobs-off.md) | Accepted |
| 14 | [Temporary Development sign-in with headers until Keycloak](0014-temporary-development-sign-in.md) | Accepted, until v0.3 |
