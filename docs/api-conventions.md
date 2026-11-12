# API Conventions

The contract every endpoint in this project follows. Feature docs in `docs/features/` define specific endpoints; this doc defines the rules.

## Base

- Base path: `/api/v1/`
- Plural nouns: `/api/v1/questions`, `/api/v1/resources`, `/api/v1/mock-interviews`
- Nested only for ownership: `/api/v1/attempts/{attemptId}/answers/{questionId}`
- Admin routes under `/api/v1/admin/*` (JWT required)
- All dates ISO 8601 UTC (`2026-09-30T14:00:00Z`), all ids integers, all enums kebab-case strings

## Response envelope

Success — single item:
```json
{ "data": { "id": 1, "nickname": "kebab" } }
```
Success — list (always paginated server-side):
```json
{ "data": [ ... ], "meta": { "total": 132, "page": 1, "pageSize": 20 } }
```
Error:
```json
{ "error": { "code": "NOT_FOUND", "message": "Question not found" } }
```

## Error codes

| code | HTTP | When |
|---|---|---|
| `VALIDATION_ERROR` | 400 | Invalid/missing body or query params; `message` says what |
| `NOT_FOUND` | 404 | Resource doesn't exist or belongs to someone else |
| `UNAUTHORIZED` | 401 | Missing/invalid `X-Session-Token` or admin JWT |
| `FORBIDDEN` | 403 | Valid auth, not allowed for this action |
| `NICKNAME_TAKEN` | 409 | Nickname already in use |
| `CONFLICT` | 409 | Generic state conflict — delete blocked by FK usage, second in-progress attempt, upsert on completed session. `message` says what |
| `TEST_EXPIRED` | 409 | Attempt past its `expires_at` |
| `DUPLICATE_REPORT` | 409 | Already reported this question |
| `ALREADY_ANSWERED` | 409 | Daily challenge already completed today |
| `INSUFFICIENT_QUESTIONS` | 400 | Bank can't fill requested config (message includes available count) |
| `CODE_EXECUTION_UNAVAILABLE` | 503 | Code execution infrastructure is unavailable; answers remain saved and submit can be retried |
| `RATE_LIMITED` | 429 | Request exceeds the configured per-IP/session limit; admin login is limited per IP, retry after the window resets |
| `INTERNAL_ERROR` | 500 | Unhandled — never leak stack traces |

## HTTP methods

GET (read) · POST (create/action) · PUT (full update / upsert autosave) · PATCH (partial update) · DELETE (remove)

Status codes: 200 OK · 201 Created (with `data`) · 204 No Content (delete) · 409 Conflict · error codes above.

## Pagination, filtering, sorting

- `?page=1&pageSize=20` — default 20, max 100; `meta` echoes totals
- Filters as query params: `?topic=dsa&difficulty=hard&type=mcq&status=pending`
- Sort: `?sortBy=createdAt&sortOrder=desc` — whitelisted fields per endpoint (listed in each feature doc)
- Multi-value filters (topics) repeat the param: `?topic=dsa&topic=coding`

## Authentication

**Students — no login.** Identity = nickname + session token:
1. `POST /api/v1/session` `{ "nickname": "..." }` → `{ "token": "uuid", "nickname": "..." }` — frontend persists token in localStorage
2. Every request sends `X-Session-Token: <uuid>` header (Axios interceptor)
3. Backend middleware resolves token → `User`; invalid/missing → 401 (except `POST /session` itself)

**Admin — seeded + JWT.**
1. `POST /api/v1/auth/login` `{ "username": "...", "password": "..." }` → `{ "token": "<jwt>", "expiresIn": 43200 }` (12h)
2. Admin requests send `Authorization: Bearer <jwt>`
3. All `/api/v1/admin/*` routes require a valid JWT — `[Authorize]` + JWT bearer middleware
4. Single seeded `admin_user` (env vars `Admin__Username` + `Admin__Password`, BCrypt-hashed at seed)

## Sanitization rule (critical)

Any question payload served BEFORE submit must NOT include: `correctOptionIndex`, `explanation`, non-sample `testCases` (coding — send only `isSample: true` cases, without `expectedOutput` masking needs — samples may show expectedOutput), `expectedPoints` is fine (checklist is part of the prompt). Results payloads AFTER submit include everything. Each feature doc's endpoint table marks answers-leaking fields explicitly.

## SignalR hub — `/hubs/leaderboard`

Client connects with `accessTokenFactory` omitted (students) — pass session token as query string `?sessionToken=<uuid>`; hub validates like the middleware.

Server → client methods:
- `ReceiveLeaderboardUpdate` — payload: `{ "topic": "dsa"|"all", "period": "all"|"week"|"today", "mode": "normal"|"strict"|"all", "entries": [{ "nickname": "...", "score": 42.5, "attemptCount": 5, "averageAccuracyPercent": 70.0, "lastAttemptAt": "..." }], "yourRank": { "rank": 12, "score": 120, "averageAccuracyPercent": 72.5 } | null }` — full snapshot sent personally to every matching connected client after a submit, including that recipient's `yourRank`
- `ReceiveActivityItem` — payload: `{ "nickname": "...", "score": 8.5, "topics": ["dsa"], "mode": "strict", "at": "..." }` — one line for the live ticker

Client → server methods:
- `JoinLeaderboard` `{ "topic": "dsa"|"all", "period": "all"|"week"|"today", "mode": "all"|"normal"|"strict" }` — hub adds connection to group per filter combo
- `LeaveLeaderboard` — leave current group

One connection joins one filter group at a time; changing filters = leave + rejoin. Server recomputes and pushes the snapshot for a group whenever a submitted attempt matches its filter.

## CORS

Allow only the frontend origin (Vercel domain in prod, `http://localhost:5173` in dev). SignalR needs `withCredentials` allowed if cookies were used — we don't use cookies, so standard CORS + query-string token is enough.

## Backend layout conventions

- One controller per feature: `SessionController`, `QuestionsController`, `TestsController`, `AttemptsController`, `LeaderboardController`, ...
- Controllers stay thin; business logic in `Services/` (e.g. `ScoringService`, `PistonService`, `LeaderboardService`)
- DTOs in `Dtos/` — never expose EF entities directly
- FluentValidation (or manual validation) at the boundary; `ProblemDetails`-style envelope from one exception handler middleware
