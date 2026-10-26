# Feature: Results & Performance Dashboard

Post-test results page (score, per-question review, coding execution breakdown) + personal dashboard (history, per-topic accuracy, score trend — Recharts).

## Dependencies

- `session-nickname`
- `test-runner` (attempts + answers must exist)

## Database

- Reads `test_attempt`, `user_answer`, `question`, `test` — no new tables. All stats computed with aggregate queries (no denormalized stats tables — data is small, queries are cheap, and it's good SQL practice)

## API

| Method | Path | Notes |
|---|---|---|
| GET | `/api/v1/attempts/{id}` | Owner-only, full detail: config, per-question answer + correct answer + explanation, `execution_output` per coding case, violations list, flagged/auto badges |
| GET | `/api/v1/me/attempts` | History, paginated, newest first. Item: `{ id, testTopics, type, mode, score, maxScore, status, flagged, submittedAt, timeTakenMinutes }` |
| GET | `/api/v1/me/stats` | `{ attemptsTotal, questionsAnswered, correctCount, avgScorePercent, bestScorePercent, perTopic: [{ topic, attempted, correct, accuracyPercent }], recentAttempts: [...last 10] }` — aggregates over `submitted`, non-abandoned attempts |

## UI

- `/attempts/:id/results` — score hero (X/N, percentage, pass/fail feel by band), meta chips (topics, mode — strict badge, flagged banner if violations, auto-submitted tag), question review list (expandable):
  - MCQ: your option vs correct option, green/red, explanation
  - Coding: your code (collapsed CodeMirror read-only), per-test-case pass/fail table (expected vs received, stderr)
- `/dashboard` — Recharts:
  - Per-topic accuracy — horizontal bar chart (the mastery meter)
  - Score trend — line chart of last attempts' percent over time
  - Stat cards — attempts, avg %, best %, answered, correct
  - History table (from `me/attempts`) with links to each result
- Dashboard shows empty-state illustrations when no attempts yet

## Acceptance criteria

- [x] Results page only for owner (other user's attempt → 404)
- [x] MCQ review shows correct/incorrect clearly + explanation
- [x] Coding review shows per-case expected/received + stderr on failure
- [x] Flagged attempt shows the banner with violation count
- [x] Stats math correct: `accuracyPercent = correct/attempted` per topic (xUnit on aggregation with seeded data)
- [x] Charts render with 3+ attempts; empty states with 0
- [x] In-progress attempt not counted in stats; abandoned excluded

## Stretch

- Topic mastery "next suggestion" (lowest accuracy topic → CTA to start that test)
- Export results history as CSV
