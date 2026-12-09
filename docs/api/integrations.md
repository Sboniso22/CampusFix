# API and integration principles

M5 provides MVC/Razor account and fault-reporting pages plus `/health`. No REST API, map, email delivery, institutional identity provider or external service is integrated. Local ASP.NET Core Identity is used only for Development accounts and is not DUT authentication.

## API conventions for a future API

Keep MVC/Razor as the primary interface. Add REST endpoints only when another client or integration needs them. Before implementation, decide API versioning from compatibility needs, use standard HTTP status codes, validate input at the boundary, return a consistent error shape, document contracts with OpenAPI, and apply authentication, authorisation, rate limits and audit rules. API versioning and OpenAPI packages are not added without an actual API.

## Integration boundary

Use application-owned ports and infrastructure adapters for remote calls. Set timeouts, cancellation, bounded retries for safe idempotent operations, explicit error handling and telemetry. External services must not become prerequisites for the core report/maintenance workflow. Preserve a usable manual location and notification fallback where appropriate.

## Candidate register

Candidates below are not approved integrations. Re-check each provider's current terms and limits during a decision review before use.

| Area | Candidate | Cost/licence and constraints to evaluate | Decision |
|---|---|---|---|
| Mapping UI | Leaflet | Library is BSD-2-Clause; attribution notice must be retained. A separate tile provider is still required, with its own usage terms. | No map UI selected. |
| Base map tiles | OpenStreetMap Foundation standard tiles | OSM data is open, but the public raster tile servers are donation-funded, best-effort, have no SLA, and require correct attribution and caching under the tile policy. They are not a free production tile hosting contract. | Do not depend on public tiles for essential workflows. Select an institution-approved provider or self-host only after volume, privacy and operational review. |
| Geocoding | Public Nominatim | Public service has a strict usage policy including an absolute maximum of one request per second and prohibits heavy use. Registration/API key requirements and commercial free-tier assumptions must not be inferred; public service availability is best effort. | No autocomplete or essential workflow dependency. Consider only low-volume, policy-compliant use or self-hosting after review. |
| Email development | Mailpit | MIT-licensed local SMTP capture tool; it is for development/testing and is not a production mail relay. Running it requires installing/running the tool (often via Docker). | Optional future local development aid; not required now. |
| Email delivery | Institution-provided SMTP or another approved relay | Cost, sender-domain control, quotas, deliverability, personal-data location, and credentials depend on the selected institution/vendor. | No delivery service selected. |
| Authentication | ASP.NET Core Identity | Self-hosted OSS (MIT) option supported by ASP.NET Core; still needs user lifecycle, password policy, account recovery and operational controls. Institution-approved SSO may be preferable but requires institutional registration and approval. | Development-only account sign-in is used for M5. Production identity remains undecided; no DUT integration or approval is implied. |

Current source checks (5 Dec 2026): [OSM tile policy](https://operations.osmfoundation.org/policies/tiles/), [Nominatim usage policy](https://operations.osmfoundation.org/policies/nominatim/), [Leaflet licence](https://github.com/Leaflet/Leaflet/blob/main/LICENSE), [Mailpit licence and purpose](https://mailpit.axllent.org/docs/development/), [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=asp), and [GitHub Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions). Provider terms can change; reconfirm before adoption.
# M6 operational web endpoints

M6 exposes MVC/Razor triage routes rather than a public JSON API. Queue, review, candidate, issue-linking, unrelated-decision, priority and assignment actions require the reviewer policy. State-changing forms use antiforgery validation and input view models; there is no client-controlled actor field. Candidate matching is advisory and authorized reviewers explicitly confirm links.
