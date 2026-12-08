# Testing strategy

## Test layers

- **Unit tests** cover deterministic domain/application behavior and focused infrastructure conventions without opening a SQL Server connection.
- **Integration tests** use `WebApplicationFactory` to exercise the actual HTTP pipeline, MVC/Razor output, health response, correlation and security headers.
- **Database integration tests** should be added when meaningful persistence models exist. Prefer a disposable SQL Server-compatible test database in CI for provider-specific behavior; an in-memory provider does not prove SQL Server semantics.

## Current coverage

The unit suite checks reference shape/collision resistance, status history, SQL relational persistence, unique index enforcement, active catalog rules, UTC ownership and owner-scoped reads with SQLite. The HTTP suite checks `/health`, the entry page, static responsive assets, security headers, authentication, antiforgery, account sign-in, report submission, PRG confirmation, My Reports, and denial of another user's report. Reporting tests use an in-memory SQLite relational database; this does not establish SQL Server migration application or provider-specific behavior. An HTTPS TestServer base address is used because antiforgery cookies require HTTPS; the production HTTPS and antiforgery controls remain enabled.

Run the complete suite with `dotnet test CampusFix.sln`. Add tests for behavior that can regress; do not add tests only to increase the test count.
