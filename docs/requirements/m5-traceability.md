# M5 requirement traceability

| Requirement | Implementation | Verification |
|---|---|---|
| FR-006 Create a fault report | `ReportService.CreateAsync`, `ReportsController.Create` | `ReportingTests.ReportService_PersistsUniqueReferenceAndHistoryAndScopesReadsToOwner`; `ReportingWorkflowTests.AuthenticatedReporter_CreatesViewsAndOwnsPrivateReport` |
| FR-007 Required fields | `ReportInputModel` data annotations and `ReportService.CreateAsync` length/selection checks | MVC server validation; invalid-selection unit test; antiforgery/report workflow integration tests |
| FR-008 Approved locations | Active Campus/Location/FaultCategory queries and server-side campus-location match; synthetic development seed | `ReportService_RejectsInactiveAndMismatchedCatalogValues`; repeatable seed command |
| FR-009 Optional attachments | Deferred; no upload endpoint or public storage | Explicitly documented in [M5 milestone](../milestones/M5-reporting-mvp.md) and [security baseline](../security/baseline.md) |
| FR-010 Input validation | MVC model validation, catalog validation, bounded schema lengths, Razor encoding | SQLite reporting tests and HTTP form integration coverage |
| FR-011 Unique reference | CSPRNG-generated `CF-YYYY-XXXXXXXXXX`; unique EF index; collision retry | `ReferenceGenerator_ReturnsHumanReadableValuesAndAvoidsAmbiguousCharacters`; duplicate insert rejected by SQLite unique index |
| FR-012 Reporter and timestamp | Identity NameIdentifier from authenticated principal and injected `TimeProvider` UTC | Authenticated workflow and UTC persistence assertions |
| FR-013 Confirmation | Post/Redirect/Get to owner-filtered reference confirmation | Authenticated workflow verifies redirect and persisted confirmation |
| FR-031 Own-report visibility | Owner predicate is applied to ID/reference queries before materialization; authenticated controller | Integration test signs in two accounts and expects 404 for the other account |
| FR-034 Status history | Initial Submitted event is persisted with report in one `SaveChanges`; no user edit route | Domain history unit test and persisted history SQLite assertion |

Automated tests use SQLite for relational behavior and `WebApplicationFactory` for HTTP behavior. Applying the migration against SQL Server remains unverified until a development SQL Server endpoint is available.
