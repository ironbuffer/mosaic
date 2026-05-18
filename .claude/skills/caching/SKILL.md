# Skill: Caching — Redis

## Feature
Distributed read caching for hot endpoints and ancillary stores (idempotency keys, robots.txt, rate-limit state).

## What it is
Redis is wired via `IDistributedCache` (StackExchange.Redis under the hood). Application-level caching is opt-in: a query marks itself `ICacheableQuery` and the MediatR `CachingBehavior` serializes the response into Redis with a per-query TTL. Cache invalidation happens through the outbox when relevant entities change.

## What is cached in V1
| Item | Key shape | TTL |
|---|---|---|
| Paper list per (type, subject, page) | `papers:list:{type}:{subject}:{cursor}` | 60s |
| Paper by key | `papers:item:{key}` | 10 min |
| Article list per (subject, page) | `articles:list:{subject}:{cursor}` | 60s |
| Article by key | `articles:item:{key}` | 10 min |
| Subject/topic taxonomy | `taxonomy:v1` | 1h |
| robots.txt per host | `robots:{host}` | 24h |
| Idempotency response | `idem:{userId}:{endpoint}:{key}` | 24h |

## Opt-in pattern
- A query implementing `ICacheableQuery` exposes `CacheKey` and `Ttl` properties.
- `CachingBehavior` (MediatR pipeline) wraps the handler: check Redis → return cached, else execute → store.
- Commands never use this behavior.

## Invalidation
- On `PaperPublished` event (from outbox), delete `papers:list:*` keys for the affected type/subject and the specific `papers:item:{key}`.
- On `QuestionUpdated`, delete the affected `papers:item:{key}` entries that include it (tracked via a small reverse index — `paper:byQuestion:{questionKey}`).
- Taxonomy invalidated on any Subject/Topic write.
- Use Redis sets or tag-style keys for fan-out deletes; pattern delete is acceptable for low-cardinality lists.

## Conventions
- Serialization: `System.Text.Json` with shared `JsonSerializerOptions`.
- Keys are lowercase, colon-separated, prefixed by namespace (`papers:`, `articles:`, `taxonomy:`, `idem:`, `robots:`).
- TTLs live in configuration (`Cache:Ttl:*`), validated at startup.
- Never cache user-specific data under a non-user-scoped key.

## V1 vs V2
- V1: read caching + idempotency + robots cache.
- V2: cached leaderboards (longer TTL with background refresh), cached user analytics, second-level cache for taxonomy lookups in handlers.
