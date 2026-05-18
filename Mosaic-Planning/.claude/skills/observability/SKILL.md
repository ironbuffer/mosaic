# Skill: Observability — Logging, Tracing, Health

## Feature
Operational visibility into the API: structured logs, distributed traces, runtime metrics, and standard health probes.

## What it is
Serilog handles application logs with multiple sinks. OpenTelemetry produces traces and metrics for ASP.NET, HttpClient, EF Core, Redis, and Hangfire. ASP.NET health checks expose liveness and readiness probes. A correlation ID flows through every request and into every log line and trace.

## Logging — Serilog
- Configured in `Program.cs` via `UseSerilog`.
- Sinks:
  - Console (all envs).
  - Rolling file (`logs/mosaic-.log`, daily, 7-day retention).
  - **Seq** in Development (`http://localhost:5341`).
  - Production exporter: chosen at hosting time (App Insights / ELK / Loki).
- Enrichers: `CorrelationId`, `UserId`, `MachineName`, `Environment`, `RequestPath`.
- Use `ILogger<T>` everywhere — no static loggers.
- Never log secrets, tokens, password hashes, or raw refresh tokens.

## Correlation ID
- Middleware reads `X-Correlation-Id` from the request; if absent, generates a GUID.
- Pushed onto `LogContext` for the request scope.
- Echoed back in the response header.
- Forwarded on outbound `HttpClient` calls via a `DelegatingHandler`.

## Tracing & metrics — OpenTelemetry
- Tracing instrumentations: ASP.NET Core, HttpClient, SqlClient, StackExchange.Redis, Hangfire.
- Metrics: request duration histogram, rate-limit rejection counter, scrape success/failure counter, outbox dispatch lag, cache hit ratio.
- Exporter: OTLP → Jaeger or .NET Aspire Dashboard locally.

## Health checks
| Endpoint | Purpose | Returns |
|---|---|---|
| `/health/live` | Process alive | 200 if app is up |
| `/health/ready` | Deps reachable | 200 only if SQL App + SQL Scrape + Redis + Hangfire storage are OK |

`/health/ready` is consumed by load balancers — failure removes the instance from rotation without killing it. `/health/live` failure triggers a restart.

## Hangfire dashboard
- Mounted at `/jobs`.
- Gated by `AdminOnly` policy.
- Shows queues, recurring jobs, retries, failures.

## V1 vs V2
- V1: Serilog (console + file + Seq dev), OpenTelemetry to local exporter, health checks, correlation ID, Hangfire dashboard.
- V2: production OTel exporter to chosen APM, alerting rules, DataTables-style **AuditLog** browser sourced from `EventLog`.
