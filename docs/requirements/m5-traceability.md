# M5 requirement traceability

| Requirement | Implementation | Verification |
|---|---|---|
| FR-006 Create a fault report | `ReportService.CreateAsync`, `ReportsController.Create` | `ReportingTests.ReportService_PersistsUniqueReferenceAndHistoryAndScopesReadsToOwner`; `ReportingWorkflowTests.AuthenticatedReporter_CreatesViewsAndOwnsPrivateReport` |
| FR-007 Required fields | `ReportInputModel` data annotations and `ReportService.CreateAsync` length/selection checks | MVC server validation; invalid-selection unit test; antiforgery/report workflow integration tests |
| FR-008 Approved locations | Active Campus/Location/FaultCategory queries and server-side campus-location match; synthetic development seed | `ReportService_RejectsInactiveAndMismatchedCatalogValues`; repeatable seed command |
| FR-009 Optional attachments | Deferred; no upload endpoint or public storage | Explicitly documented in [M5 milestone](../milestones/M5-reporting-mvp.md) and [security baseline](../security/baseline.md) |
| FR-010 Input validation | MVC model validation, catalog validation, bounded schema lengths, Razor encoding | SQLite reporting tests and HTTP form integration coverage |
| FR-011 Unique reference | CSPRNG-generated `CF-YYYY-XXXXXXXXXX`; unique EF index; collision retry | `ReferenceGenerator_ReturnsHumanReadableValuesAndAvoidsAmbiguousCharacters`; duplicate insert rejected by SQLite unique index and SQL Server error 2601 |
| FR-012 Reporter and timestamp | Identity NameIdentifier from authenticated principal and injected `TimeProvider` UTC | Authenticated workflow; SQL Server persisted report owner and UTC timestamp inspected |
| FR-013 Confirmation | Post/Redirect/Get to owner-filtered reference confirmation | Authenticated HTTP workflow verifies redirect and persisted confirmation reference |
| FR-031 Own-report visibility | Owner predicate is applied to ID/reference queries before materialization; authenticated controller | Integration test signs in two accounts and expects 404; SQL Server-backed HTTP check as Account B returned 404 for Account A's report |
| FR-034 Status history | Initial Submitted event is persisted with report in one `SaveChanges`; no user edit route | Domain test; SQLite persistence assertion; SQL Server report and initial Submitted history row inspected |

Automated tests use SQLite for relational behavior and `WebApplicationFactory` for HTTP behavior: 7 unit and 8 integration tests passed, 0 failed, 0 skipped. Separately, the migration and report workflow were verified on SQL Server Express in the isolated `CampusFix_M5_Verification` database. Browser UI and responsive visual verification remain outstanding; see the [M5 milestone record](../milestones/M5-reporting-mvp.md). Attachments remain deferred because secure private storage and authorised retrieval are not available. The official master document was not available in the workspace used for this verification.
