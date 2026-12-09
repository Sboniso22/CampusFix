# M7 local browser preview

## Preview environment

- Local URL: **https://localhost:7277** (recommended: secure Identity/antiforgery cookies); HTTP launch profile also binds `http://localhost:5233`.
- Database: isolated SQL Server Express database `CampusFix_M7_Preview`.
- Connection: `Server=.\SQLEXPRESS;Database=CampusFix_M7_Preview;Trusted_Connection=True;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=True` for this local development environment only. Production must use a trusted SQL Server certificate.
- The M7 migration `20261209115931_M7TechnicianOperations` was applied to this database. Synthetic reference data and synthetic workflow examples are created by the explicit Development-only demo seed.

## Start locally

Prerequisites: .NET 9 SDK, SQL Server Express instance named `SQLEXPRESS`, and the repository at the M7 feature branch. In PowerShell at the repository root, set a local connection string in User Secrets, apply migrations, and initialize the demo data (commands below are documentation for a developer; Codex executed equivalent operations against the isolated M7 database during verification):

If SQL Server is stopped, start the local `SQL Server (SQLEXPRESS)` service using Windows Services or SQL Server Configuration Manager before launching database-backed screens. Do not start or connect the preview to a production database.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=CampusFix_M7_Preview;Trusted_Connection=True;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=True" --project src/CampusFix.Web/CampusFix.Web.csproj
dotnet ef database update --project src/CampusFix.Infrastructure --startup-project src/CampusFix.Web
dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj -- --seed-development-demo-data
dotnet run --project src/CampusFix.Web/CampusFix.Web.csproj --launch-profile https
```

Open `https://localhost:7277` in Chrome or Edge. If this is the first local HTTPS run, trust the ASP.NET Core development certificate through the normal .NET development certificate workflow. Never bypass a browser TLS warning. The identity and antiforgery cookies are `Secure`.

For HTTP-only diagnostics, the `http` launch profile binds port 5233; authenticated interactions should use HTTPS because secure cookies are enforced.

## Local demo accounts

All accounts use the disposable local-development password `LocalCampusFixDemo!2026`:

| Account | Role | Access |
|---|---|---|
| `demo.reporter@campusfix.local` | Reporter (no operational role) | Reporting form, own reports and report details |
| `demo.verifier@campusfix.local` | TriageReviewer | Triage, blocked queue, verification, plus reporter functions |
| `demo.technician@campusfix.local` | Technician | Issues assigned to this technician only, progress/block/resume/completion |
| `demo.technician2@campusfix.local` | Technician | Separate assigned-work queue; synthetic completed example |

These fixed credentials and synthetic identities exist only when the explicit Development seed command is run in `Development`. Never reuse the password outside a disposable local preview. The seeder rejects reserved email addresses without its marker claim and does not grant Administrator to the demo verifier.

## Screens

The role-aware dashboard links to the signed-in user's report form and own reports; reviewers see triage and verification; technicians see their assigned-work queue. Demo data includes active, blocked, pending-verification and completed technician work so the details, activity and verification screens can be explored. Development sign-up remains available for creating additional reporter accounts.

## Verification and screenshots

The application was started from the M7 worktree on this Windows development computer at `https://localhost:7277`; `/health` returned `200 Healthy`. SQL Server Express migration application and synthetic seeding were executed against `CampusFix_M7_Preview`.

The real Microsoft Edge walkthrough used synthetic accounts and data. A technician signed in, submitted a report, saw its generated reference and initial `Submitted` status, then opened My Reports and the report detail with its persisted status history. A separate reporter account received the Access denied page when opening that report's URL; no reference or report body was shown. The reporter account's own seeded reports remained visible. Reviewers opened the triage and completion verification queues and the verification decision form. A technician opened their assigned queue, active work detail and blocked work detail. A technician request to the reviewer-only verification queue was denied. No state-changing M7 reviewer or technician actions were performed in the browser; those workflows are covered by automated integration tests.

Captured real application screens are in `Screenshots/M7-Browser-Preview/`: report confirmation, My Reports, report detail and required-field errors at a compact 673-pixel browser width; report detail, triage queue, technician queue, work details, blocked work, verification queue and verification details at desktop width. Edge iPhone SE emulation was reviewed at 375×667 after fixing the report heading and service label wrapping; the form's header, notice and first required control fit without horizontal page clipping. This is emulated mobile coverage, not a physical handset test. The dense triage table needs its own horizontal scrolling at compact widths. Dashboard and form desktop screenshots were not captured.

The 375-pixel mobile capture is `Screenshots/M7-Browser-Preview/report-form-mobile-375.png`; required-field feedback is in `report-validation-tablet.png`. No real reporter or DUT data is present in the screenshots.

Automated build/test/format results are recorded in [the M7 milestone record](milestones/M7-technician-operations.md). SQL Server evidence is distinct from SQLite integration coverage: the M7 SQL targeted workflow tests passed against `CampusFix_M7_WorkflowTest`, while the broader SQL Server suite was not fully green because an M5 test assumed an empty shared database after synthetic records existed. Screenshots are from the actual running app, not mockups.

## Limitations

- Locations and categories are clearly synthetic development seed records, not a verified DUT directory.
- No completion evidence upload is accepted. Secure private storage and authorized retrieval are not implemented.
- The reviewer, technician, retention, priority and operational processes are prototypes pending institutional decisions.
- Preview was run from the Codex M7 worktree on the same Windows computer, not from the older `Documents\\CampusFix` checkout. That checkout was not modified.
- This project does not claim DUT approval, production readiness or POPIA compliance. The .NET 9 / EF Core 9 stack is out of support as of November 2026; upgrade before any production deployment.
- M5 browser visual walkthrough remains a carried-forward evidence item.
