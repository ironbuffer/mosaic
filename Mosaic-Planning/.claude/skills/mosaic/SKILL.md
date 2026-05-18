# Skill: Mosaic — Core Architecture

## Feature
The shared architectural spine of the Mosaic API: solution structure, layering, DI composition, middleware pipeline, configuration model, and request lifecycle.

## What it is
Mosaic is a .NET 9 ASP.NET Core Web API split into 7 projects (Api, Application, Domain, Infrastructure, Scraping, Generation, Contracts). Requests flow through a fixed middleware pipeline → controllers → MediatR handlers → repositories → EF Core or Dapper → SQL Server. Background work runs on Hangfire. Redis backs distributed caching and idempotency.

## Solution layout
```
Mosaic.sln
  src/
    Mosaic.Api             HTTP host, middleware, auth, Swagger, health
    Mosaic.Application     MediatR handlers, validators, DTOs, mappers, behaviors
    Mosaic.Domain          Entities, VOs, enums (no dependencies)
    Mosaic.Infrastructure  EF Core, Dapper, Redis, JWT services, repositories
    Mosaic.Scraping        Source scrapers, robots.txt, throttling, scrape jobs
    Mosaic.Generation      Paper-generation algorithm, recurring jobs
    Mosaic.Contracts       Public DTOs
  tests/
    Mosaic.UnitTests
    Mosaic.IntegrationTests
```

## Layering rules
- `Domain` references nothing in the solution.
- `Application` references `Domain` only.
- `Infrastructure` references `Domain` + `Application`.
- `Api` references all of `Application`, `Infrastructure`, `Contracts`.
- `Scraping` and `Generation` reference `Application` + `Infrastructure` for shared abstractions; they do not reference `Api`.

## Middleware pipeline (order matters)
1. Exception handler → RFC 7807 ProblemDetails.
2. Correlation ID — read/create `X-Correlation-Id`, push into Serilog scope.
3. Serilog request logging.
4. HTTPS redirection (prod).
5. CORS (named policy, deny-by-default).
6. Rate limiter (per-IP anon, per-user authed, per-endpoint tiers).
7. Authentication (JWT bearer).
8. Authorization (role + policy).
9. Anonymous soft-gate (5-min reader window).
10. Endpoints / controllers.

## Configuration
- `appsettings.json` (common), `appsettings.Development.json`, `appsettings.Production.json`.
- All option classes validated at startup via `IValidateOptions<T>`.
- Secrets via User Secrets in dev, env vars / secret manager in prod.

## DI conventions
- Composition root: `Mosaic.Api/Program.cs`.
- Per-project `AddXxx()` extension methods (`AddApplication()`, `AddInfrastructure()`, `AddScraping()`, `AddGeneration()`).
- Scoped by default. Singletons only for stateless, thread-safe services.

## Cross-cutting building blocks
- MediatR pipeline behaviors: Validation, Logging, Caching (opt-in via `ICacheableQuery`), Transaction (commands).
- FluentValidation per request DTO.
- Hand-written mappers (static extension methods).
- Hangfire dashboard at `/jobs`, Admin-only.

## V1 vs V2
- V1: everything above.
- V2: OpenTelemetry exporter to chosen APM, admin DataTables-style audit UI.
