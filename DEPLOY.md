# DEPLOY — PlacePrep operator runbook

Copy-paste runbook for the Phase 0 skeleton deploy: Supabase (Postgres) → Railway (API) → Vercel (SPA).
Do the sections **in order** — the backend seeds its admin user at startup and that seed needs the database to already exist.

No secrets live in this repo. Production values are supplied as environment variables on Railway and Vercel.

---

## 0. Order of operations

1. **Database** — create the Supabase Postgres project and take its connection string.
2. **Backend** — deploy Railway with that connection string, plus the admin and CORS variables.
3. **Frontend** — deploy Vercel pointed at the frontend root.

Why: `Program.cs` throws on startup if `ConnectionStrings:Default` is missing, and after building it runs
`AdminSeeder` which inserts the admin row into `admin_user`. If the database is not reachable yet, the boot fails.

---

## 1. Supabase — the database

1. Create a project at <https://supabase.com> → **New project**.
2. Choose **PostgreSQL 16** (the version the schema is developed against).
3. Wait for provisioning, then **Project settings → Database → Connection string → URI**.
4. Copy the **URI mode** string. It looks like:

   ```
   postgresql://postgres:<password>@db.<project-ref>.supabase.co:5432/postgres
   ```

5. If the database password contains characters that are special in a URL (`@`, `:`, `/`, `#`, `?`, `%`, `&`),
   **URL-encode them** before putting the string in an `__` env var. Example: `p@ss:word` → `p%40ss%3Aword`.
   An un-encoded password is the most common cause of a backend that boots but cannot reach the DB.
6. Keep this string for the Railway step. Do not commit it.

The schema is created by the app's EF migrations at startup — there is no manual `CREATE TABLE` step for the
Phase 0 skeleton. (Migrations are applied on boot by the app; if a later phase changes this, update this runbook.)

---

## 2. Railway — the backend

1. <https://railway.app> → **New project → Deploy from GitHub repo** → pick `placement-training-portal`.
2. Open the service **Settings**:
   - **Root directory** — `backend/PlacementPortal.Api`
   - **Build command** — `dotnet publish -c Release`
   - **Start command** — `dotnet PlacementPortal.Api.dll`
   - No Dockerfile is required; Railway's .NET buildpack handles the SDK/runtime.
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
   `${{PORT}}` form is the least surprising. (See the finding in `.superpowers/sdd/phase-0-foundation/task-10-report.md`:
   the app has no code-level `PORT` handling, so this variable is required.)

5. Deploy. The service boots, applies EF migrations, and seeds the admin from `Admin__Username` / `Admin__Password`.
   If `Admin__*` are absent the seed is **skipped with a warning** and boot still succeeds — check the logs.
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

## 3. Vercel — the frontend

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

### The API base URL (known gap)

The Vite `/api` → `localhost:5080` proxy in `frontend/vite.config.ts` is **dev-only**. Vite does not run a proxy
in a production build, and `vercel.json`'s rewrite sends non-`/api/` paths to `index.html` — it does **not** forward
`/api/` anywhere.

The axios client (`frontend/src/shared/api/client.ts`) uses a **relative** base URL, `baseURL: "/api/v1"`, and does
**not** read any `VITE_API_BASE_URL`. So today the deployed SPA assumes an `/api` reverse proxy sits in front of it.
There is currently **no production rewrite to the Railway origin**. Two options:

- **Option A (current assumption).** Put a reverse proxy in front of `/api` → the Railway origin. Either add a
  Vercel rewrite for `/api/(.*)` to `https://<railway-service>.up.railway.app/api/$1`, or proxy on Railway.
  Requires no frontend change.
- **Option B.** Give the frontend an absolute API origin via `VITE_API_BASE_URL=https://<railway-service>.up.railway.app`
  and change `client.ts` to `baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api/v1"`. This **is a source change**
  and belongs to a later task — do not make it in the Phase 0 deploy; pick Option A for the M1 smoke test.

Railway origin is under the service **Settings → Networking → Public domain**.

---

## 4. Verify the deploy (milestone M1)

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

## 5. Local development database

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

## 6. Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Browser console: CORS policy / "No 'Access-Control-Allow-Origin'" | The Vercel origin is not in the CORS list | Add `Cors__AllowedOrigins__0=https://<vercel-origin>` (next one is `__1`) on Railway and redeploy. Env-var list binding is by index — see the gotcha above. |
| Backend 500 on boot, or exits immediately | `ConnectionStrings__Default` missing/empty or wrong; or `Admin__Username`/`Admin__Password` absent | `Program.cs` throws if the connection string is unset. Check Railway variables; confirm the Supabase password is URL-encoded. Missing `Admin__*` only warns and skips the seed. |
| Backend reachable but DB errors after boot | Supabase password not URL-encoded, or the database is paused | Re-encode the password; resume the Supabase project. |
| Blank page / 404 on hard refresh of a deep link | `frontend/vercel.json` missing or not picked up | Ensure `vercel.json` is committed at the frontend root and redeploy. |
| API calls 404 in production but work locally | Vite proxy is dev-only; no production `/api` route exists | Add the Option A rewrite (section 3) or the Option B source change. |
| First request after a while times out | Railway free tier cold start | Retry after the service wakes. |
| Port errors on Railway (`connection refused`) | App not bound to the injected `PORT` | Set `ASPNETCORE_URLS=http://0.0.0.0:${{PORT}}`. |
