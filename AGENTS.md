# AGENTS.md

Context for OpenCode sessions working in this repo.

## What this is
PlacePrep — Student Placement Training Portal. .NET semester project (Semester 5). Aptitude tests, DSA/coding practice, interview prep, mock interviews, community contributions, strict test mode, live leaderboard, resource library. Stack: ASP.NET Core 10 Web API + React (Vite, TypeScript) + SignalR + EF Core (PostgreSQL).

## Repo layout
| Path | Contents |
|---|---|
| `backend/PlacementPortal.Api/` | ASP.NET Core Web API (scaffolded, PostgreSQL ready) |
| `frontend/` | React 19 + Vite + TypeScript app (blank slate until Phase 0) |
| `frontend/src/shared/` | Shared UI primitives — shadcn components, layout, API client (created in Phase 0 — do not duplicate per feature) |
| `docs/` | Team contracts — see below |
| `docs/features/` | One self-contained build plan per feature (pick a doc, build it end-to-end) |
| `README.md` | Project overview, stack, roadmap |

## Read these first
- `docs/roadmap.md` — phases, dependency graph, milestone gates
- `docs/features.md` — the pick board (current status of every feature)
- `docs/features/<name>.md` — the feature being worked on (full build plan)
- `docs/db-schema.md` — canonical entity model (17 entities)
- `docs/api-conventions.md` — REST shape, naming, SignalR hub, auth model
- `docs/tech-stack.md` — all tech choices with rationale

## Key decisions (resolved)
- **PK type**: int (auto-increment); composite natural keys on join tables
- **Database**: PostgreSQL (Npgsql + EF Core + snake_case naming convention)
- **Session persistence**: localStorage token (GUID), sent as `X-Session-Token` header
- **Admin auth**: seeded admin user (env credentials, BCrypt) + JWT bearer
- **Code execution**: OnlineCompiler.io (Piston-v2 compatible, key in env) primary + Wandbox fallback; fall back only on infrastructure failures, never compile/runtime errors or wrong answers
- **Code execution scope**: Python + JavaScript only; never execute user code on our backend; config lives in `CodeExecution:*`
- **Subjective scoring**: Out of scope — mock interviews are self-evaluated by design
- **Frontend language**: TypeScript (.tsx only)
- **UI library**: shadcn/ui + Tailwind CSS v4
- **State management**: Zustand (one store per feature domain)
- **Code editor**: CodeMirror 6
- **Hosting**: Vercel (frontend) + Railway (backend) + Supabase (DB) — $0/month
- **Flag threshold**: 3 strict-mode violations → attempt flagged (excluded from leaderboard)

## Deltas worth remembering
- Workflow is **pick-a-doc**: each `docs/features/<name>.md` is a full plan (DB → API → UI → acceptance). Never two people on the same feature; track status in `docs/features.md`.
- Each feature owns its own EF migration — no giant up-front migration. `docs/db-schema.md` is the blueprint that keeps them coherent.
- Shared UI primitives live in `frontend/src/shared/` — do not duplicate per feature.
- Files under `docs/` are team contracts — update them together with the team, not unilaterally. When implementation deviates from `db-schema.md`, update the doc first.
- Backend uses PostgreSQL (Npgsql), NOT SQL Server.
- Frontend uses TypeScript (.tsx), NOT JavaScript (.jsx).
- Enums and topics are stored as kebab-case strings in the database; JSON columns use PostgreSQL `jsonb`.
- Public question payloads before submit must never leak: correct answers, explanations, hidden test cases (see api-conventions.md sanitization rule).
- React is **19** (docs previously said 18 — wrong).

## Scaffold commands
- Backend: `cd backend/PlacementPortal.Api && dotnet run`
- Frontend: `cd frontend && npm run dev`
- Migration: `cd backend/PlacementPortal.Api && dotnet ef migrations add <Name> -o Data/Migrations` then `dotnet ef database update`
- Lint frontend: `cd frontend && npm run lint`
