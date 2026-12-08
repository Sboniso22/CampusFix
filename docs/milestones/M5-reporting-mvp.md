# M5: Reporting MVP

**Status:** Partially complete: the reporting workflow is verified against the isolated SQL Server Express development database; browser UI walkthrough remains outstanding.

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

The Release build completed with 0 warnings and 0 errors. Automated verification passed: 7 unit tests and 8 integration tests, with 0 failed and 0 skipped. The integration suite uses SQLite for relational behavior; it is not treated as SQL Server evidence.

SQL Server Express verification used the isolated `CampusFix_M5_Verification` database and synthetic accounts/data. Migration `20261208165624_M5ReportingMvp` was applied and the resulting Identity and reporting schema inspected. Foreign keys use restrictive deletion, the reference unique index exists, and attempting to insert a duplicate reference was rejected by SQL Server with error 2601. A report created through the HTTPS application was persisted with its Submitted history row, server-derived owner and UTC timestamp. Account B received HTTP 404 for Account A's report, without the private description in the response. Required-field and invalid-catalog submissions created no report. The observed report reference was `CF-2026-X5KHT9JNQC`.

The local HTTP workflow was exercised end to end. A native browser UI walkthrough and responsive visual review could not be completed because the available browser control API did not expose a working navigation/keyboard action; an in-app browser could not reach the local listener. To manually verify the UI, start the app as described above, register two Development accounts, submit a report as the first account, inspect My Reports and details/history, then sign in as the second account and open the first report URL (which must return not found). Also submit an empty form and inspect server validation. Test at desktop and mobile viewport sizes. No browser UI pass is claimed.

`dotnet format CampusFix.sln --verify-no-changes` and `git diff --check` both passed after removing UTF-8 BOMs inconsistent with `.editorconfig` and correcting three whitespace gaps in `ReportsController.cs`. The suite needed to run with access to the user profile because ASP.NET Core Data Protection in the integration host could not write its key ring under the restricted invocation; security behavior was not weakened.

CI targets .NET 9 because that is the established project baseline; that runtime is out of support. A supported framework upgrade and production identity, privacy, retention and operational decisions remain necessary before deployment. The authoritative master document named in the verification request was not present in the accessible workspace, so traceability is against the existing repository requirements documentation; this is a documentation-evidence limitation. Development Identity is not DUT identity integration, seed locations are synthetic and unverified, and the application does not claim DUT approval, production readiness, operational acceptance or POPIA compliance.
