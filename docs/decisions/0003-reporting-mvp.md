# ADR 0003: Reporter-owned fault reports for M5

- **Status:** Accepted for the M5 implementation
- **Date:** 2026-12-08

## Context

M5 needs a complete reporter-facing submission capability while the operational maintenance workflow and institutional reference data remain unapproved. The existing foundation is an ASP.NET Core MVC modular monolith with EF Core and SQL Server.

## Decision

- Model `FaultReport` separately from future `MaintenanceIssue`; M5 reports exist independently.
- Use ASP.NET Core Identity with local Development-only registration. Do not represent it as DUT identity.
- Keep status as persisted history events and record the initial Submitted event in the same database save as the report.
- Enforce a unique, server-generated human-readable reference with a SQL unique index and collision retry.
- Require active campus, location and category records, and enforce the location's campus relationship on the server.
- Provide synthetic, explicitly labelled development catalog data behind an explicit idempotent seed command.
- Defer attachments until private storage, scanning and authorization boundaries exist.

## Consequences

Reports are owner-scoped in the application query and have restrictive delete behavior. Later maintenance workflows can link reports to an operational issue without changing the meaning of a report. The project requires a SQL Server connection for schema application and live use. SQLite tests improve repeatability but do not verify SQL Server behavior. Development account creation is not suitable as public production enrollment.
