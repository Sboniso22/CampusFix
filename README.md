# CampusFix

CampusFix is a browser-based platform being developed to bring university infrastructure fault reporting and maintenance coordination into a clearer, more accountable process. Its initial target context is Durban University of Technology (DUT), subject to institutional validation and approval. No institutional endorsement or operational policy is implied.

## The problem and proposed direction

Infrastructure concerns can arrive through disconnected channels, be difficult to track, and leave reporters and maintenance teams with limited shared visibility. CampusFix is intended to support a structured path for reporting, reviewing, prioritising, assigning, tracking and resolving maintenance work. Institutional roles, service expectations, data responsibilities and integrations must be confirmed before those workflows are implemented.

## Technology

- ASP.NET Core MVC and Razor Views on .NET 9
- C# with nullable reference types
- Entity Framework Core 9 and Microsoft SQL Server
- Bootstrap 5, HTML, CSS and JavaScript
- xUnit and ASP.NET Core integration testing
- GitHub Actions CI

> **Support status:** The requested .NET 9 and EF Core 9 versions reached end of support on 10 November 2026. Package references use the final .NET 9 patch line where available, but this does not make the runtime supported. Keep this target only for compatibility and obtain approval for a supported-runtime upgrade before any production deployment. See the [official .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy) and [EF Core release support table](https://learn.microsoft.com/en-us/ef/core/what-is-new/index).

## Architecture

The solution separates web presentation, application services, domain rules and persistence. `CampusFix.Domain` is independent; `CampusFix.Application` references Domain; `CampusFix.Infrastructure` implements persistence and references Application and Domain; `CampusFix.Web` composes the application and serves the browser interface. See [the architecture overview](docs/architecture/overview.md).

```text
src/
  CampusFix.Web/             MVC, Razor, static assets, composition root
  CampusFix.Application/     use-case services and application registrations
  CampusFix.Domain/          domain contracts and business rules
  CampusFix.Infrastructure/  EF Core, SQL Server, migrations and persistence
tests/
  CampusFix.UnitTests/
  CampusFix.IntegrationTests/
docs/
  architecture/ database/ security/ api/ deployment/ decisions/
```

## Prerequisites

- .NET 9 SDK (the checked environment had SDK 9.0.200)
- Visual Studio 2022 or another .NET-capable editor
- SQL Server only when database-backed features or migrations are needed

The application does not connect to SQL Server during startup. `/health` and the MVC entry experience can run without a database service. `sqlcmd` and the LocalDB utility are installed in the checked environment, but LocalDB instance discovery failed because this runtime could not read its instance registry settings; access to the Windows service manager was also denied. A working SQL Server instance and connection could not be confirmed. The development configuration targets LocalDB as a convenient option where it is installed, but LocalDB is not assumed to exist.

## Local setup

From the repository root:

```powershell
dotnet restore CampusFix.sln
dotnet build CampusFix.sln
dotnet test CampusFix.sln
dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj
```

Open the local URL printed by ASP.NET Core. The HTTP and HTTPS launch profiles are in `src/CampusFix.Web/Properties/launchSettings.json`.

### Reporting and triage preview

M5 adds local ASP.NET Core Identity sign-in, authenticated fault submission, private report history and detail pages. M6 adds a protected reviewer queue, human review, transparent related-report suggestions, explicit maintenance issue links, priority and auditable assignment/reassignment. In Development, create a local account at `/Account/Register`; registration is not enabled outside Development and is not DUT authentication. Reviewer and technician roles must be explicitly granted by an administrator; registration does not grant operational roles. The report form uses clearly labelled synthetic campus/location/category records. They are not a verified or approved DUT directory.

Configure a local SQL Server connection using User Secrets as described below. Apply schema changes and initialise synthetic reference data from the repository root:

```powershell
dotnet ef database update --project src/CampusFix.Infrastructure --startup-project src/CampusFix.Web
dotnet run --project src/CampusFix.Web -- --seed-development-data
```

The seed command is Development-only, idempotent and creates no sample reports or accounts. It creates role definitions but grants no operational role to any account. No runtime development accounts or credentials are seeded or committed; automated tests use ephemeral test-only accounts. Sign up locally in the browser. A working SQL Server connection is required for migration and seed commands, and for report/triage operations. See [M6 triage](docs/milestones/M6-triage.md) for the current prototype workflow and permission setup.

### SQL Server configuration

`DefaultConnection` is the only connection key. Development defaults to `(localdb)\\MSSQLLocalDB`. Check whether LocalDB exists with `sqllocaldb info`; otherwise install an appropriate SQL Server edition or use an approved development server. A User Secrets ID is already configured for the Web project; store its connection string in user secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=CampusFix;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=False" --project src/CampusFix.Web/CampusFix.Web.csproj
```

For SQL authentication, place the username and password only in user secrets or a deployment secret store. Do not put real credentials in `appsettings*.json` or source control. Production deployments must use a trusted SQL Server TLS certificate and configure `AllowedHosts` for their actual host names.

EF migrations include Identity, reporting and triage tables. Install the EF CLI tool matching the repository's EF Core 9 package version to create or inspect later migrations:

```powershell
dotnet tool install --global dotnet-ef --version 9.0.23
dotnet ef migrations add InitialDomain -p src/CampusFix.Infrastructure -s src/CampusFix.Web
dotnet ef database update -p src/CampusFix.Infrastructure -s src/CampusFix.Web
```

Review generated migration SQL and deployment practices before applying migrations to shared or production databases. See [database guidance](docs/database/persistence.md).

## Configuration and operations

- Shared defaults live in `src/CampusFix.Web/appsettings.json`; local overrides use user secrets or environment variables.
- Logs use the built-in JSON console provider. Request logs include the ASP.NET Core trace identifier; responses expose it as `X-Request-ID`.
- `/health` reports process health only and returns no database or configuration details. Database readiness should be a separate, access-controlled operational decision once database-backed services exist.
- Development displays diagnostic exception details; other environments use the MVC error page and HSTS. HTTPS redirection is enabled.
- Global MVC antiforgery validation applies to unsafe requests. Antiforgery cookies require HTTPS. Responses include a restrictive content security policy and standard browser security headers.
- Local ASP.NET Core Identity authenticates M5 report submission and ownership. It is a development identity boundary, not institutional SSO or approved DUT authentication.

More detail: [security](docs/security/baseline.md), [deployment](docs/deployment/local-and-release.md), [API and integrations](docs/api/integrations.md).

## Testing and CI

`CampusFix.UnitTests` covers report references, initial status history, persistence, uniqueness, UTC handling, catalogue enforcement and owner scoping using SQLite. `CampusFix.IntegrationTests` covers reporting and triage flows, including role authorization, candidate decisions, linking, assignment, concurrency and antiforgery. Run `dotnet test CampusFix.sln`. SQLite tests provide repeatable application-level persistence coverage; SQL Server compatibility requires a separate SQL Server migration/workflow verification.

`.github/workflows/ci.yml` restores, builds and tests on pushes to `main` and feature branches and on pull requests to `main`. GitHub Actions availability and included minutes depend on repository visibility and account plan; check current [GitHub Actions billing guidance](https://docs.github.com/en/billing/concepts/product-billing/github-actions) for private-repository usage.

## GitHub workflow

Use `main` as the integration branch and create a focused feature branch, for example `feature/technical-foundation`. Review with:

```powershell
git status --short --branch
git diff --check
git diff
```

Stage, commit and push only after reviewing the changes. Open a Pull Request, inspect its diff and CI results, then merge according to the repository's branch protection and review settings. No commit, push or remote repository operation was performed as part of this work.

## Current development status

M5 reporting and the M6 triage MVP are implemented on the current feature branch for review. M6 introduces MaintenanceIssue as a separate operational work item that can link multiple FaultReports. Technician activity workflows, team management, external identity, attachment storage, email delivery and operational dashboards are not implemented.

## Known limitations

- M5 SQL Server Express migration and reporting verification passed on the isolated `CampusFix_M5_Verification` development database. The M5 native browser visual walkthrough remains outstanding; see [M5 verification evidence](docs/milestones/M5-reporting-mvp.md). M6 SQL Server and UI verification evidence is recorded in [the M6 milestone](docs/milestones/M6-triage.md).
- Attachments are deferred because no private file storage, scanning or retrieval boundary exists. No upload endpoint is exposed.
- The first privacy notice is an implementation-stage statement, not an institutionally approved privacy policy.
- Hosting, backups, monitoring, identity, authorisation, retention and incident response need deployment-specific decisions before operational use.

## Product language

CampusFix is initially intended for the DUT context, subject to institutional validation and approval. The current application does not claim official DUT branding or endorsement.
