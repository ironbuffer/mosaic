# Mosaic — Content Aggregation & Assessment Platform
## V1 / V2 Plan

**Stack:** ASP.NET Core 9 Web API · SQL Server · Dapper + EF Core 9 · Redis · Hangfire · Serilog · MediatR · FluentValidation
**Document date:** 2026-05-18

---

## Locked Assumptions (correct if wrong)

- **Project name:** Mosaic.
- **V1 user model:** Admin + anonymous reader (5-min soft gate) + registered user (email + password, **no email verification in V1**, profile editable later).
- **Subjects in scope:** Current Affairs, History, Geography, Mathematics — all four from V1.
- **Paper generation:** algorithmic from question bank; each question tagged with *Easy / Medium / Hard* enum.
- **Databases:** two — `Mosaic.Scrape` (scraping/raw content) and `Mosaic.App` (users, papers, questions).
- **Data access:** EF Core for writes/migrations, Dapper for read paths.
- **Mappers:** hand-written. No AutoMapper/Mapster.
- **Hosting:** free tier after V2 ships. Dev local, no cloud target locked yet.
- **Scraping legality:** only freely usable content; licensing deferred.

---

## Standard Table Conventions

Every persisted table (both DBs) must include these columns. Enforced by an `EntityBase` abstract class + EF Core `SaveChangesInterceptor`.

| Column | Type | Notes |
|---|---|---|
| Id | BIGINT IDENTITY | Surrogate PK |
| Key | UNIQUEIDENTIFIER | Public-facing ID, indexed unique, default NEWSEQUENTIALID() |
| Created | DATETIME2 | UTC, set on insert |
| CreatedById | BIGINT NULL | FK to Users.Id; null for system/scraper inserts |
| Modified | DATETIME2 NULL | UTC, set on update |
| ModifiedById | BIGINT NULL | FK to Users.Id |
| Deleted | DATETIME2 NULL | Soft delete; NULL = active |
| DeletedById | BIGINT NULL | FK to Users.Id |

Global EF query filter excludes `Deleted IS NOT NULL`. Dapper read paths must apply the same filter explicitly — consider a shared SQL helper.

---

## Configuration Files

- `appsettings.json` — common defaults (logging levels, feature flags, rate-limit defaults, JWT issuer/audience, Hangfire queue names).
- `appsettings.Development.json` — localhost connection strings, verbose logging, Seq sink enabled, Swagger on, relaxed CORS.
- `appsettings.Production.json` — production placeholders; real secrets injected via environment variables or secret manager. Swagger off, strict CORS, lower log levels.
- `IOptions<T>` with `IValidateOptions<T>`: app fails to start if any required setting is missing or invalid.

---

## Solution Layout

```
Mosaic.sln
  src/
    Mosaic.Api             HTTP host: controllers, middleware, auth, rate limit, Swagger, health
    Mosaic.Application     MediatR handlers, validators, DTOs, mapping, behaviors
    Mosaic.Domain          Entities, value objects, enums (no dependencies)
    Mosaic.Infrastructure  EF Core + Dapper, repositories, Redis, JWT services
    Mosaic.Scraping        Scrapers, robots.txt, per-domain throttling, Hangfire jobs
    Mosaic.Generation      Paper-generation algorithm (Daily/Weekly/Monthly/Quarterly/Yearly)
    Mosaic.Contracts       Request/response DTOs shared with future client SDK
  tests/
    Mosaic.UnitTests       Handler/validator/algorithm tests
    Mosaic.IntegrationTests  WebApplicationFactory + Testcontainers (SQL + Redis)
```

---

# V1 — In Scope

## 1. Authentication & Authorization

- JWT access token (short TTL, e.g. 15 min) + refresh token (long TTL, e.g. 14 days).
- **Refresh token rotation**: each use issues a new refresh token, invalidates the old.
- **Reuse detection**: a token family is tracked; if an already-used refresh token is presented, revoke the entire family (forces re-login on all devices).
- **Storage**: refresh tokens stored hashed (SHA-256) with metadata (UserId, FamilyId, Created, Expires, RevokedAt, ReplacedByHash, IpAddress, UserAgent).
- Roles: `Admin`, `User`. Policy-based authorization (`[Authorize(Policy="AdminOnly")]`), not just `[Authorize]`.
- Anonymous reader 5-minute soft gate: middleware checks an anonymous session cookie's first-seen timestamp; after 5 minutes returns 200 with a `requireRegistration: true` flag the client renders as a modal.
- Registration endpoint: email + password (min strength rules), creates user, returns JWT pair. Profile fields (name, etc.) optional, editable later.

## 2. Middleware Pipeline (order matters)

