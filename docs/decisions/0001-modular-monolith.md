# ADR 0001: Modular ASP.NET Core monolith

- **Status:** Accepted for the current foundation
- **Date:** 2026-12-05

## Context

CampusFix is a browser-based ASP.NET Core MVC application on .NET 9 with SQL Server. Its future workflows and institutional integrations are not yet validated. The project needs clear ownership boundaries without the operational cost of distributed services.

## Decision

Use one deployable MVC web application with separate Domain, Application, Infrastructure and Web projects. Keep Domain free of infrastructure/presentation dependencies. Use Razor for the primary user interface and EF Core SQL Server for persistence. Keep business entities and migrations out until requirements are approved.

## Consequences

- Project references make dependency direction visible at build time.
- One deployment is simpler to develop, observe and operate than premature microservices.
- Infrastructure can be replaced behind useful application ports when requirements justify it.
- Developers must maintain project references deliberately and avoid using Web as a home for business logic.
- The design is not a claim that future scale or integration requirements are fully known.
