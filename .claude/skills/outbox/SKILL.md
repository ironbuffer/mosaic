# Skill: Outbox & Event Log

## Feature
Reliable, transactional publication of domain events without coupling the producing operation to an external system. In V1, dispatched events are written to a local `EventLog` table — no email or broker yet.

## What it is
Whenever a write operation needs to fan out (cache invalidation, future notifications, audit), it inserts an `OutboxMessages` row **in the same EF transaction** as the entity change. A Hangfire recurring job (`outbox:dispatch`) drains the outbox via MediatR and marks rows processed. The default V1 handler logs each event into `EventLog`.

## Tables (Mosaic.App)
**OutboxMessages**
| Column | Notes |
|---|---|
| Id, Key | std |
| Type | e.g. `PaperPublished`, `ArticleScraped`, `UserRegistered` |
| Payload | JSON (System.Text.Json) |
| OccurredAt | UTC |
| ProcessedAt | NULL until dispatched |
| Attempts | retry counter |
| LastError | last failure message (truncated) |
| + standard audit |

**EventLog**
| Column | Notes |
|---|---|
| Id, Key | std |
| Type | event type |
| Severity | `Info | Warning | Error` |
| Payload | JSON (sanitized — no PII, no secrets) |
| HandledAt | UTC |
| + standard audit |

## Dispatcher
- Hangfire recurring job, every 30 s.
- Pulls a batch of unprocessed rows (`ProcessedAt IS NULL` ordered by `OccurredAt`), capped to e.g. 100.
- For each row: deserialize, send via MediatR (`IEventHandler<TEvent>`), set `ProcessedAt` on success.
- On failure: increment `Attempts`, store `LastError`. Backoff = bounded; after N attempts (e.g. 10), promote to a poison queue (Severity = `Error` row in EventLog + leave outbox row marked failed).

## Standard handler chain (V1)
1. `EventLogHandler` — always runs, writes to `EventLog`.
2. `CacheInvalidationHandler` — invalidates Redis keys for events like `PaperPublished`, `QuestionUpdated`.

Add more handlers without touching the producer.

## Conventions
- Producers create `OutboxMessage` rows; they do **not** call MediatR.Publish in-line.
- Payloads must be human-debuggable and **must never contain** raw IDs that don't round-trip via `Key`, tokens, password hashes, JWTs, or session cookies.
- New event types: add the C# event record to `Mosaic.Application/Events`, plus a handler if any side effect is needed.

## V1 vs V2
- V1: dispatch into `EventLog` + cache invalidation.
- V2: dispatch additionally to email (notifications), optional message broker (RabbitMQ / Azure Service Bus), and audit DataTables UI consumes `EventLog`.
