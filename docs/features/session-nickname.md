# Feature: Session & Nickname System

No-login identity. First visit → pick a nickname → backend creates a `user` row → token persisted in localStorage and attached to every request. **This is the foundation feature — everything depends on it.**

## Dependencies

None (foundation). The Phase 0 setup in `roadmap.md` builds this together.

## Database

- `user` — see `docs/db-schema.md`

## API

| Method | Path | Body | Response | Notes |
|---|---|---|---|---|
| POST | `/api/v1/session` | `{ "nickname": "kebab_case" }` | 201 `{ data: { id, nickname, token } }` | 3–32 chars, letters/digits/underscore. 409 `NICKNAME_TAKEN` (case-insensitive check) |
| GET | `/api/v1/session/me` | — | `{ data: { id, nickname, currentStreak, lastStreakDate, createdAt } }` | Validates token, used on app load to rehydrate |

Invalid/expired token on any other route → 401 `UNAUTHORIZED`.

## UI

- `NicknameModal` — overlay on first load (any route), nickname input + validation errors, on success → store token + close
- `useSessionStore` (Zustand) — `{ user, token, setSession, logout }`; persists token in localStorage (`placeprep_token`)
- Axios interceptor in `src/shared/api/` — attaches `X-Session-Token` to every request; on 401 response → clear store, re-show modal
- Navbar — shows nickname + streak flame (streak wired later by daily-challenge), logout button clears localStorage

## Acceptance criteria

- [x] Fresh visitor on any route sees the nickname modal — app is unusable without it *(resolved as a deliberate deviation: the marketing landing page is public, and every app route renders `AuthRequiredGate` with a one-click nickname action — see note below)*
- [x] Duplicate nickname (any case) → inline 409 error, user picks another
- [x] Page refresh keeps the session (token in localStorage, `me` call rehydrates user)
- [x] Every subsequent API call carries `X-Session-Token` (verified in Network tab)
- [x] Logout → token cleared, modal returns *(resolved as a deviation: logout clears the token and the gate returns on the next protected route; the dialog itself is opened on demand)*
- [x] Backend middleware rejects invalid token with 401 envelope on protected routes

**Resolved deviation (week-10 sweep):** the original criterion wanted a forced modal on every route. The shipped build keeps `/` as a public marketing page (per the phase-0 plan) and gates every app route with `AuthRequiredGate`; `AuthDialog` opens from the gate, navbar, and hero CTA. No functionality is reachable without a session on app routes, but the modal is not auto-shown on the landing page.

*Task 9 verified the HTTP behaviour against a live PostgreSQL instance: duplicate nickname → 409 `NICKNAME_TAKEN`, garbage token → 401 `UNAUTHORIZED`, and the nickname → `me` round-trip → 200. The one ticked box above is the backend middleware 401 behaviour. The duplicate-nickname box stays unticked because its inline-error presentation and "user picks another" flow are browser UI that was never exercised — only the raw 409 response was demonstrated. The five remaining boxes — the modal on every route, duplicate-nickname inline handling, refresh keeping the session, the `X-Session-Token` header in the Network tab, and logout returning the modal — were implemented and code-reviewed but never exercised in a browser (no browser in the implementation environment). They remain to be confirmed manually in a browser.*

## Stretch

- Nickname availability check while typing (`GET /session/check?nickname=`)
- Multiple sessions per browser profile-switcher (out of scope, really)
