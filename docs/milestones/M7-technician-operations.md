# M7: Technician Operations

## Scope delivered

M7 extends the M5 reporter-owned `FaultReport` and M6 operational `MaintenanceIssue` model. A technician's assigned-work queue is scoped to the current authenticated identity. The workflow records start, progress, blocked, resumed, completion-submitted, verification-approved and completion-returned activity. Blockers and return reasons require text. Completion is submitted into `PendingVerification`; a `TriageReviewer` or `Administrator` can approve or return it. The submitting technician cannot verify their own completion. Reporters continue to see their original report information, not internal maintenance notes.

The authenticated workspace now provides a role-aware dashboard and navigation into reporting, triage, technician and verification pages. No separate work-item is created per report and no report is rejected, merged or deleted by this workflow.

## Data and architecture

`MaintenanceIssue.WorkStatus` and the new `WorkActivity`, `CompletionSubmission` and `CompletionVerification` entities are persisted in SQL Server by migration `20261209115931_M7TechnicianOperations`. Foreign-key deletion is restrictive; completion verification is unique per completion; issue concurrency tokens guard concurrent state changes. Application contracts live in `CampusFix.Application.Triage`, orchestration in `TechnicianOperationsService`, and role/HTTP handling in the Web controllers.

The secure evidence-file requirement is not implemented: no private file store, retrieval authorization, scanning or retention boundary exists. Evidence uploads remain deferred. Team assignment and external identity are also out of scope.

## Roles

- `Technician`: view and update only issues currently assigned to their identity.
- `TriageReviewer`: view blocked/verifier queues and approve or return work; existing M6 grants triage review capabilities.
- `Administrator`: reviewer capabilities and operational administration policy.
- `Reporter`: submit and view own reports only; no maintenance notes or operational routes.

The Development-only demo seeder creates synthetic local accounts. It is not DUT SSO or a production provisioning flow. Demo credentials are documented in [M7 browser preview](../M7-browser-preview.md).

## Verification evidence

- Release solution build: passed with 0 warnings and 0 errors.
- Unit tests: 9 passed, 0 failed, 0 skipped.
- SQLite integration tests: 12 passed, 0 failed, 0 skipped.
- SQL Server targeted M7 workflow integration tests: 2 passed, 0 failed, against isolated `CampusFix_M7_WorkflowTest`.
- SQL Server Express migration and schema/demo seed applied to isolated `CampusFix_M7_Preview`; schema constraints and restrictive foreign keys were inspected. This does not mean the full SQL Server integration suite passed.
- Full SQL Server suite did not pass cleanly: an existing M5 `MissingRequiredFields_AreRejectedByTheServer` test expects an empty shared database and failed after synthetic reports already existed. The database was preserved; this is a test-isolation issue and remains to be corrected.
- `dotnet format CampusFix.sln --verify-no-changes --no-restore`: passed. Formatter write mode had previously failed to infer encoding; affected source files were normalized without changing their content and verify mode now passes.
- Full solution format verification passed after the M7 test-host fix. `git diff --check` is part of the final pre-commit checks.
- The test hosts now use an ephemeral Data Protection key provider. The sandbox denied writes to the default user-profile key directory, which had made antiforgery token generation fail in earlier test runs. The change is test-only; runtime key storage and antiforgery protection are unchanged.
- Real Edge walkthrough: report creation, confirmation/reference, My Reports, report details/history, cross-account denial, reviewer queue/detail, technician assigned queue and active/blocked details were observed. A technician was denied reviewer verification access. Browser screenshots and viewport limitations are listed in [M7 browser preview](../M7-browser-preview.md).
- Desktop, compact/tablet and Edge iPhone SE emulation at 375×667 were inspected. A mobile heading/eyebrow overflow was found and corrected in `wwwroot/css/site.css`; the report form then fit the emulated viewport without horizontal clipping. See [M7 browser preview](../M7-browser-preview.md).
- GitHub Actions results for the M7 pull request are pending delivery.

SQLite integration results are not represented as SQL Server proof. The supplied official master project document was not found in this repository; requirement wording is traced to the M7 prompt. No DUT approval, operational acceptance, POPIA compliance or production readiness is claimed.

## Carried forward

M5 browser visual verification, approved production campus/location reference data, secure attachments, M6 priority-guidance validation and team assignment, institutional identity/role/retention decisions, and the supported .NET runtime upgrade remain outstanding. These limitations do not prevent review of this prototype milestone.

See [M7 FR traceability](../requirements/m7-traceability.md) and [the local browser preview guide](../M7-browser-preview.md).
