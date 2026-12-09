# Architecture overview

## Boundaries

- **Web** owns MVC controllers, Razor views, HTTP filters/middleware, static assets, presentation models and the composition root.
- **Application** owns use cases, application services, request/response models and ports needed by use cases. It currently registers the built-in `TimeProvider` for deterministic time in later services.
- **Domain** owns reporting, triage and technician-operation concepts and workflow invariants; audit activity is represented by append-only records.
- **Infrastructure** implements persistence and future external adapters. It owns `CampusFixDbContext`, SQL Server configuration, EF conventions and migrations.

Dependency direction is inward: Domain has no project references; Application may reference Domain; Infrastructure references Application and Domain; Web references Application and Infrastructure to compose the runtime. Controllers should call application use cases as they are added and should not perform database work directly.

## Request lifecycle

1. ASP.NET Core receives a browser request and applies exception handling, request correlation and security headers.
2. HTTPS redirection, routing and MVC antiforgery filters run.
3. A controller returns a Razor view or an HTTP health response.
4. Future use cases will coordinate Domain rules and Application ports; Infrastructure adapters will fulfil persistence or integration ports.
5. ASP.NET Core JSON console logging records diagnostics. The response's `X-Request-ID` mirrors the request trace identifier.

## Dependency injection

`Program.cs` is the only composition root. `AddApplication` registers framework-neutral application dependencies. `AddInfrastructure` accepts configuration, validates the presence of `ConnectionStrings:DefaultConnection`, and registers the SQL Server DbContext. Registration does not open a database connection.

M5 adds reporter-owned reporting entities in Domain, use-case contracts in Application, EF configuration/Identity/reporting persistence in Infrastructure, and MVC controllers/view models/Razor screens in Web. Report creation validates active reference data, generates a unique reference and adds the initial status-history event before one atomic `SaveChangesAsync`. Controllers obtain owner identity only from the authenticated principal.

M6 adds a separate `MaintenanceIssue`, explicit links to one or more `FaultReport` records, review and assignment history, priority, and role-gated triage. M7 adds technician work status, append-only work activities, completion submissions and reviewer verification. Workflow coordination and eligibility checks live in Infrastructure behind Application contracts; MVC controllers pass the authenticated principal's identity and remain focused on HTTP validation and responses. Work state, activity, and completion/verification records are saved together through EF Core; the issue concurrency token rejects stale concurrent updates.

## Design choices

- Keep MVC and Razor as the primary browser architecture. No SPA or client-side application framework is introduced.
- Keep infrastructure packages out of Domain and Application except for DI abstractions in Application.
- Avoid empty service/repository abstractions. Add interfaces at use-case or infrastructure boundaries only when they improve testability, ownership or replaceability.
- Keep SQL Server migrations in Infrastructure and require deliberate review before applying them outside local development.
- Keep dashboards as role-scoped projections over existing workflow data; persist only in-app event notifications, not a separate analytics or messaging subsystem.
- Do not add generic CRUD pages, dashboards or sample business data before workflows are validated.

## Project dependency check

```text
CampusFix.Domain          (no project references)
       ↑              ↑
CampusFix.Application     CampusFix.Infrastructure
       ↑                         ↑
       └──────── CampusFix.Web ───┘
```
# M6 triage

Infrastructure implements the triage use cases behind `ITriageService`; the MVC controller handles HTTP, model validation and feedback. The Domain owns review, priority and assignment records plus report-to-issue invariants. `FaultReport` and `MaintenanceIssue` are separate concepts: reports remain reporter-owned submissions, and a maintenance issue can explicitly group multiple reports. Reviewer and administrator policies protect operational triage routes; only active `Technician` accounts are assignment targets. See [ADR 0004](../decisions/0004-triage-and-issue-linking.md).

Related-report suggestions are deterministic advisory signals (location, category and shared description terms). Human decisions and reasoned audit records are persisted; no automatic rejection or merging occurs. Assignment, priority, status, and link changes use app-managed concurrency tokens and persistence in the existing modular monolith.
