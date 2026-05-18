# Mosaic — Project Skeletons Reference

A single page covering every project in the solution. For each:
**Why** it exists · **Includes** · **Does NOT include** · **Common mistakes / misunderstandings**.

Read this before adding a new file. If you can't decide which project a file belongs in, the "Does NOT include" rows usually answer it.

---

## 1. Mosaic.Domain

### Why
The pure business model. The shape of the system independent of any technology. If you deleted every other project, `Domain` should still compile.

### Includes
- Entities (`User`, `Paper`, `Question`, `Source`, `ScrapedArticle`, ...).
- `EntityBase` abstract class with the 8 standard audit columns (Id, Key, Created, CreatedById, Modified, ModifiedById, Deleted, DeletedById).
- Enums (`Difficulty`, `PaperType`, `Role`, `ScrapeRunStatus`, `EventSeverity`).
- Value objects (`EmailAddress`, `PasswordHash`, `Cursor`).
- Domain exceptions (`DomainException`, `NotFoundException`).
- Constants tied to business rules (e.g. `MaxQuestionsPerPaper`).

### Does NOT include
- EF Core attributes, `[Table]`, `[Column]`, fluent configurations.
- `DbContext` or anything referencing `Microsoft.EntityFrameworkCore`.
- DTOs (request/response types).
- MediatR requests/handlers, FluentValidation validators.
- HTTP, controllers, Swagger annotations.
- Repository or service interfaces (those belong in `Application`).
- Any `using` from a NuGet package other than the .NET BCL.

### Common mistakes
- **Putting `[Required]` / `[MaxLength]` data annotations on entities.** They drag a System.ComponentModel dependency into the model and conflate persistence/validation concerns with the domain. Use EF fluent config in `Infrastructure` and FluentValidation in `Application`.
- **Letting an entity hold a service reference** (`User.SendEmail()`). Entities are state + behavior over their own state — not orchestrators.
- **Putting DTOs here "because they're shared".** DTOs are wire format and belong in `Contracts`; if shared between handlers, they belong in `Application`.
- **Adding a `[JsonPropertyName]` attribute.** That's a serialization concern, not a domain concern.
- **Confusing entity equality.** Two entities with the same `Id` are equal *if persisted*; transient entities (Id=0) are equal only by reference. Don't override `Equals` casually.
- **Mutating `Key`.** `Key` is set once on insert and never changes. The compiler doesn't enforce this — discipline does.

---

## 2. Mosaic.Contracts

### Why
The wire format. What clients see when they call the API. Stable and intended to be packaged as a future client SDK without dragging EF Core or domain logic along.

### Includes
- Request DTOs (`RegisterUserRequest`, `LoginRequest`, `CreatePaperRequest`, `PaperFilter`).
- Response DTOs (`PaperResponse`, `ArticleResponse`, `MeResponse`).
- Pagination envelopes (`CursorPage<T>`, `OffsetPage<T>`).
- Re-declared enums (`DifficultyContract`, `PaperTypeContract`) — kept independent of `Domain`.
- Common API constants (header names, claim names) that a client needs.

### Does NOT include
- Domain entities. Never reference `Mosaic.Domain` from here.
- Validators. Validation belongs in `Application`.
- Mappers between DTO and entity. Those live in `Application` (where both sides are visible).
- EF Core, Dapper, MediatR, FluentValidation, ASP.NET types.
- Business logic of any kind.

### Common mistakes
- **Letting a DTO carry an entity field by accident** (`public User User { get; set; }`). The compiler allows it until you try to ship the SDK and pull EF Core in by accident.
- **Skipping the duplication and "just exposing the entity".** It works until V2 adds a column you don't want on the wire — and now you have a breaking API change for a domain refactor.
- **Putting validation attributes here** (`[EmailAddress]`, `[Required]`). The DTO is dumb data. Validation runs in `Application` via FluentValidation. Attributes also tie the SDK to System.ComponentModel.DataAnnotations.
- **Versioning by mutation.** When V2 needs a different shape, add `PaperResponseV2` alongside; don't change V1 in place.
- **Returning `int` for an Id.** Public IDs are the `Key` (Guid). Never expose the internal `Id` BIGINT.

---

## 3. Mosaic.Application

### Why
The use cases. One handler per business operation. The actual rules of the system live here, expressed in terms of `Domain` and orchestrated through interfaces that `Infrastructure` implements.

### Includes
- MediatR requests + handlers (one file per use case is typical).
- FluentValidation validators (one per request DTO).
- Pipeline behaviors (`ValidationBehavior`, `LoggingBehavior`, `CachingBehavior`, `TransactionBehavior`).
- Hand-written mappers (static extension methods: `Paper.ToResponse()`, `RegisterUserRequest.ToCommand()`).
- Interfaces for infrastructure-side services (`IPasswordHasher`, `IJwtTokenService`, `ICacheService`, `IPaperRepository`, `IDateTimeProvider`, `ICurrentUser`).
- Domain events as records (`PaperPublishedEvent`, `UserRegisteredEvent`).
- Marker interfaces like `ICacheableQuery`.
- `IServiceCollection AddApplication()` extension method.

