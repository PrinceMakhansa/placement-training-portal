# Feature: Question Reports

Users flag bad questions (wrong answer, typo, ambiguous, duplicate) from results or browse; admins triage in a queue. Nearly free once question-bank's admin area exists.

## Dependencies

- `session-nickname`
- `question-bank` (admin JWT + admin area)

## Database

- `question_report` — see `docs/db-schema.md` (unique per user+question)

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/questions/{id}/reports` | `{ "reason": "wrong-answer" \| "typo" \| "ambiguous" \| "duplicate" \| "other", "details?": "..." }` → 201. Already reported by same user → 409 `DUPLICATE_REPORT`. Rejected/pending questions reportable too (community sees pending previews) — fine |
| GET | `/api/v1/admin/reports` | JWT. Filter `status` (default `open`). Item: report + question summary + reporter nickname. Paginated |
| PUT | `/api/v1/admin/reports/{id}` | JWT. `{ "status": "resolved" \| "dismissed" }` → 204. Resolved sets `resolved_at`. Optional stretch: resolving with `deleteQuestion: true` also deletes the question if unused by tests |

## UI

- Report button — on each question in results review + question browse card: opens dialog (reason radio + details textarea)
- Reported state — "reported" chip replaces button for questions you already reported
- `/admin/reports` — queue table (reason badge, question link, reporter, date), actions: resolve / dismiss; optional "resolve + delete question" (confirm dialog; blocked with 409 notice if question is used in a test)
- Open-reports count badge on admin nav

## Acceptance criteria

- [x] Report → 201; second report same question same user → 409, button already in reported state
- [x] Report on someone else's... no — reports are global: any user can report any question; two different users can both report it (two rows)
- [x] Queue lists open reports newest first; filter `status` works
- [x] Resolve/dismiss updates row and clears badge count
- [x] Non-admin queue access → 401
- [ ] Optional delete flow: deleting a used question → 409 with friendly message *(optional in doc — existing admin delete already blocks questions used by tests; report-resolve-with-delete not built)*

## Stretch

- Auto-flag: 5+ open reports on a question → hide from selection pool until reviewed
- Report reasons breakdown chart in admin area
