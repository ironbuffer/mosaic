# Skill: Generation — Question Bank & Papers

## Feature
The question bank plus the algorithmic generation of objective papers in five cadences (Daily, Weekly, Monthly, Quarterly, Yearly) across four subjects (Current Affairs, History, Geography, Mathematics).

## What it is
Questions are first-class reusable assets tagged with a hierarchical taxonomy and a difficulty enum. Papers are compositions over questions, produced by a deterministic rule-based selector that runs on Hangfire on the appropriate cron. Papers are served read-only in V1; attempt/scoring belongs to V2.

## Taxonomy
- `Subject` — Current Affairs, History, Geography, Mathematics.
- `Topic` — child of Subject.
- `Subtopic` — child of Topic (optional level).
Seeded at first run. Cached in Redis (long TTL).

## Question
- Stem, 4 options, correct option index, explanation.
- `Difficulty` enum: `Easy`, `Medium`, `Hard`.
- `TopicId` (required), optional `SubtopicId`, optional `SourceArticleKey` (Guid pointing into `Mosaic.Scrape`).
- `Marks` (default 1).
- Standard audit columns.

## Paper
- `Type` — `Daily | Weekly | Monthly | Quarterly | Yearly`.
- `SubjectId` (or `Mixed`).
- `PublishedAt`, `TimeLimitMinutes` (configurable per type), `TotalMarks`.
- `NegativeMarking` — configurable per paper (default 0.25 in V2 once attempts exist; stored in V1 for completeness).
- `PaperItems` — ordered list of `QuestionId` + display order + per-item marks override.

## Generation algorithm (V1)
- Inputs: paper type, subject(s), target question count, difficulty distribution (e.g. 40/40/20 Easy/Medium/Hard), no-repeat window (e.g. don't re-use a question within last N papers of the same type).
- Outputs: a `Paper` + ordered `PaperItem` rows.
- Deterministic: seeded RNG keyed on (PaperType, PublishedAt, SubjectId) so the same inputs produce the same paper — testable.
- Validation: refuses to generate if the bank cannot satisfy the difficulty distribution; logs Warning to EventLog via outbox.

## Hangfire recurring jobs
- `generate:daily-paper` — runs daily at configured UTC time.
- `generate:weekly-paper` — runs weekly.
- `generate:monthly-paper`, `generate:quarterly-paper`, `generate:yearly-paper`.

Each writes a paper, emits `PaperPublished` to the outbox.

## Endpoints (V1)
| Method | Route | Notes |
|---|---|---|
| GET | `/api/v1/papers` | filter by `type` and `subject`, cursor paginated |
| GET | `/api/v1/papers/{key}` | paper + questions, no correct answers shown |
| POST | `/api/v1/admin/questions` | admin authoring/import |
| POST | `/api/v1/admin/papers/generate` | manual trigger |

## V1 vs V2
- V1: question bank, taxonomy, generation algorithm, papers served read-only, no attempt tracking.
- V2: attempts, scoring with configurable negative marking, leaderboards, per-topic analytics, wrong-answer review, bookmarks, question difficulty re-estimation from real attempt data.
