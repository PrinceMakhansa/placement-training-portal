# DEPLOY — PlacePrep operator runbook

Copy-paste runbook for the Phase 0 skeleton deploy: Supabase (Postgres) → migrations → Railway (API) → Vercel (SPA).
Do the sections **in order** — the backend seeds its admin user at startup and that seed needs the schema to already exist.

No secrets live in this repo. Production values are supplied as environment variables on Railway and Vercel.

---

## 0. Order of operations

1. **Database** — create the Supabase Postgres project and take its pooled connection string.
2. **Migrations** — create the schema explicitly with `dotnet ef database update`. The app does **not** migrate on startup.
3. **Backend** — deploy Railway with that connection string, plus the admin and CORS variables.
4. **Frontend** — deploy Vercel pointed at the frontend root.

Why this order: `Program.cs` throws on startup if `ConnectionStrings:Default` is missing, and it awaits
`AdminSeeder.SeedAsync()` **before** `app.Run()`. The seeder queries `admin_user`. Against a database with no
schema that query fails with `undefined_table` and the process exits before it serves a single request — so the
migration in step 2 must run first.

---

## 1. Supabase — the database

1. Create a project at <https://supabase.com> → **New project**.
2. Choose **PostgreSQL 16** (the version the schema is developed against).
3. Wait for provisioning, then **Project settings → Database → Connection string → URI**.
4. **Take the *session pooler* string, not the direct one.** On Supabase's free plan the direct
   `db.<project-ref>.supabase.co:5432` host is **IPv6-only**, so a host with IPv4-only egress (Railway included)
   cannot reach it and the connection fails with an opaque network error. Open the pooler tab and use:

   ```
   postgresql://postgres.<project-ref>:<password>@aws-<n>-<region>.pooler.supabase.com:5432/postgres
   ```

   The user is `postgres.<project-ref>` (not bare `postgres`) and the host is the shared pooler
   `aws-<n>-<region>.pooler.supabase.com` on port `5432` in session mode. Use this same string for both the
   migration step and `ConnectionStrings__Default`.
5. **Fallback — the direct string.** If you must use `db.<project-ref>.supabase.co:5432`, it only works when the
   client has IPv6 egress. When it does not, the symptom is a connection timeout or "network is unreachable"
   rather than an authentication error. Prefer the pooler.
6. If the database password contains characters that are special in a URL (`@`, `:`, `/`, `#`, `?`, `%`, `&`),
   **URL-encode them** before putting the string in an `__` env var. Example: `p@ss:word` → `p%40ss%3Aword`.
   An un-encoded password is the most common cause of a backend that boots but cannot reach the DB.
7. Keep this string for the migration and Railway steps. Do not commit it.

The schema is **not** created for you. The app never calls `MigrateAsync()` or `EnsureCreated()` — there is no
startup migration anywhere in `backend/**/*.cs`. You must apply the migration explicitly, in step 2, before the
backend is allowed to boot.

---

## 2. Apply the migrations

Run this against the Supabase database **before** deploying the backend. It uses the connection string from step 1.

```
cd backend/PlacementPortal.Api
$env:ConnectionStrings__Default = "<supabase-uri>"
dotnet ef database update
```

- `dotnet ef` must be installed — run `dotnet tool install --global dotnet-ef` if the command is not found.
- This creates the `user` and `admin_user` tables (the only Phase 0 tables) from `Data/Migrations`.
- Once it completes, `admin_user` exists, so the backend's startup seeder can run.

Alternative considered and **not implemented**: calling `Database.MigrateAsync()` in `Program.cs` at startup. The
app does not do this today. If the team adds it later this manual step becomes redundant; until then it is a
required deploy step.

---

## 3. Railway — the backend

1. <https://railway.app> → **New project → Deploy from GitHub repo** → pick `placement-training-portal`.
2. Open the service **Settings**:
   - **Root directory** — `backend/PlacementPortal.Api`
   - **Build command** — `dotnet publish -c Release -o out`
   - **Start command** — `dotnet out/PlacementPortal.Api.dll`

   The build must publish to an explicit output directory (`-o out`) and the start command must reference that same
   path, otherwise the DLL is not where the start command looks for it. These two fields are **overrides** for a repo
   whose service root is `backend/PlacementPortal.Api`. Railway's .NET builder (Railpack) can normally detect,
   publish and start the project with **zero configuration** — no Dockerfile needed — so leave both overrides
   empty unless auto-detection fails.
