# Feature: Question Bank + Admin Panel

Central repository of all questions (MCQ, coding, interview-prompt) with admin CRUD, bulk JSON import, and a public read-only browse view. Also owns **admin JWT auth** (seeded `admin_user`, login endpoint).

## Dependencies

- `session-nickname` (every API call needs a session; shared API client)

## Database

- `question`, `admin_user` — see `docs/db-schema.md`
- App-seed at startup: if `admin_user` empty, insert from env `Admin__Username` / `Admin__Password` (BCrypt hash)

## API

**Public (session auth):**

| Method | Path | Notes |
|---|---|---|
| GET | `/api/v1/questions` | Filters: `topic`, `difficulty`, `type`, `q` (title search). Paginated. **Sanitized** — no `correctOptionIndex`, no non-sample test cases, no `explanation` |

**Admin (JWT):**

| Method | Path | Body / Notes |
|---|---|---|
| POST | `/api/v1/auth/login` | `{ username, password }` → `{ data: { token, expiresIn } }`; 401 on bad creds |
| GET | `/api/v1/admin/questions` | Full fields, filters incl. `status`, `source`. Paginated |
| POST | `/api/v1/admin/questions` | Full question DTO → 201. Validation per question type (see schema doc) |
| PUT | `/api/v1/admin/questions/{id}` | Full update |
| DELETE | `/api/v1/admin/questions/{id}` | 204. Cascade-safe: test_question FK blocks delete if used in a test → 409 with message |
| POST | `/api/v1/admin/questions/bulk` | `{ "questions": [ ... ] }` → `{ data: { imported: 42, failed: [ { index: 3, reason: "..." } ] } }` |

Coding question DTO requires: `language` (Piston key), `starterCode` (optional), `testCases` (1–10, ≥1 `isSample`). MCQ requires `options` (2–5) + `correctOptionIndex`. Interview-prompt requires `expectedPoints` (1–8).

## UI

- `/questions` — public browse grid, topic/difficulty/type filter chips, search box, pagination
- `/admin/login` — username/password form → JWT in localStorage (`placeprep_admin_token`), Axios interceptor adds `Authorization: Bearer` for `/admin/*`
- `/admin/questions` — admin table (status/source badges), edit/delete actions, delete confirmation dialog
- `/admin/questions/new` + `/edit/:id` — `QuestionForm` (React Hook Form + Zod): type selector morphs the form (MCQ options + correct radio; coding language + starter code + test case rows editor; interview-prompt checklist editor)
- Bulk import — textarea/file upload of JSON array, result summary with per-row errors

## Acceptance criteria

- [x] Admin login works; wrong creds → 401; admin routes without JWT → 401
- [x] Admin can create each of the 3 question types; invalid shapes → 400 `VALIDATION_ERROR` with clear message
- [x] Public `/questions` response contains NO answer fields (assert in a test)
- [x] Bulk import: mixed valid/invalid rows → valid imported, per-row failure reasons returned
- [x] Delete of a question used by a test → 409, not a crash
- [x] 30–50 seed questions across all 7 topics, both MCQ and coding, all difficulties

## Stretch

- Duplicate detection (title similarity warning) on create
- Question preview modal rendering coding statement as markdown

## Admin panel polish

- `/admin` is the operational overview: approved/pending/rejected question counts, open reports, recent reports and fast actions.
- `/admin`, `/admin/questions`, `/admin/reports` share the same admin navigation with an open-report badge and sign-out.
- Question filters support search, topic, type, difficulty, status and source, and are persisted in the URL.
- Bulk import supports a dry run that validates rows without saving; failed rows are reported with reasons.
- Reports can be filtered by reason; report rows include the question statement and count of open reports on that question. Five or more open reports triggers an urgent-review badge.
