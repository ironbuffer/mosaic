# Skill: Auth — JWT, Refresh Tokens, Anonymous Gate

## Feature
Authentication and authorization across three actors: Admin, registered User, and Anonymous reader (with a 5-minute soft gate).

## What it is
Stateless API auth via JWT bearer access tokens, paired with refresh tokens that **rotate** on every use, with **reuse detection** that revokes the entire token family on misuse. Roles are `Admin` and `User`, enforced by policies (not raw `[Authorize]`). An anonymous reader can browse for 5 minutes before a registration modal is required.

## Tokens
- **Access token (JWT)** — short TTL (e.g. 15 min). Claims: `sub` (UserId), `email`, `role`, `family` (refresh family id), `jti`.
- **Refresh token** — opaque random string, long TTL (e.g. 14 days). Stored **hashed** (SHA-256) in `RefreshTokens`.
  - Columns: `Id, Key, UserId, FamilyId, TokenHash, Created, Expires, RevokedAt, ReplacedByHash, IpAddress, UserAgent` + standard audit.

## Refresh flow
1. Client posts old refresh token to `/api/v1/auth/refresh`.
2. Server looks up by hash.
3. If `RevokedAt IS NOT NULL` → **reuse detected**: revoke every active token in `FamilyId`, return 401.
4. Otherwise: mark old token revoked, create a new token in the same family, return a new JWT + new refresh token.

## Anonymous soft gate
- Middleware reads/creates an anonymous session cookie (signed, 1-hour sliding TTL).
- First request stamps `FirstSeenAt`.
- After 5 minutes since `FirstSeenAt`, public read endpoints return HTTP 200 with body flag `{ requireRegistration: true, … }`. Client renders the modal.
- Identity signal: cookie primary, fallback to `IP + UA` hash to discourage trivial cookie clearing. Configurable via options.

## Authorization
- Policies registered in `Program.cs`: `AdminOnly`, `AuthenticatedUser`, `AdminOrUser`.
- Apply via `[Authorize(Policy = "AdminOnly")]`. Do not sprinkle bare `[Authorize]`.
- Hangfire dashboard at `/jobs` is gated by `AdminOnly`.

## Endpoints (V1)
| Method | Route | Auth |
|---|---|---|
| POST | `/api/v1/auth/register` | anon |
| POST | `/api/v1/auth/login` | anon |
| POST | `/api/v1/auth/refresh` | anon |
| POST | `/api/v1/auth/logout` | user |
| GET / PATCH | `/api/v1/me` | user |

Strict per-IP rate limit on `/auth/*` (e.g. 5 / 5 min).

## V1 vs V2
- V1: register (email + password, **no verification**), login, refresh rotation + reuse detection, role policies, anonymous soft gate.
- V2: email verification, password reset (token email), device/session tracking + "sign out everywhere", optional social login.
