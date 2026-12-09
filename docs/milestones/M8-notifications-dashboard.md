# M8: Notifications and dashboard

## Scope

The authenticated home page now renders live data from the existing reporting and maintenance model. Reviewers/administrators see issue counts and recently updated work; technicians see only their assigned issues; each account sees only its own submitted reports. Reporter views do not include internal blocker or completion notes.

In-app notifications are persisted in `InAppNotifications`. Review, report linking, assignment, blocking/resumption, completion submission and verification outcomes create notifications for the affected reporter, assigned technician or reviewer group. Creation occurs in the same EF `SaveChanges` operation as the underlying workflow event. The inbox is limited to the signed-in recipient; marking another user's notification read returns not found. Links route through existing ownership/role-checked pages.

## Architecture and database

`IWorkspaceService` and dashboard/notification DTOs are in `CampusFix.Application.Notifications`; `WorkspaceService` performs role-scoped queries; `NotificationWriter` adds recipient-specific notifications to the current scoped EF context. `InAppNotification` stores recipient, event kind, safe summary, UTC creation/read timestamps and optional report/issue references. Migration `20261209153509_M8Notifications` creates the table with restrictive foreign keys and recipient/unread/time indexes.

No email, SMS, push or background delivery service was added.

## Verification

Release solution build passed with 0 warnings/errors. Unit tests passed 9/9 and SQLite integration tests passed 14/14, including M8 dashboard/role filtering, event notification, reporter privacy, owner-only read updates and unread counts. SQL Server migration `20261209153509_M8Notifications` applied to isolated `CampusFix_M8_Preview`, and the Development-only synthetic seed completed. This proves migration application, not a full SQL Server workflow test.

The live browser loaded the app at `https://localhost:7277` and showed the anonymous landing page. Browser sign-in could not be verified because SQL Server repeatedly timed out in the post-login phase during Identity's user lookup. A longer connection timeout did not resolve it. Authenticated dashboard and notification screens therefore remain unverified in the browser, despite passing integration tests. The local preview process remains available; the database login instability blocks interactive review.

## Remaining items

Dashboard metrics are operational summaries, not analytics. Notification email/push delivery, notification retention policy, physical-device visual review, approved DUT priority/location data, secure completion evidence uploads and institutional workflow approvals remain backlog items. M7's previously recorded M5/M6 carry-forward items remain applicable. No M8 PR or CI result is claimed until GitHub delivery is confirmed.
