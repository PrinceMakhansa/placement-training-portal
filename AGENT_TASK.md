# Current Task: Phase 0 — Foundation (together)

## Status: Implemented locally — hosted M1 smoke deploy + browser acceptance pass pending

Both of you build this together — it's the shared skeleton everything else plugs into. Full plan in `docs/roadmap.md` → Phase 0; session system details in `docs/features/session-nickname.md`.

## Backend
- [x] Restructure project per `docs/tech-stack.md` (Controllers/Services/Dtos/Domain/Data/Hubs/Middleware)
- [x] Add Npgsql + EF Core + snake_case naming; create `PlacementPortalDbContext`
- [x] Migration 1: `user` + `admin_user` entities (see `docs/db-schema.md`)
- [x] Seed admin at startup from env (`Admin__Username` / `Admin__Password`, BCrypt)
- [x] `SessionTokenMiddleware` + session endpoints (`POST /session`, `GET /session/me`)
- [x] Error envelope + CORS

## Frontend
- [x] Folder structure per `docs/tech-stack.md` (`app/`, `shared/`, `features/`)
- [x] shadcn init → components land in `src/shared/ui/`
- [x] AppShell + Navbar, router skeleton for all feature routes
- [x] Landing page (`/`) per `docs/design-system.md` — reference mock `mocks/landing-v5-minimal.html`: serif hero + pastel topic tags + faux-OS test preview + FAQ accordion + footer. Static, responsive, light-only
- [x] `NicknameModal` + `useSessionStore` + Axios interceptor (`X-Session-Token`)
- [x] Vite proxy `/api` + `/hubs` → backend

## Done when
Verified locally and green: the nickname → `me` round-trip through the Vite dev proxy against live PostgreSQL (`POST /api/v1/session` → 201, `GET /api/v1/session/me` → 200, duplicate → 409 `NICKNAME_TAKEN`, invalid token → 401 `UNAUTHORIZED`), 36/36 backend tests pass, `dotnet build` has 0 warnings/0 errors, and `npm run build` + `npm run lint` are clean.

Still owed by the partner:
1. The hosted M1 smoke deploy — Railway (backend) + Supabase (database) + Vercel (frontend), runbook in `DEPLOY.md`. Finish by opening the Vercel URL, picking a nickname, refreshing, and confirming the session survives and `GET /api/v1/session/me` returns 200.
2. A manual browser pass over the UI acceptance criteria in `features/session-nickname.md` — the modal on every route, refresh keeping the session, the `X-Session-Token` header in the Network tab, and logout returning the modal. These were code-reviewed only; there was no browser in the implementation environment.

Landing page renders with working CTAs that are in-page anchors (`#start`, `#inside`), scrolling to the hero and feature sections rather than routing to the stub routes.

## After this
Pick any unblocked feature from `docs/features.md` — suggestion: `question-bank` + `resource-library` are the two Phase 1 tracks.
