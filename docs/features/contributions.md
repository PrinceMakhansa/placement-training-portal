# Feature: Community Contributions

Anyone can submit questions to grow the bank; admins review in a queue and approve/reject. Approved community questions immediately enter the selection pool for tests and the daily challenge.

## Dependencies

- `session-nickname`
- `question-bank` (admin JWT + question shapes; reuses `QuestionForm`)
- `results-dashboard` not required — but `leaderboard`-adjacent badge work is stretch

## Database

- `contribution` + status transitions on `question` — see `docs/db-schema.md`
- Max **10 pending** contributions per user (app-enforced → 400 with message)

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/contributions` | Question DTO (same validation as admin create). Creates `question` (status `pending`, source `community`) + `contribution` row. → 201 `{ data: { contributionId, questionId, status: "pending" } }` |
| GET | `/api/v1/me/contributions` | Own submissions: `{ id, title, topic, type, status, reviewerNote, createdAt, reviewedAt }` — paginated |
| GET | `/api/v1/admin/contributions` | JWT. Filter `status` (default `pending`). Includes full question DTO + submitter nickname. Paginated |
| PUT | `/api/v1/admin/contributions/{id}` | JWT. `{ "action": "approve" \| "reject", "note?": "..." }` → approve: question + contribution → `approved` (enters selection pool); reject: both → `rejected`, **note required** → else 400 |

## Status transitions

`pending` → `approved` | `rejected`. No re-edit after submission this semester (resubmit as a new contribution instead).

## UI

- `/contribute` — question submission form (reuse `QuestionForm` from question-bank, minus admin-only bits), topic/type pickers, live validation; on success → toast + link to status page
- `/me/contributions` — status cards (pending/approved/rejected + reviewer note; rejected shows note prominently)
- `/admin/contributions` — review queue: pending list, question preview rendered like students see it (MCQ options / coding statement + sample cases), approve/reject actions with note field (required on reject)
- Navbar: "Contribute" link + pending count badge (from `me/contributions`)

## Acceptance criteria

- [ ] Valid submission creates pending question — NOT in test selection pool (test-config + daily-challenge only pick `approved`)
- [ ] 11th pending submission → 400 with clear message
- [ ] Admin approve → question enters pool (create a test and it can be picked); reject without note → 400
- [ ] Non-admin on admin queue → 401
- [ ] Reviewer note surfaces on rejected cards in `me/contributions`
- [ ] My contributions paginated + statuses correct after review

## Stretch

- Contribution stats on profile (approved count) + contributor hat on leaderboard rows
- Community upvote/downvote on pending questions to help admins triage
