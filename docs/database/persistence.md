# Database and persistence

## Technology and configuration

Persistence uses EF Core 9 with the SQL Server provider. The connection key is `DefaultConnection`. The development override points at SQL Server LocalDB, but the application does not assume LocalDB is installed. A reachable SQL Server is only necessary when a database operation is invoked; no database is contacted at app startup.

Store local connection strings in Web project user secrets. Supply deployment values via the hosting platform's secret manager and environment variable `ConnectionStrings__DefaultConnection`. Use encrypted SQL connections with a trusted server certificate. Avoid usernames/passwords in tracked configuration.

## Context and migrations

`CampusFixDbContext` is in Infrastructure. It discovers `IEntityTypeConfiguration<T>` implementations from its assembly, assigns explicit table names, uses `datetimeoffset` for `DateTimeOffset`, normalizes offsets to UTC, applies a default string length of 4000 and decimal precision of `(18,2)`, and fills `IAuditableEntity` timestamps using the injected `TimeProvider`.

M5 adds Identity tables and the `Campus`, hierarchical `Location`, `FaultCategory`, `FaultReport` and `ReportStatusHistory` entities. Configurations set bounded required fields, unique campus codes, unique report references, a reporter/submission index and report history indexes. Foreign-key deletion is restrictive to preserve history and reports. Inactive reference records remain available for existing reports but are excluded from new submissions.

The `M5ReportingMvp` migration is in Infrastructure. Generate future migrations with the Web project as startup, inspect generated migration source/SQL, and apply through a controlled release step. The app does not migrate automatically at ordinary startup. The explicit Development seed command applies migrations only when invoked in Development. Plan backup, rollback/forward-fix and restore verification before shared deployment.

## Naming and data types

- Table names use explicit entity names; column names follow EF property names unless a reviewed convention requires otherwise.
- Foreign keys should use the principal entity name plus `Id`.
- Choose primary-key strategy after deciding whether IDs must be generated across offline clients or integrated systems. Consider SQL Server index locality and public-ID exposure together.
- Store event/audit instants in UTC using `DateTimeOffset`. Do not use local server time for persisted business timestamps.
- Set `decimal(p,s)` per business meaning; the default `(18,2)` is only a safe starting convention.
- Set bounded string lengths in entity configuration; do not assume the context default is suitable for indexed fields.

## Reporting lifecycle

`FaultReport` is a reporter submission and can exist without a work item. A future `MaintenanceIssue` may group several reports; M5 intentionally has no MaintenanceIssue relationship. Initial status history is persisted with the report. Reference, reporter, campus, location, category, report and history deletes are restricted. Catalogues are deactivated to stop new selection while retaining historical references.

Development reference data uses synthetic names and `IsDevelopmentSample`; it is added by `--seed-development-data` only in the Development environment. No sample reports or test accounts are seeded.

## M6 triage lifecycle

`MaintenanceIssue` is a distinct operational work item and may have several explicit `MaintenanceIssueReportLink` records; a report can link to at most one issue. `TriageReview`, `IssuePriorityHistory` and `IssueAssignmentHistory` retain actor, reason and UTC time. `UnrelatedReportDecision` stores each normalized report pair once. Report and issue workflow entities use application-managed concurrency tokens. Foreign-key deletion is restrictive so ordinary deletes cannot erase audit history. Priority values remain configurable prototype values, not an approved taxonomy. Assignment supports individual Technician-role accounts; there is no team model.

Migration `20261208202340_M6Triage` creates the M6 schema. SQL Server runtime verification and SQLite test results are reported separately in the M6 milestone and PR evidence.

## M7 technician operations

Migration `20261209115931_M7TechnicianOperations` adds `MaintenanceIssues.WorkStatus`, `WorkActivities`, `CompletionSubmissions` and `CompletionVerifications`. Each activity, submission and verification stores its server-derived actor and UTC `DateTimeOffset`; bounded text lengths, issue/user foreign keys, issue/time indexes, restrictive delete behaviour and one verification per completion are configured. A workflow action updates the existing issue concurrency token in the same `SaveChangesAsync` as its audit entries; concurrent stale writes fail rather than silently overwriting state. No uploaded evidence files are accepted; secure attachment storage remains deferred.

The preview uses the isolated SQL Server database `CampusFix_M7_Preview`; its schema was applied and synthetic demo scenarios were seeded during M7. SQLite integration tests remain application-level coverage only. See [M7 implementation evidence](../milestones/M7-technician-operations.md) for distinct SQL Server and automated-test results.

## Proposed future model areas (not implemented)

Requirements discovery may call for concepts covering infrastructure locations, reports, classification, status history, ownership/assignment, communications, attachments, identity references, and audit history. These are discussion topics only. Avoid denormalized status copies and broad personal-data duplication until operational reporting, retention, and access rules are agreed.

## Database health

The current `/health` endpoint is process health, not SQL health. A future readiness check should only be introduced with clear operational semantics, timeouts, access considerations and a decision about whether database outage should remove the app from traffic. Never include connection strings or exception details in health responses.
# M8 notifications

`InAppNotifications` stores recipient-specific event summaries, optional report/issue references, and UTC creation/read times. Recipient, report, and issue foreign keys use restrictive deletion; a recipient/read/created index supports the inbox and unread count. M8 migration: `20261209153509_M8Notifications`.