3. **Variables** (exact names). `__` is the .NET env provider's section separator:

   | Variable | Value |
   |---|---|
   | `ConnectionStrings__Default` | the Supabase URI from step 1 |
   | `Admin__Username` | the admin login name (any non-empty value) |
   | `Admin__Password` | the admin login password (strong; BCrypt-hashed on seed) |
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `Cors__AllowedOrigins__0` | the deployed Vercel origin, e.g. `https://placeprep.vercel.app` |
   | `Cors__AllowedOrigins__1` | any additional origin (optional) |

4. **Port binding.** Railway injects a `PORT` variable; do **not** hardcode a port. ASP.NET Core does not read
   `PORT` itself — it binds whatever `ASPNETCORE_URLS` / `ASPNETCORE_HTTP_PORTS` say. So add:

   | Variable | Value |
   |---|---|
   | `ASPNETCORE_URLS` | `http://0.0.0.0:${{PORT}}` |

   Railway expands the `${{PORT}}` reference to the injected value, so the app listens on the port Railway routes to.
   If you prefer a fixed port, set `ASPNETCORE_HTTP_PORTS=8080` and point Railway's target port at `8080` — but the
   `${{PORT}}` form is the least surprising. The app has no code-level `PORT` handling, so this variable is required.

5. Deploy. The service boots and seeds the admin from `Admin__Username` / `Admin__Password` — it does **not**
   create the schema. If step 2 was skipped, the seeder throws on `admin_user` and the process exits; check the
   logs. If `Admin__*` are absent the seed is skipped with a warning and boot still succeeds.
6. **Free tier sleeps.** An idle Railway service is stopped; the first request after idle takes several seconds
   (cold start). Wait and retry — a timeout on the first hit is not a failure.

### The CORS env-var gotcha

`CorsOptions.AllowedOrigins` is a `List<string>`. .NET's environment-variable configuration provider binds lists
**by index**, so origins are set as separate numbered variables:

```
Cors__AllowedOrigins__0=https://placeprep.vercel.app
Cors__AllowedOrigins__1=https://www.placeprep.example
```

There is no `Cors__AllowedOrigins=https://a,https://b` form — a comma-joined value binds as one single origin and
produces a CORS failure. The base `appsettings.json` only lists `http://localhost:5173`, so **if you forget the
`Cors__AllowedOrigins__0` override, the deployed frontend origin is rejected.**

---

## 4. Vercel — the frontend

1. <https://vercel.com> → **Add New → Project** → import the same GitHub repo.
2. Set **Root Directory** to `frontend`.
3. **Framework preset** — `Vite`. Confirm:
   - **Build command** — `npm run build` (runs `tsc -b && vite build`)
   - **Output directory** — `dist`
   - **Install command** — `npm install`
4. `frontend/vercel.json` ships the SPA fallback, so a hard refresh on a client-side route serves `index.html`
   instead of 404-ing:

   ```json
   { "rewrites": [{ "source": "/((?!api/).*)", "destination": "/index.html" }] }
   ```

   Keep this file committed; without it, deep links and refreshes break.

### The API base URL

The axios client (`frontend/src/shared/api/client.ts`) reads its base URL from the build-time variable
`VITE_API_BASE_URL`, falling back to the relative path:

```ts
baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api/v1"
```

The relative fallback keeps local development and the Vite dev proxy (`frontend/vite.config.ts`) **unchanged**.
That proxy is dev-only, so in production the SPA must be told where the API is. The value must be the **full API
base** — the Railway public origin **plus `/api/v1`** — because every request passes a path relative to it
(`POST /session` becomes `<base>/session`). Set, in **Vercel → Settings → Environment Variables**:

| Variable | Value |
|---|---|
| `VITE_API_BASE_URL` | the full API base, e.g. `https://<railway-service>.up.railway.app/api/v1`, **no trailing slash** |

Railway's public origin is under the service **Settings → Networking → Public domain**; append `/api/v1` to it.
Setting only the bare origin drops the `/api/v1` prefix, so every production call 404s.

`VITE_*` variables are inlined at **build time**, so set it **before** the Vercel build runs — add the variable,
then redeploy; changing it does not affect an already-built deployment. With it set, the SPA calls
`https://<railway-service>.up.railway.app/api/v1/...` directly, `frontend/vercel.json` still rewrites only the
non-`/api` paths to `index.html`, and no specific deploy domain is embedded anywhere in the repo.

Alternative: leave `VITE_API_BASE_URL` unset and put a reverse proxy in front of `/api` on the platform side
(a Vercel rewrite to the Railway origin, or a proxy on Railway). Either approach works; the env-var route needs
no rewrite.

