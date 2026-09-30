# Feature Pick Board

The menu. Pick any **unblocked** feature, mark it `in-progress`, build it end-to-end from its doc in `features/`, mark it `done`. Never two people on the same feature.

Status legend: `not-started` / `in-progress` / `done` / `blocked` (dependency not done)

| Feature | Doc | Depends on | Effort | Status |
|---|---|---|---|---|
| Session & Nickname | [session-nickname.md](features/session-nickname.md) | — | S | not-started *(Phase 0 — together)* |
| Question Bank + Admin | [question-bank.md](features/question-bank.md) | session | L | not-started |
| Resource Library | [resource-library.md](features/resource-library.md) | session | M | not-started |
| Test Config & Creation | [test-config.md](features/test-config.md) | question-bank | S | not-started |
| Test Runner + Scoring | [test-runner.md](features/test-runner.md) | test-config | XL | not-started |
| Strict Mode | [strict-mode.md](features/strict-mode.md) | test-runner | S | not-started |
| Results & Dashboard | [results-dashboard.md](features/results-dashboard.md) | test-runner | M | not-started |
| Live Leaderboard | [leaderboard.md](features/leaderboard.md) | test-runner | M | not-started |
| Daily Challenge | [daily-challenge.md](features/daily-challenge.md) | question-bank | S | not-started |
| Community Contributions | [contributions.md](features/contributions.md) | question-bank | M | not-started |
| Question Reports | [question-reports.md](features/question-reports.md) | question-bank | S | not-started |
| Mock Interviews | [mock-interviews.md](features/mock-interviews.md) | question-bank | M | not-started |

Effort: S ≤ 1 day · M 2–4 days · L ~ 1 week · XL 1.5–2 weeks (part-time).

**Read next:** [roadmap.md](roadmap.md) for phases, gates, and the week-10 polish plan.
