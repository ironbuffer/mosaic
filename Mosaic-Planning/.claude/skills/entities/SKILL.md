# Skill: Entities — Data Model

## Feature
Shared base classes, audit columns, soft-delete semantics, two-database split, and the canonical entity catalogue.

## What it is
All persisted types in Mosaic inherit from `EntityBase`, which enforces the standard column set on every table. Soft delete is global. The model lives in `Mosaic.Domain`; EF Core mapping in `Mosaic.Infrastructure`. There are two DbContexts (one per database).

## Base class
```
abstract class EntityBase {
    long      Id            // PK identity
    Guid      Key           // public-facing id, unique index
    DateTime  Created       // UTC
    long?     CreatedById
    DateTime? Modified
    long?     ModifiedById
    DateTime? Deleted       // soft delete; NULL = active
    long?     DeletedById
}
```
Enforced via a `SaveChangesInterceptor` that stamps audit columns on insert/update. Global EF query filter excludes `Deleted IS NOT NULL`. Dapper reads must apply the same filter explicitly.

## Two databases
- **Mosaic.Scrape** — raw scraping data.
  - `Sources`, `ScrapeRuns`, `ScrapedArticles`, `ContentHashes`, `RobotsCache`, `DomainThrottle`.
- **Mosaic.App** — application and user state.
  - `Users`, `Roles`, `UserRoles`, `RefreshTokens`, `Subjects`, `Topics`, `Questions`, `QuestionOptions`, `Papers`, `PaperItems`, `OutboxMessages`, `EventLog`, `Features`, `IdempotencyKeys`.

Cross-DB linkage uses the public `Key` (Guid). For example, `Questions.SourceArticleKey` references a `ScrapedArticles.Key` — no hard FK across DBs.

## Enums
- `Difficulty` — `Easy`, `Medium`, `Hard`.
- `PaperType` — `Daily`, `Weekly`, `Monthly`, `Quarterly`, `Yearly`.
- `Role` — `Admin`, `User`.
- `ScrapeRunStatus` — `Running`, `Succeeded`, `Failed`, `PartialSuccess`.
- `EventSeverity` — `Info`, `Warning`, `Error`.

## Conventions
- Public API exposes the `Key` (Guid), never the `Id`.
- Every new entity must derive from `EntityBase`.
- Migrations are added manually in VS by the developer (Claude does not run them).
- Per-DbContext migrations folders: `Mosaic.Infrastructure/Persistence/Scrape/Migrations` and `.../App/Migrations`.

## V1 vs V2
- V1: full schema above.
- V2 additions: `EmailVerificationTokens`, `PasswordResetTokens`, `Sessions` (device tracking), `Attempts`, `AttemptItems`, `LeaderboardSnapshots`, `Bookmarks`, `Notifications`, `AuditLog`.
