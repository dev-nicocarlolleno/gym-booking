# 11. Test library choices

**Status:** Accepted

## Context

FluentAssertions moved to a paid commercial license from v8. Moq had a trust incident in 2023.
The project should use libraries anyone can use freely.

## Decision

- xUnit v3 on Microsoft.Testing.Platform.
- Shouldly for assertions.
- Hand-written fakes instead of a mocking library; NSubstitute if one is ever needed.
- NetArchTest.eNhancedEdition for architecture rules.
- `WebApplicationFactory` for API tests; Testcontainers with SQL Server once persistence lands.
- Test names describe behavior: `Book_WhenSessionIsFull_JoinsWaitlist`.

## Consequences

- No license surprises in a public repository.
- Fakes take a little more code but read clearly and never break on refactoring.
