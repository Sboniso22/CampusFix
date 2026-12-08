# M5: Reporting MVP

**Status:** Implemented in the feature branch; SQL Server migration application remains environment-dependent.

**Scope:** First persisted reporter-owned fault submission. This milestone does not create MaintenanceIssue or maintenance operations.

## Delivered

- Development-only ASP.NET Core Identity account registration, sign-in, sign-out and lockout-backed password authentication. There are no runtime seed accounts or DUT identity integration; automated test credentials are limited to ephemeral test fixtures.
- Server-validated campus, location, category and description fields; active catalog checks are repeated during report creation.
- FaultReport and ReportStatusHistory with UTC timestamps, an initial Submitted event, and a database unique human-readable reference.
- PRG confirmation, My reports and report details with server-side ownership filters. Another account receives 404 for a report it does not own.
- Synthetic development campus/location/category records with explicit labels and an idempotent Development-only seed command.
- EF Core migration for Identity and reporting entities, with restrictive delete behavior preserving report/status audit records.

## Data model and decisions

`FaultReport` is an independent reporter submission. `MaintenanceIssue` is deliberately not introduced. A report records the Identity user key, campus, hierarchical location, active category, description, unique reference and UTC submission instant. `ReportStatusHistory` records the initial Submitted event. Current status is derived from persisted history, so no untracked duplicate status value is presented.

Campus and location records are deactivated rather than deleted. Report, catalog and owner foreign keys use restrictive delete behavior; history has no ordinary-user editing or deletion route. Reports and history are not physically deleted by this application.

Attachments are deferred. No private storage, malware scanning or authenticated retrieval infrastructure exists in the foundation, so the form accepts no files.

## Run locally

1. Install the .NET 9 SDK, EF CLI 9.0.23 and a SQL Server instance for development.
2. Set `ConnectionStrings:DefaultConnection` with Web project User Secrets.
3. From the repository root run `dotnet ef database update --project src/CampusFix.Infrastructure --startup-project src/CampusFix.Web`.
4. Run `dotnet run --project src/CampusFix.Web -- --seed-development-data` once or again safely after schema changes. This explicit Development-only command applies pending migrations and idempotently creates synthetic catalog data. It does not create users or reports.
5. Start the app with `dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj`, open `https://localhost:7277`, and create a Development account at `/Account/Register`.

## Verification and limits

The unit suite exercises reporting rules and persistence using SQLite. Integration tests exercise account sign-in, an antiforgery-protected report submission, confirmation, own-report listing and cross-user denial. The SQL Server migration was generated from the EF model. No usable LocalDB instance was available in the build environment, so applying the migration to SQL Server was not verified. SQLite is not a substitute for SQL Server provider testing.

CI targets .NET 9 because that is the established project baseline; that runtime is out of support. A supported framework upgrade and production identity, privacy, retention and operational decisions remain necessary before deployment. CampusFix does not claim DUT approval or POPIA compliance.
