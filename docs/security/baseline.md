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

## Identity and authorisation

No sign-in, user store, external identity integration, roles or access policies are configured. Before operational workflows, agree whether local ASP.NET Core Identity or an institution-approved OpenID Connect provider is appropriate. Institutional SSO requires authorization and configuration from the institution; do not invent tenant IDs, redirect URIs or approval.

Use policy-based authorisation tied to validated capabilities. Define least-privilege roles, staff account lifecycle, emergency access, session expiry, MFA expectations and audit events before enabling sensitive functions. Store secrets in user secrets locally and a managed deployment secret store in hosted environments.

## Data and logs

Do not log passwords, tokens, full connection strings, uploaded file contents or unnecessary personal information. Define retention, deletion, access and breach handling with the data owner. File upload work must add size/type validation, malware scanning strategy, safe storage outside executable web roots, random server-side names and authorization checks before accepting files.

## Remaining security work

- Identity, role and policy authorisation; session and cookie settings for authenticated accounts.
- Threat model and review of trust boundaries, abuse cases, privacy obligations and institutional rules.
- Rate limiting and request-size limits for endpoints that accept user-controlled content.
- Database least-privilege identities, backups, encryption-at-rest decisions and access monitoring.
- Security headers and TLS configuration verified against the actual production hosting topology.
- Dependency vulnerability review and secret scanning in repository CI.
- Operational logging retention, alerting and incident response.

## Review rule

Security controls must be tested in the deployed topology. A successful local build does not prove secure deployment or institutional compliance.
