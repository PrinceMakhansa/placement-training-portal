# Demo script (8–10 minutes)

A runnable script for the semester demo. The two "wow moments" are **strict-mode flagging** and the **live leaderboard moving in a second browser** — save time for those.

## Before the demo

1. Backend: `cd backend/PlacementPortal.Api && dotnet run`
   - Needs `ConnectionStrings__Default` pointing at PostgreSQL, plus `Admin__Username` / `Admin__Password` from the environment (`.env` is loaded automatically).
   - On first boot the seeders insert: 54 questions (all 8 topics, all 3 types), 14 resources, and 30 interview prompts (10 per mock topic).
2. Frontend: `cd frontend && npm run dev`
3. Open two different browsers (or a normal + incognito window) so you have two independent session tokens.
4. Apply migrations if the database is fresh: `dotnet ef database update -o Data/Migrations` from the API folder.

## Scene 1 — Landing and the nickname gate (60s)

- Show `/` — public marketing page: serif hero, faux test window, feature switcher, FAQ, question-of-the-day chip.
- Click **Start practicing** → the nickname dialog opens. Create a guest nickname in browser A and a different one in browser B.
- Show that app routes are unusable without a session, and that a refresh keeps the session (`me` rehydrates from the token in localStorage).

## Scene 2 — Question bank and reporting (60s)

- `/questions`: filter by topic + difficulty, open a question, show the public payload contains no correct answer.
- Click **Report** on a question → 201, button flips to "Reported"; a second click is impossible.

## Scene 3 — Full test journey (2–3 min) — core grading

- `/tests/new`: pick two topics, MCQ + coding, 5 questions, 15 minutes, normal mode → start.
- Answer an MCQ, then solve a coding question in CodeMirror (Python or JavaScript). Show the sample cases running through **OnlineCompiler.io (Piston v2)** and the per-case result.
- Submit → `/attempts/:id/results`: MCQ review with explanation, coding review with expected/received and stderr, score with weighted points (MCQ 10/20/30, coding 20/40/60 with partial credit).
- Show `/dashboard`: accuracy per topic and the trend line.

## Scene 4 — Strict mode (2 min) — WOW #1

- Configure a new test with **strict** mode and start it.
- Trigger three violations live: switch tabs, exit fullscreen, copy/paste or right-click inside the runner.
- After the third: the violation dialog explains the attempt is flagged; the results page shows the clay-coloured "Flagged — 3 violations" banner.
- Open the leaderboard in browser B: that nickname's attempt never appears. Frame it as **deterrence, not surveillance** — the student still gets feedback.

## Scene 5 — Live leaderboard (90s) — WOW #2

- Both browsers on `/leaderboard`. Submit a test in browser A; the ranking and `yourRank` update in browser B within about a second via SignalR.
- Toggle the strict-only and topic filters; show that flagged attempts and off-topic attempts are excluded, and that "today" resets.

## Scene 6 — Daily challenge (60s)

- `/daily`: answer the question of the day in both browsers — same question for everyone, one answer each.
- Show the streak increments and a second answer is blocked (409).

## Scene 7 — Community contributions (90s)

- `/contribute`: submit a question through the reused form. Show it lands with status `pending` and is **not** selectable in a test.
- In browser B go to `/admin/contributions`, approve it with the JWT admin session.
- Back in browser A: `/me/contributions` shows `approved`; create a test and show the question can now be picked.

## Scene 8 — Mock interviews (90s)

- `/mock-interviews`: choose behavioural + system design, 5 prompts → start.
- Talk through one prompt, rate the rubric points 1–5, give an overall rating, and navigate with the progress dots. Refresh mid-session to show notes and ratings are restored (3s autosave).
- Complete → summary with the average self-score and "worth rehearsing" callouts. Stress that there is **no server-side grading**: subjective scoring is deliberately out of scope.

## If the code-execution API is unavailable

The runner returns 503, keeps the attempt in progress and preserves saved answers; say the words "infrastructure failure, not a wrong answer", then retry. Never fall back to Wandbox for a compile or runtime error — only for infrastructure failures.

## Reset between scenes

- Clear both browsers' `localStorage` to drop session tokens and any stored attempt IDs.
- To reseed from scratch, drop the database and re-run the migrations; the seeders are idempotent.
