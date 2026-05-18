# Skill: Scraping

## Feature
Pulling freely usable content from configured external sources, normalizing it, and persisting it to the `Mosaic.Scrape` database without violating crawl etiquette or producing duplicates.

## What it is
A scrape source is implemented behind `ISourceScraper`. A `ScrapeOrchestrator` Hangfire job iterates configured sources on cron, calls each scraper, applies robots.txt rules and a per-domain throttle, computes three dedup signatures, and inserts only new articles. Every run writes a `ScrapeRuns` row.

## Key components
- `ISourceScraper` — one implementation per source.
- `ScrapeOrchestrator` — invokes a scraper, manages run lifecycle, handles errors.
- `RobotsTxtService` — fetches and caches `/robots.txt` per host (Redis, e.g. 24h TTL). Enforces `Disallow` rules and honors `Crawl-delay`.
- `DomainThrottle` — per-host `SemaphoreSlim` + minimum interval gate, e.g. 1 request / 2 s per host.
- Polly: retry 2x on 5xx with exponential backoff, special handling for 429/503, circuit breaker per host (open 5 min after 5 consecutive failures).
- `User-Agent` — identifying string with a contact URL.

## Deduplication (V1)
Three signatures stored on each article and indexed:
1. `ContentHash` — SHA-256 of normalized body (lowercase, collapsed whitespace, punctuation stripped).
2. `CanonicalUrlHash` — SHA-256 of canonicalized URL (lowercased host, tracking params stripped, fragment removed).
3. `TitleLedeHash` — SHA-256 of `title + first paragraph` normalized.

Insert path checks all three; any hit → mark as duplicate of the existing article.

## Tables (Mosaic.Scrape)
- `Sources` — config per source (name, host, cron, parser key, enabled).
- `ScrapeRuns` — Source, StartedAt, EndedAt, ItemsFetched, ItemsNew, ItemsDuplicate, Errors, Status enum.
- `ScrapedArticles` — body, title, URL, canonical URL, published date, source, three hashes, raw HTML link or blob ref.
- `ContentHashes` — index helper for fast dedup lookup.
- `RobotsCache` — cached robots.txt + parsed rules.
- `DomainThrottle` — last-request timestamp per host (or hold in Redis).

## Conventions
- Scrapers never write to `Mosaic.App` directly. Promotion of a `ScrapedArticle` to a `Question` is an admin/editor action in a separate handler.
- Always check robots.txt before fetching.
- Never log full article bodies — log title + URL + outcome only.
- Image/media: store URL only in V1. No proxy/cache.

## V1 vs V2
- V1: three-hash dedup, robots.txt, throttle, retry/circuit breaker, run history.
- V2: near-duplicate detection (SimHash/MinHash → embeddings), licensed sources with attribution metadata, content versioning on upstream updates.
