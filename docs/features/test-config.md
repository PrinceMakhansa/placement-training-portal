# Feature: Test Configuration & Creation

User picks topics, question type, difficulty, count, time limit, and mode → backend randomly selects matching approved questions and freezes a test instance.

## Dependencies

- `session-nickname`
- `question-bank` (needs seeded approved questions to select from)

## Database

- `test`, `test_question` — see `docs/db-schema.md`

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/tests` | `{ "topics": ["dsa","coding"], "type": "mcq" \| "coding", "difficulty": "easy" \| null (any), "questionCount": 10, "timeLimitMinutes": 30, "mode": "normal" \| "strict" }` → 201 `{ data: { id, questionCount, timeLimitMinutes, mode, ... } }` |
| GET | `/api/v1/tests/{id}` | Config summary + question count. Owner-only (`created_by_id` = session user) → else 404 |

Validation: `topics` 1–7 valid values; `questionCount` 5–50; `timeLimitMinutes` 5–120. Selection pool = `question` where `status=approved` AND `type` matches AND `topic` IN topics AND (difficulty matches or any). If pool < `questionCount` → 400 `INSUFFICIENT_QUESTIONS` with `"available": N` in message — the frontend offers a smaller count.

Selection must be **random** (`ORDER BY random()` or GUID-based sort in SQL, `Take(N)`), then written to `test_question` with `order_index` 0..N-1. The selection is frozen at creation — same test always has the same questions.

## UI

- `/tests/new` — config form:
  - Topics — multi-select chips (7 canonical topics)
  - Question type — MCQ / Coding radio (drives difficulty + editor expectations)
  - Difficulty — Easy / Medium / Hard / Any
  - Question count — number input (5–50) + time slider (5–120 min)
  - Mode — Normal / Strict toggle; Strict shows a warning card: "fullscreen enforced, tab switches logged"
- Submit → `POST /tests` → navigate to `/tests/{id}/run` (test-runner feature owns that page)
- On `INSUFFICIENT_QUESTIONS` → inline notice: "only N questions match — start with N?" quick fix button
- `/tests/new` also shows "Resume test" card if an in-progress attempt exists (owned by test-runner)

## Acceptance criteria

- [x] Created test contains exactly N approved questions matching every filter
- [x] Two identical configs produce different question sets (randomness verified)
- [x] Insufficient pool → 400 with available count; UI offers the smaller count
- [x] Invalid config values (count 2, time 200, bad topic) → 400 `VALIDATION_ERROR`
- [x] `GET /tests/{id}` by non-owner → 404
- [x] xUnit: selection returns right count, all match filters, pool-too-small path

## Stretch

- Negative marking option (+1 correct / -0.25 wrong) — stored in `test` config
- Difficulty distribution (e.g. 30% easy / 50% medium / 20% hard)

## Deep links

`/tests/new?topics=dsa&type=mcq` pre-selects the matching configuration when opened from dashboard/results. Valid `topics` values are the canonical topic ids; invalid entries are ignored.
