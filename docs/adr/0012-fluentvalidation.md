# 12. FluentValidation for use-case validation

**Status:** Accepted

## Context

Input is checked in three places, each with one job:

1. **API edge:** the request has the right shape (JSON binds, ids parse).
2. **Use case:** the command makes sense for every caller (title present, end after start,
   capacity in range). The same rules apply whether the command comes from a controller, a
   minimal API, a test or a background job.
3. **Domain:** invariants that must always hold (capacity never exceeded, valid state changes).

The use-case checks should report every problem at once, so a form can show all of them.

## Decision

- One FluentValidation validator per command, next to the command in its feature folder.
- `ValidationCommandHandlerDecorator` runs the validators before the handler. On failure the
  handler never runs and the result is a `ValidationError` holding one `Error` per broken rule,
  with the field name as its code.
- The API maps `ValidationError` to a 400 validation problem with an `errors` object keyed by field.
- A test checks every command has a validator.
- The domain keeps its own checks. The overlap is deliberate: validators give friendly,
  complete feedback; the domain guarantees correctness even if a validator is missing.

FluentValidation is Apache 2.0 licensed.

## Consequences

- Clients get every field error in one response.
- `Error` is no longer sealed, so `ValidationError` can extend it.
- Some rules exist twice (validator and domain). Limits are shared through constants such as
  `ClassSession.MaxTitleLength`, so they cannot drift apart.
