# Feature: Live Leaderboard

Real-time competitive ranking via SignalR. Aggregates submitted, non-flagged attempts; filters by topic/period/mode; live updates on every submit + an activity ticker.

## Dependencies

- `session-nickname`
- `test-runner` (scores only exist after submissions)

## Database

- Reads `test_attempt`, `test`, `test_question`, `question` — no new tables.

## Aggregation rules

- Pool: attempts where `status = 'submitted'` AND `is_flagged = false` AND attempt owner is the session user's own attempts... no — ALL users' attempts (it's a leaderboard)
- Entry per user: `nickname`, `score = SUM(attempt.score)` (weighted points), `attemptCount = COUNT(*)`, `averageAccuracyPercent = AVG(score / max_score × 100)`, `lastAttemptAt = MAX(submitted_at)`
- Filters:
  - **topic** — attempt's test topics contain value (`?topic=dsa`) or `all`
  - **period** — `all` / `week` (last 7 days by `submitted_at`) / `today`
  - **mode** — `all` / `normal` / `strict` (attempt's test mode)
- Top 100, ordered by score desc, then `averageAccuracyPercent` desc, then `lastAttemptAt` asc (earlier = wins), then nickname
- REST response always includes `yourRank` for the current user (even beyond 100); live SignalR updates are personalized per recipient so `ReceiveLeaderboardUpdate` also includes that recipient's `yourRank`

## API

| Method | Path | Notes |
|---|---|---|
| GET | `/api/v1/leaderboard` | Query: `topic`, `period`, `mode` (defaults `all`). → `{ data: { entries: [...], yourRank: { rank, score, averageAccuracyPercent } | null } }` |

## SignalR — `/hubs/leaderboard`

Full contract in `docs/api-conventions.md`:
- Client: `JoinLeaderboard { topic, period, mode }` → joins one filter group; `LeaveLeaderboard` on change/unmount
- Server pushes on any submitted attempt (called from test-runner's `ScoringService` submit path via `LeaderboardService.OnSubmit`):
  - `ReceiveLeaderboardUpdate` — full recomputed snapshot sent per connected client whose filter matches the attempt, with that recipient's `yourRank`
  - `ReceiveActivityItem` — ticker line (nickname, score, topics, mode, timestamp)
- Hub auth: `?sessionToken=` query string, validated like middleware — invalid → connection refused

## UI

- `/leaderboard` — filter bar (topic select, period segmented control, mode select), table (rank, nickname, weighted score, average accuracy, attempts, last activity):
  - Current user's row highlighted; `yourRank` pinned above the table if outside top 100
  - Live update: on `ReceiveLeaderboardUpdate` → rows re-sorted with a brief highlight animation on movers and `yourRank` refreshed even outside the top 100; on filter change → leave + rejoin + refetch REST for instant paint; reconnecting rejoins and receives a fresh snapshot
- Activity ticker — top of page, `ReceiveActivityItem` prepends lines (cap 20, auto-fade)
- Navbar link with live dot when connected

## Acceptance criteria

- [x] Two browsers (two nicknames) both see a submit reflected within ~1s
- [x] Filters work: strict-only hides normal attempts; topic filter excludes off-topic; today resets (xUnit on filter logic with seeded data)
- [x] Flagged attempts never appear (submit with 3 violations → absent from leaderboard)
- [x] `yourRank` correct after multiple users submit
- [x] Filter change → correct group rejoin, no stale updates from old filter
- [x] Invalid session token on hub → connection closed

## Stretch

- Rank-change deltas ("▲2" since last snapshot)
- Podium styling for top 3
