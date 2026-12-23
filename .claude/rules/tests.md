---
paths:
  - "tests/**/*.cs"
---

# Testing Rules

- Use xUnit for all unit and integration tests.
- Tag every test class or method with `[Trait("Category", "Unit")]` or `[Trait("Category", "Integration")]` so `dotnet test --filter Category=Unit` and `Category=Integration` work reliably.
- Follow the `MethodName_Scenario_ExpectedBehavior` naming convention.
- Unit tests in `tests/UnitTests` must not require a running database or network access; mock repository interfaces when testing `Application` services.