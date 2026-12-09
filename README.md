# CampusFix

CampusFix is a browser-based platform being developed to bring university infrastructure fault reporting and maintenance coordination into a clearer, more accountable process. Its initial target context is Durban University of Technology (DUT), subject to institutional validation and approval. No institutional endorsement or operational policy is implied.

## The problem and proposed direction

Infrastructure concerns can arrive through disconnected channels, be difficult to track, and leave reporters and maintenance teams with limited shared visibility. CampusFix is a development prototype for reporting, reviewing, prioritising, assigning and tracking maintenance work. Institutional roles, service expectations, data responsibilities and integrations must be confirmed before operational use.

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

The application does not connect to SQL Server during startup. `/health` and the MVC entry experience can run without a database service. The development configuration targets LocalDB as a convenient option where it is installed, but LocalDB is not assumed to exist. M7 migration and targeted workflow verification used the isolated SQL Server Express databases documented in [the M7 preview record](docs/M7-browser-preview.md); this is not production database verification.

## Local setup

From the repository root:

```powershell
dotnet restore CampusFix.sln
dotnet build CampusFix.sln
dotnet test CampusFix.sln
dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj
```

Open the local URL printed by ASP.NET Core. The HTTP and HTTPS launch profiles are in `src/CampusFix.Web/Properties/launchSettings.json`.

### Reporting, triage and technician preview

M5 adds local ASP.NET Core Identity sign-in, authenticated fault submission, private report history and detail pages. M6 adds a protected reviewer queue, human review, transparent related-report suggestions, explicit maintenance issue links, priority and auditable assignment/reassignment. M7 adds a role-aware workspace, assigned-technician operations, append-only work activity, blocked/resumed workflow, completion submission and reviewer verification. In Development, create a local account at `/Account/Register`; registration is not enabled outside Development and is not DUT authentication. Registration never grants operational roles. The report form uses clearly labelled synthetic campus/location/category records. They are not a verified or approved DUT directory.

Configure a local SQL Server connection using User Secrets as described below. Apply schema changes and initialise synthetic reference data from the repository root:

```powershell
dotnet ef database update --project src/CampusFix.Infrastructure --startup-project src/CampusFix.Web
dotnet run --project src/CampusFix.Web -- --seed-development-data
```

The reference-data seed is Development-only and idempotent. A separate explicit Development-only `--seed-development-demo-data` command creates synthetic preview records and the four demo accounts documented in [M7 browser preview](docs/M7-browser-preview.md). Its fixed local password is disposable and must never be used outside local development. These accounts are not production defaults. A working SQL Server connection is required for migration and seed commands and database-backed operations. See [M6 triage](docs/milestones/M6-triage.md), [M7 technician operations](docs/milestones/M7-technician-operations.md) and [preview guide](docs/M7-browser-preview.md).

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

## M8 dashboard and notifications

The authenticated workspace shows live role-filtered summaries: reviewers see operational issue counts and recent issues, technicians see issues assigned to their account, and users see only their own submitted reports. The in-app notification inbox records review, linking, assignment, blocked/resumed work, completion submission, and verification events for relevant recipients. Inbox read actions are recipient-scoped. No email or SMS delivery is configured. See [M8 implementation and evidence](docs/milestones/M8-notifications-dashboard.md).

## Testing and CI

`CampusFix.UnitTests` covers reference shape/collision resistance, report/status history and M7 domain workflow invariants. `CampusFix.IntegrationTests` covers reporting, triage and technician workflows, including role authorization, assignment isolation, concurrency, completion verification and antiforgery. Run `dotnet test CampusFix.sln`. SQLite tests provide repeatable application-level persistence coverage; SQL Server compatibility requires a separate SQL Server migration/workflow verification.

`.github/workflows/ci.yml` restores, builds and tests on pushes to `main` and feature branches and on pull requests targeting `main` or a feature branch (for stacked milestone reviews).

## GitHub workflow

Use focused feature branches. M7 is stacked on `feature/m6-triage` because M6 PR #5 remains unmerged. Review the M7 branch and linked pull request before integration. For local changes, review with:

```powershell
git status --short --branch
git diff --check
git diff
```

Stage, commit and push only after reviewing the changes. Open a pull request, inspect its diff and CI results, then merge according to the repository's branch protection and review settings. M7 changes are delivered through the M7 feature branch and its pull request; no milestone branch is merged automatically.

## Current development status

M5 reporting, M6 triage and the M7 technician operations prototype are implemented on their milestone branches for review. `MaintenanceIssue` remains distinct from reporter-submitted `FaultReport` and can link multiple reports. M7 records technician activity and completion review; it does not add team management, external identity, secure evidence file storage, email delivery or management analytics.

## Known limitations

- M5 SQL Server reporting verification passed on `CampusFix_M5_Verification`; M5 browser visual evidence remains carried forward. M7 SQL Server migration and targeted workflow evidence, actual Edge walkthrough and responsive-coverage limitation are recorded in [M7 browser preview](docs/M7-browser-preview.md). The broader M7 SQL Server suite exposed an M5 empty-database test assumption; see the [M7 milestone record](docs/milestones/M7-technician-operations.md).
- Attachments are deferred because no private file storage, scanning or retrieval boundary exists. No upload endpoint is exposed.
- The first privacy notice is an implementation-stage statement, not an institutionally approved privacy policy.
- Hosting, backups, monitoring, identity, authorisation, retention and incident response need deployment-specific decisions before operational use.

## Product language

CampusFix is initially intended for the DUT context, subject to institutional validation and approval. The current application does not claim official DUT branding or endorsement.
