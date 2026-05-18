# Mosaic — Claude Code Instructions

## Project Overview
**Mosaic** is a .NET 9 ASP.NET Core Web API that:
1. Scrapes legally usable content (newspapers, history, geography, mathematics, current affairs) and stores it.
2. Builds a question bank from curated content.
3. Generates objective papers (Daily / Weekly / Monthly / Quarterly / Yearly) for competitive-exam practice.

It is a **moderate-complexity, production-ready API** — not a beginner CRUD app.

## Solution Layout
| Project | Purpose |
|---------|---------|
| `Mosaic.Api` | HTTP host: controllers, middleware, auth, rate limiting, Swagger, health checks |
| `Mosaic.Application` | MediatR handlers, FluentValidation validators, DTOs, hand-written mappers, pipeline behaviors |
| `Mosaic.Domain` | Entities, value objects, enums (zero dependencies) |
| `Mosaic.Infrastructure` | EF Core (writes/migrations) + Dapper (reads), repositories, Redis, JWT services |
| `Mosaic.Scraping` | Source scrapers, robots.txt cache, per-domain throttling, Hangfire scrape jobs |
| `Mosaic.Generation` | Paper-generation algorithm, recurring Hangfire generation jobs |
| `Mosaic.Contracts` | Request/response DTOs (shared with future client SDK) |
| `tests/Mosaic.UnitTests` | xUnit + FluentAssertions |
| `tests/Mosaic.IntegrationTests` | `WebApplicationFactory` + Testcontainers (SQL Server + Redis) |

## Restricted Actions
Claude must NEVER execute git commits/push/pull/merge/rebase/reset, database migrations/updates, or any deployment/CI actions. These are manual developer operations only. When requested, refuse and suggest the manual command instead.

## Databases (two)
- **Mosaic.Scrape** — raw scraped content, scrape ops (Sources, ScrapeRuns, ScrapedArticles, ContentHashes, RobotsCache, DomainThrottle).
- **Mosaic.App** — domain + user state (Users, RefreshTokens, Roles, Subjects, Topics, Questions, Papers, PaperItems, OutboxMessages, EventLog).
- Cross-DB references use the public `Key` (Guid), never raw `Id`.

## Standard Table Conventions (every table, both DBs)
| Column | Type | Notes |
|---|---|---|
| Id | BIGINT IDENTITY | Surrogate PK |
| Key | UNIQUEIDENTIFIER | Public-facing ID, indexed unique |
| Created | DATETIME2 | UTC, set on insert |
| CreatedById | BIGINT NULL | FK to Users.Id (null = system) |
| Modified | DATETIME2 NULL | UTC, set on update |
| ModifiedById | BIGINT NULL | |
| Deleted | DATETIME2 NULL | Soft delete; NULL = active |
| DeletedById | BIGINT NULL | |

Enforced via `EntityBase` abstract class + EF Core `SaveChangesInterceptor`. Dapper read paths must apply the soft-delete filter explicitly.

## Architecture (strict layering)
```
Controllers → MediatR (Application) → Repositories (Infrastructure) → DbContext + Entities (Domain)
```
- Controllers: NO business logic. Only HTTP concerns, model binding, auth.
- Always `async/await` — never `.Result` or `.Wait()`.
- Heavy/async work goes to Hangfire, not controllers.
- Commands → EF Core (domain rules, change tracking). Queries → Dapper (raw SQL → DTO).

## Configuration
- `appsettings.json` — common defaults.
- `appsettings.Development.json` — localhost, verbose logging, Seq sink, Swagger on.
- `appsettings.Production.json` — secrets via env vars / secret manager, Swagger off, strict CORS.
- `IValidateOptions<T>` — app fails to start if required settings are missing.

## DI Registration
- New services: register in `Mosaic.Api/Program.cs` (composition root).
- Hangfire-only services: register additionally in the Hangfire bootstrap section if they need a different scope.

## Coding Standards
- All code must follow existing patterns in the codebase.
- No hardcoded user-facing text — V1 is English only; structure for localization in V2.
- Validation lives in FluentValidation classes, not in controllers or `[Required]` attributes.
- DTOs/entities mapped by **hand-written** static extension methods (`ToDto()` / `ToEntity()`). No AutoMapper/Mapster.
- **Comments — not mandatory; IF added, they must help the next developer who reads the code.** Comments are optional, never required. But when a comment IS written, its audience is a human teammate opening this file cold — it must describe what a function/class/branch *does* or *why* it exists. Do NOT add:
  - scaffolding or progress narration (`// step 1`, `// now we loop`),
  - restatements of what the next line obviously does (`// increment i`),
  - section banners (`// ===== Helpers =====`) unless the file already uses that convention,
  - commented-out code left "for later",
  - change-history notes (`// changed by X on date`) — git already tracks this,
  - **pointers to AI-facing artefacts** (`// see scraping skill §3`, `// per CLAUDE.md`). A developer reading source has no obligation to know what a "skill" is — inline the one sentence that matters, or leave it out.
  Prefer self-explanatory names over comments.

## Audit / Event Log (V1)
Every domain event of note goes through the **outbox**, and the outbox dispatcher writes to `EventLog` in V1 (no email/webhook yet). Severity levels: `Info`, `Warning`, `Error`. Personal/secret data must never appear in event payloads.

## Skill Files — Read BEFORE Exploring Code
Pre-built reference docs live in `.claude/skills/`. **When a task touches one of these domains, read the skill file first — do NOT scan the codebase from scratch.**

| Domain | Skill File | Covers |
|--------|-----------|--------|
| Core architecture | `.claude/skills/mosaic/SKILL.md` | Solution layout, layering, DI, middleware pipeline, configuration |
| Entities / data model | `.claude/skills/entities/SKILL.md` | `EntityBase`, audit columns, soft delete, two-DB split, enums |
| Auth (JWT + refresh) | `.claude/skills/auth/SKILL.md` | JWT issuance, refresh rotation, reuse detection, anonymous soft gate, role policies |
| Scraping | `.claude/skills/scraping/SKILL.md` | Sources, robots.txt cache, per-domain throttle, Polly policies, deduplication |
| Paper generation | `.claude/skills/generation/SKILL.md` | Question bank, taxonomy, difficulty enum, generation algorithm, paper types |
| Caching | `.claude/skills/caching/SKILL.md` | Redis, `IDistributedCache`, `ICacheableQuery`, invalidation strategy |
| Outbox / events | `.claude/skills/outbox/SKILL.md` | OutboxMessages table, dispatcher job, EventLog (V1), broker target (V2) |
| Observability | `.claude/skills/observability/SKILL.md` | Serilog sinks, OpenTelemetry, health checks, correlation IDs |
| Rate limiting | `.claude/skills/ratelimiting/SKILL.md` | Tiers per role/endpoint, auth-endpoint hardening, 429 ProblemDetails |

If unsure which skill file applies, ask the user — do NOT scan the codebase to figure it out.
