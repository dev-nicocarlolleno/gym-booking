# 1. Clean Architecture with four projects

**Status:** Accepted

## Context

The system has real business rules that should be testable without a database or web server,
and the project is meant to show how a maintainable backend is organized.

## Decision

Four projects: Domain, Application, Infrastructure and Api. Dependencies point inward only.
Api references Infrastructure only to call `AddInfrastructure()` from the composition root.
Architecture tests (NetArchTest) enforce the rule in CI.

## Consequences

- Business rules are tested in isolation and do not change when the database or web framework does.
- More projects and more interfaces than a single-project app; acceptable at this size.
- A broken dependency fails the build instead of slipping through review.
