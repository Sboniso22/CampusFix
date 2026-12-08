# M6 requirements traceability

The authoritative project document was not accessible in this workspace. The table maps the explicit M6 FR requirements supplied for this implementation; statuses describe code and automated coverage and will be supplemented with SQL Server/CI evidence after verification.

| Requirement | Status | Implementation | Verification |
|---|---|---|---|
| FR-014 Review queue | Implemented | `TriageController.Index`, `TriageService.GetQueueAsync` | Role-protected integration workflow |
| FR-016 Suggest related reports | Implemented | Deterministic location/category/shared-term matcher with visible signals | Candidate, no-self and unrelated suppression integration assertions |
| FR-017 Link related reports to an issue | Implemented | `MaintenanceIssue`, `MaintenanceIssueReportLink`, explicit create/link actions | Multi-report link persistence integration assertions |
| FR-018 Mark candidate unrelated | Implemented | `UnrelatedReportDecision` normalized pair and reviewer action | Decision persistence and candidate suppression integration assertions |
| FR-019 Record outcome and reason, actor and time | Implemented | Append-only `TriageReview` with identity actor and UTC instant | Review and status history assertions |
| FR-020 Set approved priority | Partially implemented | Authorized selection from configured prototype values; approval of taxonomy is outstanding | Invalid code rejected; priority history integration assertion |
| FR-021 Display priority guidance where available | Implemented | Configured guidance shown with options and issue details; no SLA claims | View model/configuration and integration coverage |
| FR-022 Assign to authorized technician or team | Partially implemented | Eligible individual `Technician` accounts; no team subsystem exists | Ineligible assignment rejected; technician assignment asserted |
| FR-023 Reassign with reason | Implemented | Required reason and append-only previous/new assignee history | Reassignment integration assertion |
| FR-024 Display current ownership in queues | Implemented | Queue shows linked issue's current individual assignee | Queue DTO and workflow coverage |

Team assignment is deferred because no team model is present. Priority values are a prototype configuration and require institutional approval before operational use. The candidate algorithm is advisory and never rejects or deletes reports.
