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
  `X-Staff-Gym-Id: {guid}` signs in as staff of that gym (role `staff`, claim `staff_gym_id`).
  An empty header counts as not sent, because Scalar keeps sending a header after it is cleared.
- In every other environment the handler returns no result, so all requests are anonymous and
  every protected endpoint answers 401. An integration test runs the app as Production with both
  headers and expects 401.
- Controllers use the policies `Member` and `Staff`, never the headers. v0.3 replaces the scheme
  with JWT bearer tokens from Keycloak and maps the token to the same claims, so controllers,
  policies and handlers do not change.
- Staff belong to one gym. The staff gym travels into the cancel and check-in commands, and the
  handlers refuse another gym's class with `Access.OtherGym` (403). Scheduling always uses the
  staff gym, so the request has no gym id. Who may act is a use-case rule, so it lives in
  Application, not in the domain.
- The OpenAPI document declares both headers as API-key schemes. Each operation lists only the
  scheme its policy needs, and anonymous operations list none, so Scalar sends the right header.

## Consequences

- Every endpoint can be tried end to end in Development today.
- The headers prove nothing about identity. That is acceptable only because they are ignored
  outside Development and the app is not deployed before v0.3.
