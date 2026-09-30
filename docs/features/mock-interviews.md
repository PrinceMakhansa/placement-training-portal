# Feature: Mock Interviews

Self-paced interview practice: a session of `interview-prompt` questions (behavioral / system design / DSA talking-track) shown one at a time, with notes, a self-evaluation checklist, and 1–5 self ratings. No server-side scoring — this is self-assessment, by design (subjective grading is out of scope this semester).

## Dependencies

- `session-nickname`
- `question-bank` (needs `interview-prompt` questions seeded — behavioral prompts, system-design prompts, DSA explain-prompts with expected_points checklists)

## Database

- `mock_interview_session`, `mock_interview_answer` — see `docs/db-schema.md`

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/mock-interviews` | `{ "topics": ["interview-prep","system-design","dsa"] (1–3), "questionCount": 3–10 }` → 201 `{ data: { id, questionCount, topics, startedAt } }`. Pool: `approved` `interview-prompt` questions in topics; insufficient → 400 `INSUFFICIENT_QUESTIONS`. Snapshot `question_ids` at creation |
| GET | `/api/v1/mock-interviews/{id}` | Owner-only. Session + questions in order (statement + expected_points — no sanitization needed, no "answer" to leak) + saved answer drafts |
| PUT | `/api/v1/mock-interviews/{id}/answers/{questionId}` | `{ responseNotes?, checklistSelfScores?, selfRating? (1–5), durationSeconds? }` — upsert autosave. Checklist must match question's `expected_points` (same points, same order) → else 400. 409 if session `completed_at` set |
| POST | `/api/v1/mock-interviews/{id}/complete` | Sets `completed_at`, `total_self_score = avg(self_rating)` (null if none rated) → `{ data: { totalSelfScore, ratedCount } }`. Idempotent |
| GET | `/api/v1/me/mock-interviews` | History: `{ id, topics, questionCount, totalSelfScore, startedAt, completedAt }` — paginated, newest first |

## UI

- `/mock-interviews/new` — config: topic chips (3 allowed) + question count slider
- `/mock-interviews/:id` — one question at a time (card):
  - Prompt statement (markdown), per-question timer (client-only, counts up, just informational)
  - `responseNotes` textarea (bullet-friendly), autosave 3s debounce
  - Self-eval checklist rendered from `expected_points` — each point a 1–5 rating row (star or slider)
  - Optional overall `selfRating` 1–5
  - Prev/next navigation with progress dots
- Complete → `/mock-interviews/:id` switches to summary mode: per-question self scores + total, weakest point callouts ("you rated 'covered trade-offs' 2/5")
- `/me/mock-interviews` — history table

## Acceptance criteria

- [ ] Session contains exactly N approved interview-prompt questions from chosen topics
- [ ] Autosave persists notes + checklist (refresh mid-session → restored)
- [ ] Checklist scores saved match question's expected_points (mismatch → 400)
- [ ] Complete computes avg of self_ratings (xUnit: mixed/none rated → correct result)
- [ ] History lists completed sessions with scores
- [ ] Session not completable twice (idempotent) — second call returns same result
- [ ] Owner-only access → other user's session → 404

## Stretch

- Voice recording via MediaRecorder (local only, no upload — show mic during answer, playback after)
- Export session as markdown "interview debrief"
