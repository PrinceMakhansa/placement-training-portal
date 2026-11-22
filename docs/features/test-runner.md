# Feature: Test Runner + Scoring

The actual test-taking experience: start attempt, timer, question navigation, autosave, submit, and scoring (MCQ exact match; coding executed via Piston with partial credit). The heaviest feature — build it after test-config exists.

## Dependencies

- `session-nickname`
- `test-config` (attempts hang off a created test)
- `question-bank` (coding questions define test cases + language)

## Database

- `test_attempt`, `user_answer` — see `docs/db-schema.md`

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/tests/{testId}/attempts` | Creates `test_attempt` (`in-progress`, `expires_at = now + timeLimit`). One `in-progress` attempt per (user, test) → else 409. Response: `{ data: { attemptId, expiresAt, questions: [...] } }` — questions SANITIZED (no correct answer, no explanation, coding shows only sample test cases) |
| GET | `/api/v1/attempts/{id}/progress` | Owner-only. For crash recovery: returns in-progress attempt + saved answers (sanitized questions + saved selections/code) |
| PUT | `/api/v1/attempts/{id}/answers/{questionId}` | `{ selectedOptionIndex? }` or `{ code? }` — upsert autosave. 409 `TEST_EXPIRED` if past `expires_at` → client should auto-submit |
| POST | `/api/v1/attempts/{id}/submit` | `{ autoSubmitted?: bool }` — scores everything, sets `submitted_at`, `is_auto_submitted`. Returns `{ data: { score, maxScore, flagged } }`. Auto-submission server-side: if `now > expires_at` → `is_auto_submitted = true`. Idempotent (second call returns existing result) |
| GET | `/api/v1/attempts/{id}` | Owner-only. FULL results (correct answers, explanations, execution output) — results-dashboard owns the page that renders this |

## Scoring (ScoringService — unit tested)

- **Question weights**: MCQ easy/medium/hard = 10/20/30 points; coding easy/medium/hard = 20/40/60 points
- **MCQ**: `selected_option_index == correct_option_index` → full weighted points, else 0
- **Coding**: for each test case → Piston `POST /execute` (stdin = `input`, compare `stdout.trim()` == `expectedOutput.trim()`). `score_awarded = weighted points × passed / total` (rounded 2dp). Per-case result appended to `execution_output`
- Unanswered question → 0. `score = sum(score_awarded)`, `max_score = sum(question max points)`
- After scoring: attempt status → `submitted`; **notify leaderboard** (invoke `LeaderboardService.OnSubmit(attemptId)` — leaderboard feature subscribes; until that feature exists, the call site is a no-op interface)

## UI

- `/tests/{id}/run` — layout: top bar (timer, strict badge if mode=strict, submit button), left sidebar (question navigator: numbered, answered/skipped states), main pane:
  - MCQ renderer — statement, radio options, mark-for-review toggle (client-only state)
  - Coding renderer — markdown problem statement, sample test cases table, CodeMirror editor (`language` → mode map), autosave debounce 3s → PUT answer
- Timer — server-authoritative: countdown from `expires_at` fetched from the server + local clock skew correction; at 0 → auto-submit call
- Autosave — every answer change (MCQ click instant, coding 3s debounce) → PUT; subtle "saved" indicator
- Reload mid-test → `GET /progress` → resume with saved answers and remaining time
- Submit → confirm dialog (shows unanswered count) → POST submit → navigate `/attempts/{id}/results`
- A server-side expiry sweep auto-finalizes expired `in-progress` attempts even if the browser tab was closed

## Acceptance criteria

- [x] Timer hits 0 → auto-submit fires, `is_auto_submitted=true`, results page reachable
- [x] Refresh mid-test → answers + remaining time restored from server
- [x] MCQ scoring exact; unanswered = 0 points (xUnit)
- [x] Coding partial credit: 2/5 test cases passing → weighted_points × 0.40 (xUnit with mocked Piston)
- [x] `stdout` compared trimmed; stderr shown in results
- [x] Answers PUT after `expires_at` → 409, client auto-submits
- [x] Sanitized start/progress payload contract test: raw JSON contains no `correctOptionIndex`/`explanation`/hidden cases; daily payload checked in the same contract test
- [x] Code execution infrastructure failure → 503, attempt remains in-progress; answers are saved; user can retry
- [x] Only one in-progress attempt per (user, test) — 409 on second start

## Stretch

- "Run samples" button during coding test → backend executes only sample cases (Piston) and returns pass/fail without scoring
- Question palette keyboard shortcuts (1-9 jump)
