# ADR 0004: Human triage and explicit report-to-issue links

## Status

Accepted for the M6 prototype.

## Decision

Keep `FaultReport` as the original reporter submission and introduce `MaintenanceIssue` as a distinct operational work item. Link each report to at most one issue through a persisted link that records the reviewing actor, reason and UTC time; one issue may group multiple reports. Create/link decisions are explicit reviewer actions. Do not automatically merge, reject or delete reports.

Store append-only triage reviews, unrelated-candidate decisions, priority changes and assignment changes. Protect queue and mutations using the `TriageReviewer`/`Administrator` policy. Assign to individual accounts explicitly authorized with `Technician`. Use configurable, clearly prototype priorities and deterministic, human-reviewed candidate signals.

## Consequences

This provides an auditable boundary for future technician work without implementing technician queues or activity management. Unique references, restrictive foreign keys and optimistic concurrency protect the core records. Teams, approved priority taxonomy, response targets and official campus data remain decisions for stakeholders; none are assumed by the prototype.
