# Feature: Daily Challenge (Question of the Day + Streak)

One MCQ per day for the whole user base; answering it advances your streak. Cheap, sticky, great on the home page and on demo day.

## Dependencies

- `session-nickname` (streak lives on `user`)
- `question-bank` (picks from approved MCQs)

## Database

- `daily_challenge` — see `docs/db-schema.md`
- Streak fields on `user`: `current_streak`, `last_streak_date`

## Streak rules (unit tested)

- Answer today's challenge:
  - `last_streak_date` == yesterday → `current_streak += 1`
  - `last_streak_date` == today (already answered) → no change (repeat answer rejected)
  - else (gap or never) → `current_streak = 1`
  - then `last_streak_date = today`
- Wrong answer still counts for streak (participation streak) — deliberate: keeps the loop friendly. Correct/wrong is shown instantly.
- All date math in the user's local date? No — **UTC date** (`DateTime.UtcNow.Date`), simple and consistent with the rest of the schema.

## API

| Method | Path | Notes |
|---|---|---|
| GET | `/api/v1/daily` | → `{ data: { date, question: <sanitized MCQ>, completedToday, wasCorrect, currentStreak } }`. If no row for today → race-safe insert (`ON CONFLICT (challenge_date) DO NOTHING`): pick random `approved` MCQ (any topic), insert, re-read. Sanitization rules per api-conventions |
| POST | `/api/v1/daily/answer` | `{ selectedOptionIndex }` → `{ data: { wasCorrect, correctOptionIndex, explanation, currentStreak } }`. If `completedToday` → 409 `ALREADY_ANSWERED`. Past-date answering not supported (today only) |

## UI

- Home page `/` — QotD card: date, streak flame + count (from `me`), question + options; answer → instant correct/wrong feedback + explanation reveal; if `completedToday` → summary state (correct/wrong + streak)
- Navbar streak flame + count (rehydrated from `me`, updated after answering)
- `/daily` — same card full-page (sharable link)

## Acceptance criteria

- [x] First request of the day creates the challenge (all users see the same question — verify two sessions)
- [x] Correct answer advances streak; wrong answer advances streak (by design) but shows wrong feedback
- [x] Second answer same day → 409, UI already shows summary
- [x] Streak math across gaps (xUnit: yesterday → +1, 2-day gap → 1, same day → unchanged)
- [x] The daily question is a fresh MCQ not seen in recent days (stretch: exclude last 14 days' questions when picking)

## Stretch

- Streak freeze/repair (1 miss forgiven per week)
- QotD history calendar (green/red days)