| # | Middleware | Purpose |
|---|---|---|
| 1 | Exception Handler | Catches unhandled, emits RFC 7807 ProblemDetails |
| 2 | Correlation Id | Read/create X-Correlation-Id, push to Serilog scope |
| 3 | Request Logging | Serilog request log enricher |
| 4 | HTTPS Redirection | Force HTTPS in prod |
| 5 | CORS | Named policy, deny by default |
| 6 | Rate Limiter | .NET built-in: per-IP anon, per-user authed, per-endpoint tiers |
| 7 | Authentication | JWT bearer |
| 8 | Authorization | Policies + roles |
| 9 | Anonymous Soft Gate | Custom: 5-min anonymous read window |
| 10 | Endpoint | Controllers / MediatR |

## 3. Application Layer

- **MediatR**: one handler per use case (`CreatePaperCommand`, `GetPaperByKeyQuery`, `RegisterUserCommand`, ...).
- **MediatR pipeline behaviors**: ValidationBehavior (FluentValidation), LoggingBehavior, CachingBehavior (Redis, opt-in via marker interface `ICacheableQuery`), TransactionBehavior (commands only).
- **CQRS-lite**: commands go through EF Core (domain rules, change tracking). Queries go through Dapper (raw SQL, projection straight to DTO).
- **FluentValidation**: one validator per request DTO.
- **Hand-written mappers**: static `ToDto()` / `ToEntity()` extension methods next to each DTO. No reflection-based mapper.

## 4. Data Layer (two databases)

| DB | Owns | Examples |
|---|---|---|
| Mosaic.Scrape | Raw scraped content + scraping ops | Sources, ScrapeRuns, ScrapedArticles, ContentHashes, RobotsCache, DomainThrottle |
| Mosaic.App | Domain entities and user state | Users, RefreshTokens, Roles, Subjects, Topics, Questions, Papers, PaperItems, OutboxMessages |

- EF Core has **two DbContexts**: `ScrapeDbContext` and `AppDbContext`. Each in its own assembly project for migrations.
- Migrations folder per context. Migrations run manually (not by Claude).
- Cross-DB references use the public `Key` (Guid), never raw `Id`. Example: a Question in `App` referencing a source article holds `SourceArticleKey` (Guid), not a hard FK.
- Dapper read code lives in `Infrastructure` with explicit SQL files or constants. Soft-delete filter applied at the helper level.

## 5. Scraping Subsystem

- `ISourceScraper` interface; one implementation per source (newspaper / subject site). Registered in DI, dispatched by a `ScrapeOrchestrator`.
- **Hangfire recurring jobs**: e.g. `scrape:current-affairs` every hour, `scrape:history` daily, etc. Configurable cron per source in DB.
- **robots.txt compliance**: fetch + cache `/robots.txt` per host (TTL e.g. 24h in Redis). Block disallowed paths; honor `Crawl-delay`.
- **Per-domain throttle**: `SemaphoreSlim` keyed by host, plus a minimum interval between requests. Polly policy: retry 2x on 5xx, exponential backoff on 429/503, circuit breaker per host (e.g. open 5 min after 5 consecutive failures).
- **Deduplication**: (1) SHA-256 of normalized content; (2) canonicalized URL hash; (3) hash of `title + first paragraph`. All three stored on each article; duplicate detection checks all three before insert. Near-duplicate (SimHash/embeddings) = V2.
- **ScrapeRun** table: every job run gets a row (Source, StartedAt, EndedAt, ItemsFetched, ItemsNew, ItemsDuplicate, Errors, Status). Operationally essential.
- **User-Agent**: custom identifying string with contact URL.

## 6. Question Bank & Paper Generation

- **Taxonomy**: Subject → Topic → Subtopic (hierarchical, seeded for the 4 subjects).
- **Question**: stem, four options, correct option index, explanation, `Difficulty` enum (Easy / Medium / Hard), TopicId, optional `SourceArticleKey`, marks (default 1), and standard audit columns.
- Questions are the reusable assets. Papers compose questions; deleting a paper does not delete questions.
- **Paper**: Type enum (Daily / Weekly / Monthly / Quarterly / Yearly), PublishedAt, SubjectId (or Mixed), TimeLimitMinutes (configurable), TotalMarks, NegativeMarking (configurable per paper, default 0.25), and a list of `PaperItem` rows.
- **Generation algorithm**: rule-based selector picks N questions per topic per difficulty band from the bank, honoring recency and a no-repeat window. Deterministic seed for reproducibility in tests.
- **Hangfire recurring jobs**: `generate:daily-paper`, `generate:weekly-paper`, etc. Each writes a paper and emits an outbox message.
- **Attempt tracking, scoring, leaderboards = V2.** V1 only generates and serves papers; answers are not submitted back yet.

