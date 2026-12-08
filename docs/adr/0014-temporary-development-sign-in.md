# 14. Temporary Development sign-in with headers until Keycloak

**Status:** Accepted (replaced by ADR 10 in v0.3)

## Context

The business API needs to know who is calling before Keycloak arrives in v0.3: bookings belong to
a member, and scheduling, check-in and cancelling classes are staff actions. Leaving the endpoints
open would hide the authorization design; waiting for v0.3 would leave the member endpoints
untestable in Scalar.

## Decision

- A real ASP.NET Core authentication scheme, `DevelopmentHeaders`. In Development only,
  `X-Member-Id: {guid}` signs in as that member (role `member`, claim `member_id`) and
  `X-Staff: true` adds the role `staff`.
- In every other environment the handler returns no result, so all requests are anonymous and
  every protected endpoint answers 401. An integration test runs the app as Production with both
  headers and expects 401.
- Controllers use the policies `Member` and `Staff`, never the headers. v0.3 replaces the scheme
  with JWT bearer tokens from Keycloak and maps the token to the same claims, so controllers,
  policies and handlers do not change.
- The OpenAPI document declares both headers as API-key schemes, so Scalar can send them.

## Consequences

- Every endpoint can be tried end to end in Development today.
- The headers prove nothing about identity. That is acceptable only because they are ignored
  outside Development and the app is not deployed before v0.3.