### Does NOT include
- EF Core / Dapper / Redis client code. Only the interfaces — implementations live in `Infrastructure`.
- HTTP types (`HttpContext`, `IActionResult`, controllers).
- Direct calls to third-party SDKs.
- `DateTime.UtcNow` — inject `IDateTimeProvider` so handlers are testable.
- `Console.WriteLine` or other ad-hoc logging — use `ILogger<T>`.

### Common mistakes
- **Calling `DateTime.UtcNow` inside a handler.** Untestable. Always go through `IDateTimeProvider`.
- **Writing a handler that takes a `DbContext` directly.** That couples a use case to EF Core. Use repository interfaces declared here, implemented in `Infrastructure`.
- **Putting "if Admin then else" logic in handlers when policies exist.** Authorization should be expressed as `[Authorize(Policy = "AdminOnly")]` on the endpoint; the handler trusts that an unauthorized caller never arrives.
- **One mega-handler that does five things.** Each use case = one handler. Split.
- **Forgetting that pipeline behaviors are configured in order.** Validation must run BEFORE the transaction behavior; logging usually outermost. Get the order wrong and a failed validation can roll back nothing because nothing was opened.
- **Sharing mutable state between handlers** (static collections). Handlers are stateless; persistence is the only memory.

---

## 4. Mosaic.Infrastructure

### Why
The technology layer. Everything that talks to the world outside the process: SQL Server (EF + Dapper), Redis, JWT signing keys, HTTP clients, robots.txt cache.

### Includes
- `AppDbContext` and `ScrapeDbContext`.
- EF Core entity configurations (`IEntityTypeConfiguration<T>`) per entity.
- Migrations folders (one per `DbContext`).
- `SaveChangesInterceptor` that stamps audit columns on insert/update.
- Repository classes implementing `Application` interfaces.
- Dapper read services (`PaperReadService`, `ArticleReadService`).
- Redis cache adapter (`RedisCacheService : ICacheService`).
- JWT issuer and validator (`JwtTokenService : IJwtTokenService`).
- Password hasher (`Pbkdf2PasswordHasher : IPasswordHasher`).
- Robots.txt fetcher + cache, per-domain throttle helper.
- `HttpClient` factories with Polly policies.
- `IServiceCollection AddInfrastructure(this IServiceCollection, IConfiguration)` extension.

