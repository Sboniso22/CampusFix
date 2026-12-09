# Security baseline

This document describes implemented foundations and work still required. CampusFix is not certified or production-ready.

## Implemented

- Connection strings are configuration values; local secret guidance uses .NET user secrets. No credential is committed in application settings.
- HTTPS redirection is enabled; HSTS is enabled outside Development.
- Unsafe MVC requests receive global antiforgery validation. Antiforgery cookies are marked Secure.
- Razor's normal HTML encoding remains enabled. EF Core parameterizes query APIs; no raw SQL is currently used.
- Production exceptions route to a generic MVC error page. The request reference is safe to share with support and does not contain exception details.
- JSON console logging and an `X-Request-ID` response header support troubleshooting.
- Responses set a restrictive Content Security Policy, `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` and a limited `Permissions-Policy`.
- `AllowedHosts` defaults to local development hosts. Configure actual deployment hosts explicitly.
- Health output contains only a generic healthy status.
- ASP.NET Core Identity stores passwords using framework password hashing. Local registration is available only in Development; passwords require 12 characters, a digit and uppercase letter, and lockout follows five failed attempts. Identity cookies are HttpOnly, Secure, SameSite Lax and expire after 30 minutes with sliding renewal.
- Fault-report endpoints require authentication. Owner filters are applied in Infrastructure queries for both identifiers and references; other users receive 404. Create/logout/login/register POST requests use global antiforgery validation. Reporter identity and UTC submission timestamps are server-derived.
- Report references have a database unique constraint. Report, reporter, catalog and history foreign keys restrict deletion. No ordinary-user edit or delete operation exists for report history.
- M6 triage queue/review and M7 verification routes require the reviewer or administrator policy; technician operations require the Technician role and query the issue against the authenticated technician's current assignment on every read and write. Actor IDs and timestamps come from the authenticated principal and `TimeProvider`, not form values.
- M7 workflow transitions are enforced in domain entities and application service paths. A blocker and return-for-work comment are required; technician completion enters `PendingVerification`; only reviewers/admins may verify and the submitting technician cannot verify their own completion. Work activities, completion submissions and verification records have restrictive foreign keys, and issue concurrency tokens protect multi-record updates.
- `--seed-development-demo-data` is Development-only and explicitly invoked. It creates synthetic local accounts and records; the fixed preview password is for disposable local demonstration only. The verifier receives reviewer access only, not administrator access. These accounts and credentials must not be enabled or reused outside local development.

## Identity and authorisation

Local ASP.NET Core Identity is implemented for the M5 development flow. It is not DUT SSO or an approved production identity scheme. No user receives the Administrator role by default; operational routes must use explicit role/policy authorization. The `OperationalAdministrator` policy is defined for future operational functions, but no operational administration module is implemented.

Use policy-based authorisation tied to validated capabilities. Define least-privilege roles, staff account lifecycle, emergency access, session expiry, MFA expectations and audit events before enabling sensitive functions. Store secrets in user secrets locally and a managed deployment secret store in hosted environments.

## Data and logs

Do not log passwords, tokens, full connection strings, uploaded file contents or unnecessary personal information. Define retention, deletion, access and breach handling with the data owner. Attachments are deferred. File upload work must add size/type validation, malware scanning strategy, safe storage outside executable web roots, random server-side names and authorization checks before accepting files.

## Remaining security work

- Production identity provisioning, email verification/recovery, administrator lifecycle, MFA and operational role approval.
- Threat model and review of trust boundaries, abuse cases, privacy obligations and institutional rules.
- Rate limiting and request-size limits for endpoints that accept user-controlled content.
- Database least-privilege identities, backups, encryption-at-rest decisions and access monitoring.
- Security headers and TLS configuration verified against the actual production hosting topology.
- Dependency vulnerability review and secret scanning in repository CI.
- Operational logging retention, alerting and incident response.

## Review rule

Security controls must be tested in the deployed topology. A successful local build does not prove secure deployment or institutional compliance.
# M6 triage access

Operational queue, report review and issue-management routes require the `TriageReviewer` or `Administrator` policy. Ordinary registered users receive neither role. Assignment targets must be active accounts in the `Technician` role; the browser cannot supply reviewer/assignment actor identity. Unsafe requests retain antiforgery validation. Ownership checks on reporter-facing report routes remain in force after triage.

Review, link/unrelated decisions, priority changes and assignment changes persist the authenticated actor and server UTC time. Restrictive foreign keys and app-managed concurrency tokens protect audit and workflow consistency. Related-report signals are visible to authorized reviewers only. They never make automated decisions. Development role seeding creates role definitions only and does not grant them to users.

Priority settings are prototype configuration, not institutional approval. The app does not claim DUT approval or POPIA compliance; privacy assessment, retention policy, official identity integration, secure attachments and operational approvals remain outstanding.
# M8 dashboard and notifications

Dashboard query scope is based on the authenticated role and user ID. Reporter summaries query only that reporter's reports and omit internal maintenance notes. Notification reads and mark-read operations are scoped to the authenticated recipient; destination pages continue to enforce their existing report ownership, technician assignment, and reviewer-role checks. Workflow event notifications are stored with the same EF unit-of-work as the event and contain short summaries rather than blocker or completion notes for reporters.
