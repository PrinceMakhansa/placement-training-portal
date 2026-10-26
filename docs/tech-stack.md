# Tech Stack

Every choice, version, and reason. If a doc disagrees with this file, this file wins until the team changes it.

## Backend

| Choice | Version | Why |
|---|---|---|
| ASP.NET Core Web API (controllers) | 10 | .NET course requirement. Controllers over minimal APIs — better structure for 12+ endpoints per feature and clearer for viva |
| EF Core + Npgsql | 10 | Course requirement (EF Core is graded). Npgsql = canonical Postgres provider |
| EFCore.NamingConventions | latest | `UseSnakeCaseNamingConvention()` — one line, idiomatic Postgres column names in Supabase dashboard |
| PostgreSQL | 16 | Relational + `jsonb` for options/testCases. Supabase hosts it free |
| SignalR | built-in | Live leaderboard + activity feed; the "real-time" checkbox for grading |
| JwtBearer auth | built-in | Admin panel protection — real-world auth, ~30 lines |
| BCrypt.Net-Next | latest | Password hashing for the seeded admin |
| FluentValidation | latest | Request DTO validation — declarative rules per feature |
| xUnit | latest | Unit tests for pure logic only: scoring, question selection, streak math, violation flagging |

## Frontend

| Choice | Version | Why |
|---|---|---|
| React | **19** | Installed (`package.json`) — docs previously said 18, that was wrong. Vite 8 + TS 6 all support 19 |
| Vite | 8 | Fast dev server, simple config — already scaffolded |
| TypeScript | ~6.0 | Strict mode; `.tsx` only, no `.jsx` anywhere |
| Tailwind CSS | 4 | Styling base for shadcn/ui — required by it |
| shadcn/ui | latest | Component quality without writing a design system. CLI installs into `frontend/src/shared/ui/`. Themed per `docs/design-system.md` tokens |
| Zustand | latest | Tiny state; one store per feature domain (`useSessionStore`, `useRunnerStore`, ...) |
| Axios | latest | Interceptors for `X-Session-Token` + admin JWT in one place |
| Newsreader + Geist + Geist Mono | latest | Display serif / body sans / meta mono — the design system type stack. Self-hosted via `@fontsource` packages, no CDN font links |
| @phosphor-icons/react | latest | Icons — bold weight, one family project-wide |
| React Hook Form + Zod | latest | All forms (test config, question forms, contribute) — validation sharing with server rules |
| CodeMirror 6 (`@uiw/react-codemirror`) | latest | Coding question editor — JS/Python highlighting, lightweight vs Monaco |
| Recharts | latest | Dashboard charts (per-topic accuracy, score trend) |
| react-markdown | latest | Resource content + coding problem statements |
| @microsoft/signalr | latest | Leaderboard client |
| Sonner | latest | Toasts |
| oxlint | already installed | Lint — `npm run lint` |

## External service — code execution

**Primary: OnlineCompiler.io** (`https://api.onlinecompiler.io/api/v2/piston`) — Piston-v2-compatible transport, requires an API key (`CodeExecution:PistonApiKey` ← env var `CodeExecution__PistonApiKey`, never committed).

**Why not Piston**: the public Piston API (`https://emkc.org/api/v2/piston`) became whitelist-only on 2026-02-15. `POST /execute` now returns HTTP 401/403 with "Public Piston API is now whitelist only", and the Piston README explicitly does not grant keys for high-school, college or university assignments, portfolio projects, or temporary projects. `GET /runtimes` still returns 200, so a working language list is not proof that execution works.

