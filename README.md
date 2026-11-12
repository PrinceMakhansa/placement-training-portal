# PlacePrep — Student Placement Training Portal

A full-stack web application that helps students prepare for campus placements: aptitude tests, DSA/coding practice, mock interviews, a live leaderboard, and a daily challenge streak.

**Mini-project for the .NET subject (Semester 5), built by 2 people.**

## Features

- **Aptitude & MCQ Tests** — quantitative, logical reasoning, verbal, DSA concept MCQs
- **Coding Practice** — CodeMirror editor, real execution via Piston, test-case partial credit
- **Configurable Tests** — topics, difficulty, question count, time limit, mode
- **Strict (Proctored) Mode** — fullscreen enforcement, tab-switch detection, violation logging, flagging
- **Results & Dashboard** — per-question review, per-topic accuracy charts, score trends
- **Live Leaderboard** — SignalR updates, topic/period/mode filters, activity feed
- **Daily Challenge** — question of the day + streak
- **Mock Interviews** — behavioral / system-design prompts with self-evaluation checklists
- **Community Contributions** — anyone submits questions, admin review queue
- **Question Reports** — flag bad questions for admins
- **Resource Library** — markdown study notes + links, upvotes, bookmarks, reading progress
- **No-login identity** — nickname + session token (localStorage), admin panel via JWT

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API (Controllers) + SignalR |
| ORM / DB | Entity Framework Core 10 · PostgreSQL 16 (Supabase) |
| Frontend | React 19 + Vite + TypeScript |
| UI | Tailwind CSS v4 + shadcn/ui |
| State | Zustand |
| Code execution | Piston API (sandboxed, no key) |
| Hosting | Vercel (front) + Railway (back) + Supabase (DB) — $0/month |

## Docs (start here)

1. [docs/roadmap.md](docs/roadmap.md) — phases, dependency graph, milestone gates
2. [docs/features.md](docs/features.md) — the pick board (who's building what)
3. [docs/features/](docs/features/) — one self-contained build plan per feature
4. [docs/db-schema.md](docs/db-schema.md) — canonical 17-entity schema
5. [docs/api-conventions.md](docs/api-conventions.md) — REST + error + SignalR contracts
6. [docs/tech-stack.md](docs/tech-stack.md) — every choice with rationale
7. [docs/design-decisions.md](docs/design-decisions.md) — what we chose, what we accepted, what is out of scope

## Getting Started

Prerequisites: .NET 10 SDK, Node.js 20+, PostgreSQL 16 (or Supabase connection string).

```bash
# backend
cd backend/PlacementPortal.Api
dotnet restore
dotnet run

# frontend
cd frontend
npm install
npm run dev
```

DB migration (after entities exist):

```bash
cd backend/PlacementPortal.Api
dotnet ef database update
```

## License

University semester project — not licensed for production use.
