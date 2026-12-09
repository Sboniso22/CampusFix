# Testing strategy

## Test layers

- **Unit tests** cover deterministic domain/application behavior and focused infrastructure conventions without opening a SQL Server connection.
- **Integration tests** use `WebApplicationFactory` to exercise the actual HTTP pipeline, MVC/Razor output, health response, correlation and security headers.
- **Database integration tests** should be added when meaningful persistence models exist. Prefer a disposable SQL Server-compatible test database in CI for provider-specific behavior; an in-memory provider does not prove SQL Server semantics.

## Current coverage

The unit suite checks reference shape/collision resistance, status history, SQL relational persistence, unique index enforcement, active catalog rules, UTC ownership and owner-scoped reads with SQLite. The HTTP suite checks `/health`, the entry page, static responsive assets, security headers, authentication, antiforgery, account sign-in, report submission, PRG confirmation, My Reports, and denial of another user's report. Reporting tests use an in-memory SQLite relational database; this does not establish SQL Server migration application or provider-specific behavior. An HTTPS TestServer base address is used because antiforgery cookies require HTTPS; the production HTTPS and antiforgery controls remain enabled.

M7 integration coverage exercises assigned-technician scope, invalid and valid transitions, blockers and resumption, completion submission, role-gated verification, return comments, approval, internal-note privacy from reporters, authorship/history, and antiforgery through the actual MVC pipeline. SQL Server verification is run separately against a named isolated test database; it is not inferred from SQLite.

M8 workspace integration tests verify reporter-only dashboard data, reviewer operational summaries, event notification creation, recipient-scoped reads, cross-user mark-read denial, and unread counts. SQL Server migration application is recorded separately from SQLite tests.

Run the complete suite with `dotnet test CampusFix.sln`. Add tests for behavior that can regress; do not add tests only to increase the test count.
# M6 verification

Integration coverage includes role-gated triage HTTP workflows, review and status history, candidate explanation/self-exclusion, explicit multiple-report issue linking, unrelated-pair suppression, priority validation, technician eligibility, assignment/reassignment history, reporter ownership, antiforgery and optimistic concurrency. The test host uses SQLite and ephemeral synthetic users; this verifies application workflow but does not substitute for SQL Server provider verification. See the M6 milestone record for actual run results and SQL Server evidence.