- Same request/response shape as Piston v2 — base-URL change plus a bare `Authorization: <key>` header (no `Bearer` prefix)
- `POST /execute` — `{ "language": "javascript", "version": "...", "files": [{ "content": "..." }], "stdin": "test input" }` → `{ "run": { "stdout": "...", "stderr": "...", "code": 0 } }`
- Piston-compat caveats: `version` is accepted and ignored; there is **no separate compile stage** (compiler errors arrive in `run.stderr` with a non-zero `run.code`); one source file per run; no command-line args; sync `/execute` returns HTTP 429 instead of queueing when both run slots are busy
- Free tier: 100,000 runs/month, 30 submissions/minute, 2 concurrent runs, no credit card, commercial use allowed. 512 MB RAM, 2 CPUs, 30 s max per run, 64 KB output per stream (vs Piston's 1,024-char default)
- Modern runtimes: Python 3.14, GCC 15 (C/C++), OpenJDK 25, Node.js 24
- One HTTP call **per test case** (stdin differs per case), at most 2 in flight (`CodeExecution:MaxConcurrentRuns`), 20 s HTTP request timeout (`RequestTimeoutSeconds`), 5 s sandbox limit sent as `run_timeout` (`RunTimeoutMs`)
- Compare `stdout` to `expectedOutput` after `Trim()` — trailing newlines differ across judges

**Fallback: Wandbox** (`https://wandbox.org/api/compile.json`) — free, no key. Verified for Python, JavaScript and C++. Java does **not** work reliably: Wandbox compiles as `prog.java`, so `public class Main` fails to compile, and it returned HTTP 500s under rapid sequential calls.

- Provider chain (`CodeExecutionService`): `auto` (default) starts on the Piston transport (OnlineCompiler.io) and switches to Wandbox **only** on infrastructure/unsupported failures — network error, 5xx, 429, timeout, 400 unknown runtime. Never on compile errors, runtime errors or wrong answers. The choice is sticky per request/submission
- Scope: the seeded coding bank is JavaScript (4 questions) + Python (2) — no C++, no Java
- Config: `CodeExecution:Provider` (`auto` | `piston` | `onlinecompiler` | `wandbox`), `CodeExecution:FallbackProvider`, `CodeExecution:PistonApiKey`, `Piston:BaseUrl`, `Wandbox:BaseUrl`
- Self-hosting Piston is not viable on Railway — its official docker-compose requires `privileged: true`, which Railway does not allow. It remains the option only if the project moves to a VPS
- **Never execute user code on our backend** — the external service does that. Our backend only orchestrates

## Hosting ($0/month)

| Layer | Host | Notes |
|---|---|---|
| Frontend | Vercel | `frontend/` root, build `npm run build`, SPA fallback for React Router |
| Backend | Railway | Dockerfile-free — `dotnet publish`; env vars for DB URL, JWT key, admin creds, execution base URL and API key |
| Database | Supabase | Postgres 16; connection string in Railway env |

## Dev environment

- .NET 10 SDK, Node 20+
- Local Postgres (Docker `postgres:16`) or point `ConnectionStrings:Default` straight at Supabase
- Migrations: `dotnet ef migrations add <Name> -o Data/Migrations` then `dotnet ef database update`
- Frontend `npm run dev` (port 5173) proxies `/api` + `/hubs` to backend (port 5080) via Vite proxy config

## Backend project structure

```
backend/PlacementPortal.Api/
├── Controllers/        # thin, one per feature
├── Services/           # ScoringService, CodeExecutionService, LeaderboardService, ...
├── Dtos/               # request/response records, never expose entities
├── Domain/Entities/    # EF entity classes (one file per entity)
├── Data/               # PlacementPortalDbContext + Migrations/
├── Hubs/               # LeaderboardHub
├── Middleware/         # SessionTokenMiddleware, error envelope handler
└── Program.cs
```

## Frontend project structure

```
frontend/src/
├── app/                # router + app shell wiring
├── shared/             # DO NOT duplicate per feature
│   ├── ui/             # shadcn components land here
│   ├── layout/         # AppShell, Navbar
│   └── api/            # axios client + interceptors
└── features/<name>/    # pages/, components/, stores/ per feature (kebab-case)
```

## Testing strategy

- **Backend (xUnit)**: pure logic only — `ScoringService` (MCQ + coding partial credit), random selection, streak advance, violation flagging, stdout comparison/trim
- **Frontend**: no unit tests this semester — manual smoke per feature's acceptance criteria
- Every feature doc's acceptance criteria = the smoke checklist