## 7. Caching (Redis)

- Distributed cache via `IDistributedCache` + StackExchange.Redis.
- **What to cache in V1**: paper-list endpoints (short TTL e.g. 60s), individual paper-by-key (longer TTL e.g. 10 min), subject/topic taxonomy (long TTL e.g. 1h), robots.txt per host.
- **Cache invalidation**: when a new paper is published, the outbox handler invalidates the relevant list keys (pattern delete or tag-based).
- Opt-in per query via `ICacheableQuery` marker interface picked up by the `CachingBehavior`.

## 8. Outbox Pattern

- `OutboxMessages` table in `Mosaic.App`: Id, Key, Type (string), Payload (JSON), OccurredAt, ProcessedAt NULL, Attempts, LastError.
- Domain operations write their entity + outbox row in the **same EF transaction**.
- Hangfire job `outbox:dispatch` runs every 30s: pull unprocessed rows, dispatch via MediatR (in-process for V1), mark processed.
- **V1 dispatch action**: log to a new `EventLog` table (Type, Payload, HandledAt). *No* email/webhook send yet, per your direction.
- **V2**: outbox can publish to a real broker (RabbitMQ/Service Bus) or trigger emails.

## 9. Rate Limiting

- .NET 9 built-in `AddRateLimiter`.
- **Anonymous**: per-IP fixed window, e.g. 30 req / minute on public read endpoints.
- **Authenticated**: per-user sliding window, e.g. 120 req / minute.
- **Admin write endpoints**: stricter token bucket, e.g. 10 req / minute per user.
- **Auth endpoints** (`/auth/login`, `/auth/register`, `/auth/refresh`): strict per-IP, e.g. 5 attempts / 5 minutes, with lockout on excess.
- 429 response returns RFC 7807 ProblemDetails with `Retry-After` header.

## 10. Observability

- **Serilog**: console + rolling file + Seq (dev) sinks. Enrichers: CorrelationId, UserId, MachineName, Environment.
- **OpenTelemetry**: traces (ASP.NET, HttpClient, EF Core, Redis, Hangfire) and metrics (request duration, rate-limit rejections, scrape success rate). Exporter: OTLP → Jaeger or Aspire Dashboard locally. Production exporter chosen at hosting time.
- **Health checks**: `/health/live` (process alive), `/health/ready` (SQL Scrape + SQL App + Redis + Hangfire). UI dashboard via AspNetCore.HealthChecks.UI optional.
- **Hangfire dashboard** at `/jobs`, restricted to Admin role.

## 11. Cross-cutting V1 Additions

- **Global exception middleware** → RFC 7807 ProblemDetails. No stack traces in prod.
- **Idempotency-Key header** on write endpoints: response cached in Redis for 24h keyed by (user, key, endpoint).
- **Pagination**: cursor-based for feed/article endpoints (`?cursor=...&limit=...`); offset-based for admin lists.
- **API versioning**: `Asp.Versioning.Http`, URL segment (`/api/v1/...`).
- **Swagger / OpenAPI** with JWT bearer wired in. Dev only.
- **Database seeding**: subjects/topics taxonomy and a default admin user (password from configuration / secret).
- **Request size limit + timeouts**: explicit in Kestrel options.
- **Feature flags**: simple `Features` table, cached in Redis.
- **Testing**: xUnit + FluentAssertions; integration tests use `WebApplicationFactory` + Testcontainers (SQL Server, Redis).

---

# V2 — In Scope

## Auth & Users

- **Email verification flow**: send confirmation email on register, gate certain features until verified.
- **Password reset**: token-based email flow.
- **Device / session tracking**: list active refresh-token families per user, "Sign out everywhere" action revokes all families.
- Optional: social login (Google) if hosting supports it.

## Assessment Features

- **Attempt tracking**: user submits answers; backend scores with configurable negative marking (default 0.25, user/admin can override on the paper).
- **Score history** per user, per subject, per paper type.
- **Leaderboards**: per paper, per period; cached in Redis with TTL.
- **Analytics**: per-topic strength/weakness for a user; per-question difficulty estimation from real attempt data.
- **Bookmarks / wrong-answer review**.

## Content & Scraping

- **Near-duplicate detection**: SimHash or MinHash over normalized content; later, embedding similarity.
- **Search**: SQL Server Full-Text Search first; migrate to Meilisearch or Elasticsearch when corpus grows.
- **Content moderation queue** if scope expands to user-submitted content.
- **Source licensing workflow**: structured terms per Source, attribution rendering on the API response.
- **Localization**: Hindi added alongside English; resource-based string store.
- **Content versioning**: when an upstream article is updated, keep prior version.

## Platform & Ops

