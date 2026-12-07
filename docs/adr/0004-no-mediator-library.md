# 4. No mediator library; DI decorators instead

**Status:** Accepted

## Context

MediatR is a common way to dispatch commands and queries, but it moved to a commercial license
in 2025. A mediator also hides which handler runs behind a generic `Send`.

## Decision

Define `ICommandHandler<TCommand>`, `ICommandHandler<TCommand, TResponse>` and
`IQueryHandler<TQuery, TResponse>` in Application. Callers inject the handler they need directly.
Cross-cutting behavior (logging, validation, transactions) is added with DI decorators
(Scrutor `Decorate`) from v0.2.

## Consequences

- No license risk and no hidden dispatch: "go to implementation" lands on the handler.
- Decorator order is set in one place in `AddApplication()` and covered by a test.
- Controllers and endpoints take one constructor or parameter per handler.
