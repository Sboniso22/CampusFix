# M8 traceability

| Capability | Implementation | Evidence | Status |
|---|---|---|---|
| Management dashboard | `HomeController.Index`, `WorkspaceService` reviewer counts and recent issue list | Workspace integration test; SQL Server migration | Implemented |
| Technician dashboard | `WorkspaceService` current-user assignment query | Workspace integration test and M7 assignment access tests | Implemented |
| Reporter dashboard and privacy | Own-reporter query; no internal notes in dashboard DTO | Workspace integration test; existing report ownership tests | Implemented |
| In-app notification creation | `NotificationWriter` integrated with M6 triage and M7 work services | Review notification integration test; M7 workflow regressions | Implemented for review, linking, assignment, block/resume, completion submission and verification outcomes |
| Notification recipient isolation | Recipient-scoped query and mark-read lookup | Cross-user mark-read integration test | Implemented |
| Authorized notification links | Report links use reporter-owned detail; issue links use existing reviewer/assignee routes | Existing M5/M6/M7 server authorization tests; browser review pending | Implemented; browser interaction evidence incomplete |

No outbound messaging, analytics pipeline, retention controls, verified institutional guidance or secure evidence storage is introduced by M8.
