# Database and persistence

## Technology and configuration

Persistence uses EF Core 9 with the SQL Server provider. The connection key is `DefaultConnection`. The development override points at SQL Server LocalDB, but the application does not assume LocalDB is installed. A reachable SQL Server is only necessary when a database operation is invoked; no database is contacted at app startup.

Store local connection strings in Web project user secrets. Supply deployment values via the hosting platform's secret manager and environment variable `ConnectionStrings__DefaultConnection`. Use encrypted SQL connections with a trusted server certificate. Avoid usernames/passwords in tracked configuration.

## Context and migrations

`CampusFixDbContext` is in Infrastructure. It discovers `IEntityTypeConfiguration<T>` implementations from its assembly, assigns explicit table names, uses `datetimeoffset` for `DateTimeOffset`, normalizes offsets to UTC, applies a default string length of 4000 and decimal precision of `(18,2)`, and fills `IAuditableEntity` timestamps using the injected `TimeProvider`.

There are no entities, tables or migrations yet. The conventions are a baseline, not a substitute for per-property design. Each future entity configuration should explicitly define lengths, requiredness, indexes, delete behaviour, decimal semantics, and any sensitive data constraints. Add indexes to support measured access patterns rather than indexing every foreign key automatically.

After requirements and domain entities are approved, add migrations to Infrastructure with the Web project as startup. Inspect migration source and generated SQL. Apply migrations through a controlled release step, not automatically on application startup. Plan backup, rollback/forward-fix and restore verification before shared deployment.

## Naming and data types

- Table names use explicit entity names; column names follow EF property names unless a reviewed convention requires otherwise.
- Foreign keys should use the principal entity name plus `Id`.
- Choose primary-key strategy after deciding whether IDs must be generated across offline clients or integrated systems. Consider SQL Server index locality and public-ID exposure together.
- Store event/audit instants in UTC using `DateTimeOffset`. Do not use local server time for persisted business timestamps.
- Set `decimal(p,s)` per business meaning; the default `(18,2)` is only a safe starting convention.
- Set bounded string lengths in entity configuration; do not assume the context default is suitable for indexed fields.

## Proposed future model areas (not implemented)

Requirements discovery may call for concepts covering infrastructure locations, reports, classification, status history, ownership/assignment, communications, attachments, identity references, and audit history. These are discussion topics only. Avoid denormalized status copies and broad personal-data duplication until operational reporting, retention, and access rules are agreed.

## Database health

The current `/health` endpoint is process health, not SQL health. A future readiness check should only be introduced with clear operational semantics, timeouts, access considerations and a decision about whether database outage should remove the app from traffic. Never include connection strings or exception details in health responses.
