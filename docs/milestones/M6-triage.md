# M6: Triage

## Scope and status

M6 adds an authenticated, role-protected human triage workflow after M5 reporter submission. `FaultReport` remains the reporter's immutable submission record; `MaintenanceIssue` is the operational work item. A maintenance issue can group multiple reports through explicit, auditable links. Candidate matching is deterministic and advisory; reviewers decide whether to link or mark reports unrelated. No report is automatically rejected, merged, or deleted.

The official `CampusFix_Final_Master_Project_Document`, Version 1.0 dated 4 December 2026, was not available in the accessible workspace during this implementation. The M6 requirements and FR identifiers are therefore mapped from the supplied milestone scope and existing repository requirements. This limitation does not imply approval of any prototype configuration.

## Implemented workflow

- Reviewer queue with status, campus, category and configured-priority filters; shows report reference, campus, location, category, submission time, current status, linked issue priority and current assignee. The queue is bounded to the 250 most recent reports.
- Reviewers record an outcome, reason, authenticated actor and server UTC time. A triage review and its status history event are persisted together.
- Advisory candidates are drawn from other reports on the same campus, and explain matching location, category and/or shared description terms. The source report is excluded. Candidate pairs already marked unrelated and reports already grouped with the same issue are suppressed.
- Authorized reviewers explicitly create a maintenance issue or link a report to an existing issue. Issue reference is unique in the database; report-to-issue cardinality is one report to at most one issue and many reports per issue.
- Reviewers can record an unrelated pair decision. Both reports remain unchanged and retained; the pair is not presented again as an unresolved candidate.
- Reviewers set configured prototype priority and see its guidance. Priority changes have actor, reason, UTC time and history.
- Reviewers assign an issue to an active individual account in the `Technician` role and can reassign it with a required reason. Assignment history records prior/new technician, actor and UTC time. Team assignment is deferred because the application has no team model.
- App-managed concurrency tokens reject stale report and issue workflow writes. ASP.NET Core authorization and antiforgery protect the endpoints.

## Roles and local setup

The reviewer policy permits `TriageReviewer` and `Administrator`. Assignment targets must hold `Technician` and must not be locked. Development seeding creates these role definitions idempotently but does not create accounts or grant roles. Account registration is Development-only and grants no operational role. A trusted administrator must provision roles; never promote ordinary accounts automatically.

Use a SQL Server development connection via User Secrets or environment configuration. Run the normal EF migration and explicit Development seed instructions in the README. Do not use production records or credentials for local verification.

Priority codes and guidance currently live in `Triage:Priorities` in `appsettings.json` as prototype configuration. These values have no DUT approval and make no response-time or SLA promise. Matching uses same location, same category and shared non-stopword description terms of at least four characters. It is explainable, bounded to recent same-campus reports, and not an automated decision.

## Data and migration

Migration `20261208202340_M6Triage` adds triage reviews, maintenance issues, report links, unrelated-pair decisions, issue assignment history, priority history and application-managed report concurrency tokens. Restrictive foreign keys preserve audit history. `MaintenanceIssue.Reference` and the report-link `FaultReportId` are unique. Unrelated pairs use a normalized composite key.

Migration `20261208202340_M6Triage` was applied to isolated SQL Server Express database `CampusFix_M6_Verification`. The SQL-backed integration run passed 10/10 tests with no skips, including HTTP submission/triage/ownership checks and SQL Server persistence. Direct SQL inspection found persisted synthetic reports, status history, review events, issues, report links, unrelated decisions, assignments and priority events; the issue reference and report-link indexes are unique and related foreign keys use `NO_ACTION`. Database counts reflect accumulated synthetic test runs, not production records. SQLite test results are reported separately and do not establish SQL Server compatibility.

## Verification record

Release build passed with 0 warnings and 0 errors. The complete SQLite/default suite passed 17 tests (7 unit, 10 integration; 0 failed, 0 skipped). The SQL Server-backed integration suite passed 10 tests (0 failed, 0 skipped) against `CampusFix_M6_Verification`. `dotnet format CampusFix.sln --verify-no-changes` and `git diff --check` passed. A visual browser walkthrough was not completed because the available browser automation did not initialize and local HTTPS access from the automation context failed; see manual steps below.

Automated tests cover the reviewer authorization boundary, candidate explanation and self-exclusion, review/status-history persistence, issue creation and multiple explicit links, unrelated pair persistence/suppression, configured priority validation, technician eligibility, assignment/reassignment history, antiforgery, reporter ownership after triage, uniqueness and stale-write rejection. The final exact build/test counts and SQL workflow evidence are recorded in the PR description.

The M5 visual browser walkthrough remains outstanding. The local interactive/browser automation did not complete in this environment; M6 test-host HTTP workflow coverage does not constitute responsive visual verification. Approved DUT location data, secure attachments, team assignment and an approved priority taxonomy remain outstanding. Do not claim production readiness, DUT approval, POPIA compliance, or operational acceptance.

## Requirements traceability

See [M6 requirements traceability](../requirements/m6-traceability.md). The official master document was unavailable in the workspace; the mapping follows the user-supplied M6 requirements.

### Manual visual walkthrough when automation is unavailable

Run Development against an isolated SQL Server database and open the HTTPS URL printed by ASP.NET Core. Register synthetic Account A at `/Account/Register`; submit a report and record its reference; open My Reports and report details. Provision a separate reviewer account with the `TriageReviewer` role through a trusted local administration mechanism, visit `/Triage`, open the report, record a reasoned review, create an issue, and inspect status history. Provision Account B without reviewer access and confirm it is redirected from `/Triage`. In the reviewer view, link a second report, mark a candidate unrelated, change priority, assign and reassign to two `Technician` accounts. Repeat at desktop and mobile viewport widths. Submit an empty report form and verify server errors and no persisted record. Do not grant operational roles through registration or use real DUT data.