- **Audit Log with DataTable UI**: every notable system event written to a dedicated audit table, browsable/filterable via a server-side DataTables-style admin endpoint.
- **Notifications**: outbox dispatcher publishes to email (and optionally push). "New daily paper available" notifications.
- **Read scaling**: introduce read replica or denormalized read tables if measured contention warrants.
- **GDPR-style data export / delete** for users.
- **Admin panel UI** (separate front-end) on top of the V1/V2 admin API endpoints.
- **Entitlements / plans**: free vs paid tiers, quota tracked per user.
- **Production OpenTelemetry exporter** wired to chosen APM (App Insights / Grafana Cloud).

---

# V1 Endpoint Surface (sketch)

| Method | Route | Auth | Notes |
|---|---|---|---|
| POST | /api/v1/auth/register | anon | email + password, returns JWT pair |
| POST | /api/v1/auth/login | anon | returns JWT pair |
| POST | /api/v1/auth/refresh | anon | rotates refresh token, reuse detection |
| POST | /api/v1/auth/logout | user | revokes current refresh family |
| GET | /api/v1/me | user | profile |
| PATCH | /api/v1/me | user | update profile |
| GET | /api/v1/subjects | anon* | taxonomy (cached) |
| GET | /api/v1/articles | anon* | cursor-paged feed; filter by subject/topic |
| GET | /api/v1/articles/{key} | anon* | single article |
| GET | /api/v1/papers | anon* | filter: type=Daily\|Weekly\|... & subject |
| GET | /api/v1/papers/{key} | anon* | paper + question list (no answers) |
| POST | /api/v1/admin/sources | admin | create scrape source |
| POST | /api/v1/admin/sources/{id}/run | admin | enqueue immediate scrape |
| GET | /api/v1/admin/scrape-runs | admin | history with status/errors |
| POST | /api/v1/admin/questions | admin | create/import question |
| POST | /api/v1/admin/papers/generate | admin | trigger generation manually |
| GET | /health/live | anon | process alive |
| GET | /health/ready | anon | deps reachable |
| GET | /jobs | admin | Hangfire dashboard |

*anon\* = anonymous allowed within 5-minute soft gate; after that, register modal.*

---

# Open Questions / Risks

- **Source list**: which specific sites are we scraping in V1? Need a concrete list to write the first `ISourceScraper` implementations and verify robots.txt.
- **Anonymous 5-minute gate identity**: which signal — cookie, IP+UA fingerprint, or both? Cookies can be cleared; IP-only false-positives behind NAT. Recommend cookie + IP+UA hash as fallback.
- **Question generation source**: are V1 questions admin-authored, imported from a static seed file, or auto-extracted from scraped articles? Auto-extraction is a significant NLP/LLM subsystem — recommend admin-authored + seed file for V1.
- **Hosting target**: still TBD. Affects Hangfire dashboard hardening, secret store, and OpenTelemetry exporter. Decide before deployment, not before code.
- **Paper publication cadence vs time zone**: "daily paper" in IST? Default UTC with a configured display TZ.
- **Image / media handling** for scraped articles — store URL only, or proxy/cache? Recommend URL only in V1.

---

# V1 Build Checklist (high level, sequenced)

1. Create solution + project skeleton (8 projects).
2. Add `EntityBase`, audit interceptor, soft-delete query filter.
3. Create `AppDbContext` and `ScrapeDbContext` + initial migrations.
4. Wire Serilog (console + file + Seq).
5. Add MediatR + FluentValidation + pipeline behaviors.
6. Add JWT auth + refresh-token rotation + reuse detection + role policies.
7. Implement registration / login / refresh / logout / me endpoints.
8. Add global exception middleware + ProblemDetails.
9. Add correlation-id middleware.
10. Add CORS, rate limiter, request size/timeout.
11. Add anonymous soft-gate middleware.
12. Add Redis distributed cache + caching behavior.
13. Add API versioning + Swagger with JWT.
14. Add health checks (`/health/live`, `/health/ready`).
15. Add OpenTelemetry traces + metrics, OTLP exporter.
16. Add Hangfire + storage + dashboard with admin auth.
17. Implement Source / ScrapeRun entities + orchestrator + first scraper.
18. Add robots.txt cache + per-domain throttle + Polly policies.
19. Add deduplication (SHA-256 content, canonical URL, title+lede).
20. Seed Subjects / Topics taxonomy + admin user.
21. Implement Question entity + admin endpoints.
22. Implement Paper entity + generation algorithm + recurring Hangfire jobs.
23. Add outbox table + dispatch job (logs to `EventLog`).
24. Add idempotency-key middleware for writes.
25. Add public read endpoints (articles, papers).
26. Add integration tests with Testcontainers.
27. Write README + run instructions.
