# Current Task: Phase 0 — Foundation (together)

## Status: Ready to Start

Both of you build this together — it's the shared skeleton everything else plugs into. Full plan in `docs/roadmap.md` → Phase 0; session system details in `docs/features/session-nickname.md`.

## Backend
- [ ] Restructure project per `docs/tech-stack.md` (Controllers/Services/Dtos/Domain/Data/Hubs/Middleware)
- [ ] Add Npgsql + EF Core + snake_case naming; create `PlacementPortalDbContext`
- [ ] Migration 1: `user` + `admin_user` entities (see `docs/db-schema.md`)
- [ ] Seed admin at startup from env (`ADMIN_USERNAME` / `ADMIN_PASSWORD`, BCrypt)
- [ ] `SessionTokenMiddleware` + session endpoints (`POST /session`, `GET /session/me`)
- [ ] Error envelope + CORS

## Frontend
- [ ] Folder structure per `docs/tech-stack.md` (`app/`, `shared/`, `features/`)
- [ ] shadcn init → components land in `src/shared/ui/`
- [ ] AppShell + Navbar, router skeleton for all feature routes
- [ ] Landing page (`/`) per `docs/design-system.md` — reference mock `mocks/landing-v5-minimal.html`: serif hero + pastel topic tags + faux-OS test preview + FAQ accordion + footer. Static, responsive, light-only
- [ ] `NicknameModal` + `useSessionStore` + Axios interceptor (`X-Session-Token`)
- [ ] Vite proxy `/api` + `/hubs` → backend

## Done when
Nickname → refresh → session survives → `GET /me` round-trip works on localhost AND on the deployed skeleton (Railway + Supabase + Vercel smoke deploy). Landing page renders with working CTAs to stub routes.

## After this
Pick any unblocked feature from `docs/features.md` — suggestion: `question-bank` + `resource-library` are the two Phase 1 tracks.
