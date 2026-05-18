# Skill: Rate Limiting

## Feature
Per-actor, per-endpoint request throttling to protect the API from abuse, brute-force auth, and runaway scraping clients.

## What it is
.NET 9's built-in rate-limiting middleware (`AddRateLimiter`) wires policies by name. Each endpoint or endpoint group picks the policy it needs via `[EnableRateLimiting("name")]` or fluent endpoint config. Limits are per-IP for anonymous traffic and per-user for authenticated traffic; auth endpoints are hardened separately.

## Policies (V1 baseline — values configurable)
| Policy name | Target | Algorithm | Limit |
|---|---|---|---|
| `anon-public-read` | unauthenticated GETs on public reads | fixed window | 30 req / 1 min per IP |
| `user-public-read` | authenticated reads | sliding window | 120 req / 1 min per user |
| `user-write` | authenticated writes | token bucket | 30 req / 1 min per user |
| `admin-write` | admin write endpoints | token bucket | 60 req / 1 min per user |
| `auth-strict` | `/auth/register`, `/auth/login`, `/auth/refresh` | fixed window | 5 attempts / 5 min per IP |
| `idempotent-replay` | requests carrying an Idempotency-Key | bypass + Redis cache | n/a |

## 429 response
- RFC 7807 ProblemDetails body.
- `Retry-After` header set from the policy.
- Logged at `Warning` severity. Repeated 429s for the same IP/user emit an outbox event for visibility.

## Partition keys
- Anonymous policies partition by `RemoteIpAddress` (with X-Forwarded-For honored only behind a trusted proxy configured via `ForwardedHeadersOptions`).
- Authenticated policies partition by `sub` claim (UserId).

## Auth endpoint hardening
- `auth-strict` applied to register/login/refresh — protects against credential stuffing and refresh-token enumeration.
- Failed logins additionally tracked in a small Redis counter `auth:fail:{userId}` to support future lockout (V2).

## Conventions
- Limits live in configuration (`RateLimit:Policies:*`), validated at startup.
- Never disable rate limiting per-environment; loosen the numbers instead.
- New endpoint added → pick a policy explicitly. Default policy must NOT be permissive.

## V1 vs V2
- V1: all policies above.
- V2: per-plan quotas (free vs paid), account-level lockout on repeated auth failures, dynamic limits driven by abuse-detection signals.
