# Testing strategy

## Test layers

- **Unit tests** cover deterministic domain/application behavior and focused infrastructure conventions without opening a SQL Server connection.
- **Integration tests** use `WebApplicationFactory` to exercise the actual HTTP pipeline, MVC/Razor output, health response, correlation and security headers.
- **Database integration tests** should be added when meaningful persistence models exist. Prefer a disposable SQL Server-compatible test database in CI for provider-specific behavior; an in-memory provider does not prove SQL Server semantics.

## Current coverage

The unit suite checks `TimeProvider` registration and normalisation of offset timestamps to UTC. The integration suite checks `/health`, the entry page's responsive viewport/validated-context content, and security response headers. No SQL Server instance is required by the current tests.

Run the complete suite with `dotnet test CampusFix.sln`. Add tests for behavior that can regress; do not add tests only to increase the test count.
