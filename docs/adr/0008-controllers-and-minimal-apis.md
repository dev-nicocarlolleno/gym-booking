# 8. Controllers for the business API, minimal APIs for edge endpoints

**Status:** Accepted

## Context

ASP.NET Core offers both controllers and minimal APIs. Each fits different jobs.

## Decision

- Controllers for the resource-oriented business API (sessions, bookings, members), where
  filters, model validation and grouping by resource help.
- Minimal APIs for small edge endpoints: health, the public timetable and operations endpoints.
  Each route group is an `IEndpoint` class discovered at startup.
- Both call the same handlers and use the same `Error` to problem details mapping.

## Consequences

- The codebase shows both styles used where they fit, not as an either-or.
- One error mapping keeps responses identical whichever style serves the request.
