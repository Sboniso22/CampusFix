# ADR 0002: EF Core with SQL Server

- **Status:** Accepted for the current foundation
- **Date:** 2026-12-05

## Context

The existing project targets .NET 9 and the product requirements specify Microsoft SQL Server. Database entities and institutional data rules have not been approved.

## Decision

Use EF Core 9's SQL Server provider and keep `CampusFixDbContext`, configuration and migrations in Infrastructure. Read the `DefaultConnection` from environment-aware configuration. Configure retry-on-transient-failure, UTC timestamp conversion and audit timestamp conventions. Do not connect or apply migrations automatically during startup. Version 9 is retained to honor the requested framework, using its final patch line; it is out of support as of 2026-11-10 and requires an approved supported-framework migration before production.

## Consequences

- SQL Server remains the persistence target without leaking provider APIs into Domain.
- Local development requires an available SQL Server only when persistence is exercised.
- Migrations require deliberate review and environment-specific rollout.
- Retry behavior is intended for transient connection faults; transaction/idempotency behavior must be revisited for each future unit of work.