---

## 5. Verify the deploy (milestone M1)

1. Open the Vercel URL.
2. Pick a nickname in the modal.
3. **Refresh the page** — the session must survive (token in `localStorage` under `placeprep_token`).
4. In DevTools → Network, confirm `GET /api/v1/session/me` returns **200**.

That single round-trip — nickname created, survives refresh, `me` returns 200 — **is the M1 gate.** It proves the
Vercel SPA, the Railway API, and the Supabase database are wired together end to end.

Quick API-only check from a terminal (replace the origin):

```
curl -s -X POST https://<railway-service>.up.railway.app/api/v1/session ^
  -H "Content-Type: application/json" ^
  -d "{\"nickname\":\"smoke_test\"}"
```

---

## 6. Local development database

The project's Postgres is a **binaries install, not a Windows service**, at:

- Install root: `C:\Users\Parth\AppData\Local\placeprep`
- Data directory: `C:\Users\Parth\AppData\Local\placeprep\data`
- Superuser: `postgres` / password `placeprep_dev`
- Database: `placeprep`, port `5432`

It does **not** auto-start. Start it via the scheduled task:

```
schtasks /run /tn "PlacePrepPostgres"
```

Then confirm it is accepting connections:

```
"C:\Users\Parth\AppData\Local\placeprep\bin\pg_isready" -h localhost -p 5432 -U postgres
```

Caveat: starting it with `pg_ctl start` from inside a tool-hosted shell can get the server killed when the parent
process exits. Use the scheduled task (it detaches properly) — or start it from a normal console window.

The connection string already present in `appsettings.Development.json`:

```
Host=localhost;Port=5432;Database=placeprep;Username=postgres;Password=placeprep_dev
```

That file is committed **on purpose** (with the negating `!` rule in `.gitignore`) so a fresh clone runs immediately
against this throwaway localhost credential. **Production never uses it** — Railway gets its connection string from
`ConnectionStrings__Default` and its admin from `Admin__*`; nothing in `appsettings.Production.json` carries a secret.

Run the API:

```
cd backend/PlacementPortal.Api && dotnet run
```

It listens on `http://localhost:5080` (from `Properties/launchSettings.json`), which is what the Vite dev proxy targets.

---

## 7. Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Browser console: CORS policy / "No 'Access-Control-Allow-Origin'" | The Vercel origin is not in the CORS list | Add `Cors__AllowedOrigins__0=https://<vercel-origin>` (next one is `__1`) on Railway and redeploy. Env-var list binding is by index — see the gotcha above. |
| Backend 500 on boot, or exits immediately | `ConnectionStrings__Default` missing/empty or wrong; or `Admin__Username`/`Admin__Password` absent | `Program.cs` throws if the connection string is unset. Check Railway variables; confirm the Supabase password is URL-encoded. Missing `Admin__*` only warns and skips the seed. |
| Backend exits with `42P01` / `relation "admin_user" does not exist` | The migration was never applied to the Supabase database | Run step 2 (`dotnet ef database update`) against the Supabase DB, then redeploy. |
| Backend cannot reach Supabase — timeout or "network is unreachable" at boot | The direct `db.<project-ref>.supabase.co` string was used from an IPv4-only host (that endpoint is IPv6-only on the free plan) | Use the session pooler string `postgresql://postgres.<project-ref>:<password>@aws-<n>-<region>.pooler.supabase.com:5432/postgres` as `ConnectionStrings__Default`. |
| Backend reachable but DB auth errors | Supabase password not URL-encoded, or the database is paused | Re-encode the password; resume the Supabase project. |
| Blank page / 404 on hard refresh of a deep link | `frontend/vercel.json` missing or not picked up | Ensure `vercel.json` is committed at the frontend root and redeploy. |
| API calls 404 in production but work locally | `VITE_API_BASE_URL` was not set before the Vercel build (it is inlined at build time), or it points at the bare Railway origin instead of the full API base | Set it to the Railway origin **plus `/api/v1`** (e.g. `https://<railway-service>.up.railway.app/api/v1`, no trailing slash) in Vercel's environment variables, then redeploy. Or add a reverse-proxy rewrite (section 4). |
| First request after a while times out | Railway free tier cold start | Retry after the service wakes. |
| Port errors on Railway (`connection refused`) | App not bound to the injected `PORT` | Set `ASPNETCORE_URLS=http://0.0.0.0:${{PORT}}`. |
