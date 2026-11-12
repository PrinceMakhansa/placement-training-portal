# Feature: Strict (Proctored) Mode

Anti-cheat mode for tests created with `mode: strict`. Browser-enforced: fullscreen lock, tab-switch detection, copy/paste blocked — every event logged as a violation; 3 violations flag the attempt (excluded from leaderboard, marked on results).

**Honest framing (say this in the viva):** browser APIs are deterrence, not real security — a determined user can always bypass. We log and flag behavior, which is exactly how lightweight proctoring works.

## Dependencies

- `session-nickname`
- `test-runner` (violations attach to an attempt; strict badge renders in the runner)

## Database

- `test_violation` + `is_flagged`/`violation_count` on `test_attempt` — see `docs/db-schema.md`

## API

| Method | Path | Notes |
|---|---|---|
| POST | `/api/v1/attempts/{id}/violations` | `{ "type": "tab-switch" \| "fullscreen-exit" \| ... }` → 204. Increments `violation_count`; at 3 → `is_flagged = true` (idempotent after that). If attempt is not `in-progress` → 409 `CONFLICT`; if past `expires_at` → 409 `TEST_EXPIRED` (client stops sending on 409 — no logging storm) |

Types: `tab-switch`, `fullscreen-exit`, `copy-attempt`, `paste-attempt`, `context-menu`, `devtools`, `other`.

## UI

Active only when `attempt.test.mode == "strict"`:

- **Fullscreen enforcement** — on runner mount, `document.documentElement.requestFullscreen()`; `fullscreenchange` → exited while in-progress → violation `fullscreen-exit` + warning modal; modal's "Return to fullscreen" button re-requests
- **Tab switch** — `visibilitychange` → `document.hidden` → violation `tab-switch` + warning modal
- **Copy/paste/context** — `copy` → `copy-attempt`; `paste` → `paste-attempt` (preventDefault in all inputs, including CodeMirror); `contextmenu` → `context-menu` (preventDefault)
- **Warning modal** — 1st: "warning, 1 violation logged"; 2nd: "warning, 2 violations — one more flags your attempt"; 3rd: "attempt flagged — result excluded from leaderboard, still finish your test". Violation count chip in the top bar
- **Strict badge** — red "STRICT" badge in runner top bar from attempt start
- Normal mode: none of the listeners attach

## Acceptance criteria

- [x] Tab away (Alt+Tab) → violation logged, modal shown, count increments
- [x] Exit fullscreen → violation + re-entry prompt
- [x] Copy/paste/right-click inside the runner blocked + logged
- [x] 3rd violation sets `is_flagged=true` server-side (xUnit on threshold logic)
- [x] 4th+ violations still log but flag stays true (no error)
- [x] Normal mode: zero listeners, zero API calls
- [x] Flagged attempt: leaderboard excludes it, results page shows "Flagged — 3 violations" banner

## Stretch

- [x] DevTools open-size heuristic (`window.outerWidth - innerWidth > 200`) → `devtools` violation
- Configurable threshold per test (store in `test` as `violation_limit`, default 3)

## Pre-test warning

Before using strict mode, the create form shows an explicit notice: fullscreen is requested, tab switches/copy/paste/context menu are logged, and 3 violations flag the attempt. The student must acknowledge it before the form can be submitted. The warning also states that mobile/tablet enforcement is less reliable and desktop is recommended.
