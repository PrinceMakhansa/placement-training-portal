# Viva prep

How to explain the system in one breath, then in layers. Keep the framing: **a placement-prep study desk, not a proctoring engine**.

## The one-breath version

> PlacePrep is a React + ASP.NET Core app for placement practice. Students get a nickname session, browse a seeded question bank, configure timed MCQ and coding tests, get weighted scores from a sandboxed code executor, see results and a live SignalR leaderboard, keep a daily streak, suggest questions for admin review, and run self-evaluated mock interviews. PostgreSQL via EF Core stores everything.

## Architecture

```mermaid
flowchart LR
  subgraph Browser
    UI[React 19 + Vite + TypeScript]
    Z[Zustand stores]
    GS[GSAP motion]
    UI --> Z
    UI --> GS
  end

  UI -- "REST /api/v1\nX-Session-Token" --> API
  UI -- "JWT Bearer\n(admin only)" --> API
  UI -- "SignalR /hubs/leaderboard" --> HUB

  subgraph Server[ASP.NET Core 10 — Railway]
    API[Controllers]
    MW[Session middleware\n+ JWT + rate limit\n+ exception envelope]
    SVC[Services\nscoring, selection,\nstreak, reports]
    HUB[LeaderboardHub]
    EF[EF Core 10 + Npgsql\nsnake_case]
    API --> MW --> SVC --> EF
    SVC --> HUB
  end

  EF --> DB[(Supabase PostgreSQL)]

  SVC -- "POST /execute\nPython / JavaScript" --> EXEC[OnlineCompiler.io\nPiston v2 API]
  EXEC -. "infrastructure failure only" .-> FB[Wandbox fallback]
```

### Request lifecycle worth narrating

1. `X-Session-Token` (a GUID issued at session creation) is resolved by `SessionTokenMiddleware` into a `User` on `HttpContext.Items`. Invalid tokens get a 401 envelope; protected routes call `GetCurrentUser()`.
2. Admin routes use JWT bearer with an `Admin` role; the seeded admin comes from environment credentials (BCrypt hash).
3. Controllers return `ApiResponse<T>` / `ApiResponse<T>` with `PagedMeta`; errors are a single `{ error: { code, message } }` envelope from `ExceptionHandlingMiddleware`.
4. Services own validation and business rules; entities are plain POCOs, mapped in `PlacementPortalDbContext` with explicit table/column names, check constraints and indexes.

## Data model (18 entities, int PKs)

Groups to remember:
- **Identity**: `user`, `admin_user`
- **Questions**: `question`, `contribution`, `question_report`
- **Testing**: `test`, `test_question`, `test_attempt`, `user_answer`, `test_violation`
- **Learning**: `resource`, `resource_vote`, `bookmark`, `reading_progress`
- **Mock interviews**: `mock_interview_session`, `mock_interview_answer`
- **Daily**: `daily_challenge`, `daily_challenge_answer`

Conventions: int auto-increment PKs; composite natural keys on join tables; `timestamptz` in UTC set by the app; enums stored as kebab-case strings with check constraints; jsonb columns mapped to C# strings and validated in application code.

## Decisions and the reasoning behind them

| Decision | Why it holds up under questioning |
|---|---|
| **Guest sessions via localStorage token** | Zero-friction entry for a semester project; the token is a GUID, sent on every API call, and can later be upgraded to a permanent account without losing attempts. |
| **Server-authoritative deadline (`expires_at`)** | A refresh cannot reset the clock; the timer is computed from the server timestamp, and a fourth violation cannot un-flag an attempt. |
| **Sanitized public payloads** | Before submit, the API never returns `correctOptionIndex`, `explanation`, or hidden test cases. Only sample cases are public. |
| **Weighted scoring + partial credit** | Difficulty matters (MCQ 10/20/30, coding 20/40/60); coding scores scale by `passed / total`, so a partial solution is rewarded. |
| **One in-progress attempt per (user, test)** | A second start gets 409; answers are an upsert on `(attempt_id, question_id)` so autosave is idempotent. |
| **One migration per feature** | Keeps each feature self-contained and avoids merge conflicts when two people build in parallel. |
| **Self-evaluated mock interviews** | Subjective scoring cannot be graded fairly by a script this semester, so the rubric is shown to the student and the score is an average of their own ratings. |
| **Soft Blue design system** | One accent, off-white canvas, Instrument Serif/Sans + JetBrains Mono, hairline borders, GSAP reveals that honour `prefers-reduced-motion`. |

## Code execution — the Piston justification

- **Never execute user code on our backend.** The API sends source plus stdin to an external sandboxed executor. Our process only stores results.
- **OnlineCompiler.io, Piston-v2 compatible** is primary: short-lived containers, language isolation, CPU/time limits, and a simple REST contract. API key lives in environment configuration, never in source.
- **Python + JavaScript only** — enough for a placement aptitude/coding project, and the languages the runner's editor supports.
- **Wandbox is a fallback, not a second opinion.** It is used only for infrastructure failures (timeouts, 5xx, unreachable provider). A compile error, runtime error, or wrong answer is a student result — never a reason to retry elsewhere.
- The runner keeps the attempt in progress on a 503 and preserves saved answers so the student can retry.

## Proctoring is deterrence, not surveillance

How to say it:

> Strict mode is a deterrent. We look for cheap signals — tab switches, fullscreen exits, clipboard and context-menu use, and a coarse DevTools size heuristic. Three violations set a flag on the attempt. A flagged attempt still shows the student their results, but it is excluded from the public leaderboard. We do not claim to detect all cheating, we do not record content, and we do not punish — the cost is simply that the attempt does not compete.

Supporting points:
- Normal mode installs no listeners and makes no violation calls.
- Violations are logged with type and timestamp only (`test_violation`), and the count is denormalized onto the attempt.
- The threshold is enforced server-side; client events cannot un-flag an attempt.
- The leaderboard is the only thing that changes, which keeps stakes visible without turning the app into a monitoring tool.

## Likely questions, short answers

- **Why PostgreSQL?** Free tier on Supabase, JSON types, strong constraints, and EF Core's naming convention maps cleanly to snake_case.
- **Why EF Core migrations per feature?** Each feature owns its migration, so parallel work never collides on one giant schema diff.
- **How does the leaderboard stay live?** A SignalR hub; clients join topic/strict groups, and the scoring service notifies after a submit. Filters rejoin groups so stale updates do not leak across filters.
- **Why is the timer safe on refresh?** `expires_at` is stored server-side at attempt start; the client only displays the remaining time and auto-submits when it reaches zero.
- **What is not finished?** Deployment smoke on Railway/Supabase/Vercel is not verified yet — local builds and tests pass, but the hosted URL has not been exercised end-to-end.
- **What was deliberately left out?** Subjective grading, execution in languages other than Python/JavaScript, dark mode, and infinite-scroll motion effects.

## Honest gaps to mention before being asked

- The hosting smoke test (Railway + Supabase + Vercel) remains outstanding; local Postgres credentials were unavailable in the dev environment.
- Two session acceptance boxes were resolved as a documented deviation: the landing page is public and the modal opens on demand rather than being forced on every route.
- Strict mode uses heuristics; it is a deterrent, not a cheat-proof system.
