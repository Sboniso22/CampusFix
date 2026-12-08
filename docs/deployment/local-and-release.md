# Local development and deployment

## Local setup

Install the .NET 9 SDK, the EF CLI at version 9.0.23, and SQL Server for M5 report operations. Development settings point to LocalDB when available; run `sqllocaldb info` to check. If absent, install a suitable SQL Server instance or use an approved development server and provide `ConnectionStrings:DefaultConnection` via Web project User Secrets.

Run `dotnet restore CampusFix.sln`, `dotnet build CampusFix.sln`, `dotnet test CampusFix.sln`, then `dotnet ef database update --project src/CampusFix.Infrastructure --startup-project src/CampusFix.Web`. Run the Development-only `dotnet run --project src/CampusFix.Web -- --seed-development-data` to apply pending migrations and initialise synthetic campus/location/category values. Then run `dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj`, open `https://localhost:7277`, and create a local account at `/Account/Register`. This account is not DUT authentication. See [M5 reporting](../milestones/M5-reporting-mvp.md).

## Environment configuration

Use Development settings only for a developer workstation. For Staging/Production set:

- `ASPNETCORE_ENVIRONMENT` to the intended environment.
- `AllowedHosts` to the expected DNS host names.
- `ConnectionStrings__DefaultConnection` using the platform secret manager.
- HTTPS termination and forwarded headers only when configured for the known trusted proxy topology.

Never enable `TrustServerCertificate` to bypass production certificate validation. Ensure TLS is enforced between app and database where supported.

## Deployment checklist

- Publish from a reviewed commit and record the artifact version.
- Keep application and database credentials least privilege; grant schema changes separately from runtime permissions where practical.
- Back up the database before schema changes and test restore procedures.
- Review migrations and apply them through a controlled release stage.
- Configure health probes, log collection, log retention, alerting and incident contacts.
- Configure host filtering, TLS, HSTS behavior, request limits and secret rotation for the target host.
- Validate privacy, data residency, retention and institutional approval before accepting personal or operational data.
- Document rollback or forward-fix steps for app and schema versions.

No cloud provider, hosting plan, backup vendor, monitoring subscription or production deployment target has been selected.

## Framework support risk

The mandated .NET 9 and EF Core 9 release lines reached end of support on 10 November 2026. Microsoft no longer provides security servicing for these lines. This repository keeps the requested `net9.0` target and final available .NET 9 dependency patch line for compatibility, but the stack must not be described as production-ready. Plan and approve a move to a currently supported .NET LTS release before deployment.
# M6 local verification

M6 uses the existing `DefaultConnection` and EF migrations. Apply `20261208202340_M6Triage` to an isolated development database and run the Development-only idempotent seed. Role definitions are seeded without accounts or role grants. Operational access must be provisioned deliberately in a trusted local or administrative process. Do not expose Development registration or prototype role configuration in a production environment.

Priority codes and guidance are configurable in `Triage:Priorities`; confirm and replace prototype values before any operational adoption. Individual technician assignment requires the `Technician` role. Team support is not present. SQL Server-specific verification must be recorded separately from SQLite integration tests.
