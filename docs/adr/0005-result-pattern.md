# 5. Result pattern for expected failures

**Status:** Accepted

## Context

Many outcomes are expected, not exceptional: a class is full, a member is not found, a
cancellation is too late. Using exceptions for these makes control flow hard to follow and slow.

## Decision

Domain and Application methods return `Result` or `Result<T>`. A failure carries one `Error`
with a stable code, a description and an `ErrorType`. Each aggregate keeps a static catalog of
its errors. The Api maps `ErrorType` to an HTTP status in one place and returns RFC 9457 problem
details with the error code. Exceptions are reserved for bugs and infrastructure failures and are
handled by a global `IExceptionHandler`.

## Consequences

- Every expected failure is visible in method signatures and has a code the frontend can rely on.
- Callers must check `IsFailure`; reading `Value` from a failed result throws, which surfaces bugs early.