### Does NOT include
- Business decisions ("if user has 3 failed logins then lock"). That's a use case → `Application`.
- HTTP controllers, ASP.NET pipeline middleware (those are in `Api`).
- Knowledge of MediatR pipelines (it can publish events but doesn't define them).
- References to `Mosaic.Api` or `Mosaic.Scraping` or `Mosaic.Generation`. Infrastructure is a leaf — it depends only on `Domain` and `Application`.

### Common mistakes
- **Letting a repository return an `IQueryable<T>`.** That leaks EF Core into the caller and creates "what query actually ran?" mysteries far from the source. Repositories return materialized lists or paginated DTOs. Keep `IQueryable` confined to the repository class itself.
- **Writing a repository method per query** (`GetUsersOrderedByLastLoginAndCreatedAfterAndInRoleAdmin(...)`). Either expose a small set of intent-revealing methods, or use a specification/criteria object. Avoid both extremes.
- **Hard-coding connection strings or secrets.** Read them via `IOptions<DbOptions>` validated at startup.
- **Forgetting the soft-delete filter in Dapper code.** EF applies it globally; Dapper does not. Every Dapper query must add `AND Deleted IS NULL` (or use a shared SQL helper).
- **Running long-running work inside a request thread.** Push it to Hangfire (which is wired here). Synchronous EF + HTTP + Redis in one request times out under load.
- **Calling `.Result` or `.Wait()` on an async task.** Deadlocks in ASP.NET, hides exceptions in `AggregateException`. Always `await`.
- **Putting JWT signing keys in `appsettings.json` committed to git.** Use User Secrets in dev, env vars / secret store in prod.

---

## 5. Mosaic.Scraping

### Why
Pulling content from external sources without violating crawl etiquette, without producing duplicates, and without coupling user-facing endpoints to bursty failure-prone work.

### Includes
- `ISourceScraper` interface and one implementation per source (`HinduCurrentAffairsScraper`, ...).
- `ScrapeOrchestrator` — drives a run, opens/closes a `ScrapeRuns` row, applies robots + throttle + dedup.
- HTML parsing using AngleSharp.
- Hangfire recurring job registration (`AddScrapingJobs()` extension).
- Source-specific URL builders and pagination logic.
- Article normalization (whitespace, encoding, canonicalization).
- Dedup hash computers (content SHA-256, canonical URL hash, title+lede hash).

### Does NOT include
- The robots.txt cache or the per-domain throttle primitives themselves — those are reusable and live in `Infrastructure`. Scraping *uses* them.
- Direct writes to `Mosaic.App`. Promoting a `ScrapedArticle` to a `Question` is an admin action in `Application`, not a scraper concern.
- User-facing controllers.
- Paper generation logic.

### Common mistakes
- **Building HTML scrapers with regex.** Use AngleSharp or HtmlAgilityPack. Sites break regex parsers within months.
- **Skipping robots.txt because "we're just one project".** Get banned once and you'll wish you hadn't.
- **Hammering one host in parallel.** Per-host throttle is non-negotiable. `Parallel.ForEachAsync` over URLs without a per-host gate = IP ban.
- **Trusting upstream HTTP status codes.** Sites serve 200 with an empty body, 200 with a "you've been rate-limited" HTML page, etc. Validate the parsed result, not just the status.
- **Logging the entire article body.** Log title + URL + outcome. Bodies bloat log storage and may include PII.
- **Doing dedup with `string.Equals` on full HTML.** Different ads → different HTML → false negatives. Normalize first (strip whitespace, lowercase, remove punctuation), then hash.
- **Catching `Exception` and swallowing.** A scrape run with 100 silent failures looks identical to a healthy run. Fail loud, increment the run's error counter, surface it on the dashboard.

---

## 6. Mosaic.Generation

### Why
Building objective papers from the question bank on a schedule (Daily/Weekly/Monthly/Quarterly/Yearly). Isolated so the algorithm is the easiest thing in the system to unit-test.

### Includes
- `IPaperGenerator` interface and the rule-based default implementation.
- `PaperBuilder` — assembles a `Paper` + ordered `PaperItem` rows from the generator's output.
- `GenerationOptions` config (difficulty distribution per paper type, no-repeat window, default time limit per type, default negative-marking value).
- Deterministic seeded RNG abstraction (`ISelectionRandom`).
- Hangfire recurring job registration (`AddGenerationJobs()` extension).

### Does NOT include
- Scraping. Generation reads questions; it doesn't create them.
- Question authoring/import endpoints (those are admin handlers in `Application`).
- Scoring or attempt tracking — that's V2 and lives in a future `Mosaic.Assessment` (or in `Application` as new handlers).
- HTTP controllers.

### Common mistakes
- **Using `Random.Shared` directly.** Tests must be deterministic. Inject `ISelectionRandom` (seeded by `PaperType + PublishedAt + SubjectId`).
- **Silently producing a partial paper when the bank can't satisfy the distribution.** Worse than failing. Refuse to generate, log a Warning, emit an outbox event so an admin notices.
- **Coupling generation to a specific DB context.** Take `IQuestionBankReader` (declared in `Application`) so the algorithm can be tested with an in-memory list.
- **Confusing "no-repeat window" with "global uniqueness".** A question can recur — just not within the last N papers of the same type. State that policy in `GenerationOptions`, don't bake it into the algorithm.
- **Storing the algorithm's intermediate state in static fields.** Concurrent Hangfire workers will tread on each other. Generators must be stateless per call.
- **Writing one giant `GeneratePaper()` method.** Split into small steps: select-questions → balance-difficulty → order → build-paper. Each step is independently testable.

---

## 7. Mosaic.Api

### Why
The HTTP host. The thin layer that translates HTTP requests into MediatR calls, applies cross-cutting middleware, and returns responses. Also the composition root that wires every other project into the DI container.

### Includes
- `Program.cs` (composition root).
- Controllers (thin — they call `mediator.Send(...)` and map results).
- Middleware (exception handler, correlation ID, anonymous soft gate, idempotency).
- Authentication & authorization configuration (JWT bearer, policies).
- Rate-limiter policies.
- Swagger / OpenAPI setup with JWT integration.
- Health-check endpoint mappings (`/health/live`, `/health/ready`).
- Hangfire dashboard mount (`/jobs`) with admin authorization.
- API versioning (`Asp.Versioning.Http`) setup.
- `appsettings.json`, `appsettings.Development.json`, `appsettings.Production.json`.

### Does NOT include
- Business logic. Controllers contain zero `if` statements about domain rules. They model-bind, send via MediatR, map the result, return.
- Direct DbContext usage. Controllers don't touch EF Core.
- Direct external-service calls. Use injected interfaces.
- Inline SQL.

### Common mistakes
- **Fat controllers.** A controller method longer than 10 lines is suspicious. Push logic into a handler.
- **Returning entities from a controller.** Always return a DTO from `Contracts`. Entities have audit columns, relationships, and lazy-loaded fields that don't belong on the wire.
- **Forgetting middleware order.** Order matters: exception handler outermost, auth before authorization, rate limit before auth (so unauthenticated floods don't reach JWT verification).
- **Letting exceptions bubble unhandled.** The global exception middleware converts them to RFC 7807 ProblemDetails. Don't swallow in controllers.
- **Mixing `[ApiController]` automatic ModelState 400s with FluentValidation 400s.** Pick one path: disable the automatic 400 and route everything through FluentValidation + your global handler.
- **Adding `services.AddXxx()` calls scattered across multiple files.** Each project exposes one `AddProjectName()` extension; `Program.cs` calls them in order. Discoverable, testable.
- **Reading configuration via `IConfiguration` in controllers.** Bind to a strongly-typed options class via `IOptions<T>`, validated at startup.
- **Logging the JWT or refresh token.** Ever.

---

## 8. tests/Mosaic.UnitTests

### Why
Fast, in-process tests for handlers, validators, mappers, and the generation algorithm. No SQL Server, no Redis, no HTTP. A full run should be seconds.

### Includes
- Tests of `Application` handlers using fakes / NSubstitute for the infrastructure interfaces.
- Tests of FluentValidation validators.
- Tests of mapping extensions.
- Tests of the generation algorithm with a stub question bank.
- Tests of domain logic and value objects.
- `TestBase` and helper factories for building entities.

### Does NOT include
- Real database access.
- Real Redis or HTTP calls.
- `WebApplicationFactory` (that's integration).
- Long-running tests (>500ms is a smell).

### Common mistakes
- **Mocking the thing under test.** Mock its collaborators, not the SUT.
- **Mocking concrete classes instead of interfaces.** Use NSubstitute on `IPaperRepository`, not on `PaperRepository`.
- **Asserting on log messages.** Logs are not behavior. Assert on returned values, side effects on fakes, or thrown exceptions.
- **Shared test fixtures with mutable state.** Each test starts from a known clean state. xUnit creates a new class instance per test — leverage that.
- **Testing private methods.** If a private method needs its own test, it probably wants to be a public method on a new class.
- **`Thread.Sleep` in async tests.** Use `Task.Delay` and `await`, or better, control time via an injected `IDateTimeProvider`.

---

## 9. tests/Mosaic.IntegrationTests

### Why
End-to-end tests through the HTTP layer with real SQL Server and Redis (via Testcontainers). These catch wiring problems unit tests can't: middleware order, auth pipeline, EF mapping, migrations, rate-limit policies.

### Includes
- `WebApplicationFactory<Program>`-based test fixtures.
- Testcontainers for SQL Server (App + Scrape) and Redis. Spun up per fixture, torn down at end.
- A small set of high-value scenarios: register/login/refresh happy paths, refresh-token reuse detection, anonymous soft gate, rate-limit 429, a paper-list query, an admin write requiring policy.
- Helpers to seed test data, authenticate as roles, and reset DB state between tests.

### Does NOT include
- Tests that duplicate unit-test territory (validator edge cases, mapper outputs). Keep this suite small and meaningful.
- External-network calls.
- Real scraping against live sites.

### Common mistakes
- **Reusing one DB across tests with no reset.** Test order dependence creeps in. Reset (truncate or recreate DB) between tests, or use a transaction-per-test pattern.
- **Hardcoding container ports.** Testcontainers assigns dynamic ports — read them from the container handle.
- **Slow Testcontainers startup on every test.** Use a class fixture or collection fixture so containers start once per test class/run.
- **Asserting only on status codes.** A 200 with the wrong body is a bug. Assert on response shape too.
- **Skipping integration tests in CI "because they're slow".** Then they break silently. Run them in CI; tag locally with a `[Trait("Category", "Integration")]` so devs can filter.
- **Writing them with production secrets.** Tests use test-only configuration loaded from `appsettings.Testing.json` or environment overrides.

---

## Cross-cutting reminders (apply everywhere)

- **Async all the way.** No `.Result`, no `.Wait()`, no `async void` (except event handlers).
- **`CancellationToken` flows through.** Every handler takes one, every external call honors it.
- **Public IDs are `Key` (Guid).** The integer `Id` never leaves `Infrastructure`.
- **Soft delete.** EF global filter is automatic; Dapper queries must add `AND Deleted IS NULL`.
- **Audit columns are set by an interceptor, not by callers.** Don't set `Created = DateTime.UtcNow` in a handler.
- **One `AddXxx()` per project** for DI. `Program.cs` reads like a table of contents.
- **Don't put a file in a project you can't justify.** If you're unsure, this document's "Does NOT include" sections are the tiebreaker.
