# Roadmap

8–10 week plan for 2 people, **no fixed owners** — each feature doc in `docs/features/` is a self-contained build plan. Workflow:

1. Open `docs/features.md` (the pick board) — choose any **unblocked** feature
2. Mark it `in-progress` on the board (and tell your partner)
3. Build it end-to-end, in this order: **EF entities → migration → API → UI → acceptance criteria check**
4. Mark it `done`, tick the acceptance boxes in the feature doc

One rule: **never two people on the same feature** — you'd both touch the same migration and merge into hell. Coordinate via the board.

## Current status at a glance

> `features.md` is the actionable pick board; this section is a high-level snapshot reconciled with it. Do not let the two drift again.

- **Implemented / functional**: all 12 features — `session-nickname`, `question-bank`, `resource-library`, `test-config`, `test-runner`, `strict-mode`, `results-dashboard`, `leaderboard`, `daily-challenge`, `question-reports`, `contributions`, `mock-interviews`.
- **Weighted scoring is live**: MCQ 10/20/30 and coding 20/40/60 by difficulty, with coding partial credit.
- **Interview prompt bank**: 30 seeded `interview-prompt` questions (10 per mock topic) so a 10-prompt single-topic round always fills.
- **Not deployment-verified yet**: Railway + Supabase + Vercel smoke test. Local builds, tests, and smoke paths are not the same as deployed behavior.
- **Intentional local-only item**: `graft/` is a local Trail-code cache and should not be committed. `.ignore` is committed for ripgrep visibility.

## Dependency graph

```
session-nickname (foundation — build together, week 1)
├── question-bank ──┬── test-config ──── test-runner ──┬── strict-mode
│                   │                                 ├── results-dashboard
│                   │                                 └── leaderboard
│                   ├── contributions
│                   ├── question-reports
│                   ├── daily-challenge
│                   └── mock-interviews
└── resource-library (independent — parallel-friendly)
```

## Suggested order

Phases = dependency layers, not assignments. Within a phase, whoever is free picks any listed feature.

### Phase 0 — Foundation (week 1, together)

Split pairing: one on backend, one on frontend skeleton + landing page — swap for the session system (build it pair-style, it touches both).

- [x] Backend structure per `tech-stack.md` (Controllers/Services/Dtos/Domain/Data)
- [x] EF Core + Npgsql + snake_case + `PlacementPortalDbContext`
- [x] Migration 1: `user` + `admin_user`, admin seed from env
- [x] Session system end-to-end (per `features/session-nickname.md`) — middleware, modal, interceptor, store
- [x] Frontend structure per `tech-stack.md`, shadcn init → `src/shared/ui/`, AppShell + Navbar
- [x] Design tokens: install `@fontsource` fonts, theme shadcn to `docs/design-system.md` (bone canvas, ink, pastels, radius scale, Phosphor bold icons)
- [x] Landing page (`/`) per `docs/design-system.md` — reference mock: `mocks/landing-v5-minimal.html` — serif hero, pastel topic tags, faux-OS test preview window, feature bento, FAQ accordion, quiet footer. Static only — no API calls. QotD widget lands here later (`daily-challenge`)
- [x] Vite proxy `/api` + `/hubs`, CORS, connection smoke test (nickname → `me` round-trip)
- [ ] Hosting smoke: Railway + Supabase + Vercel deploy of the skeleton

### Phase 1 — Two parallel tracks (weeks 2–3)

- [x] `question-bank` (unlock everything question-side) — admin JWT, CRUD, bulk import, seed 30–50 questions
- [x] `resource-library` (fully independent — the other person takes this while question-bank is built)

### Phase 2 — Test pipeline (weeks 4–5)

- [x] `test-config` (needs question-bank)
- [x] `test-runner` (needs test-config — heaviest feature; Piston + autosave + timer)
- [x] `strict-mode` (needs test-runner; small — whoever finishes their phase-1 feature first)

### Phase 3 — Results & competition (weeks 6–7)

- [x] `results-dashboard` (needs test-runner)
- [x] `leaderboard` (needs test-runner; SignalR)
- [x] `daily-challenge` (needs question-bank; small — good gap-filler)
- [x] `question-reports` (needs question-bank; small)

### Phase 4 — Community & practice (weeks 8–9)

- [x] `contributions` (needs question-bank)
- [x] `mock-interviews` (needs question-bank + interview-prompt seed data — seeded 30 prompts in `SeedInterviewPromptsCatalog`)

### Week 10 — Polish (together)

- [x] Seed data pass: 54 questions across all 8 topics and all 3 types, 14 resources, 30 interview prompts (10 per mock topic)
- [x] Cross-feature pass: home page QotD chip + resume-attempt card + quick links (`HomeStrip`), empty/loading states on every new list, hairline 404 page
- [x] Full acceptance-criteria sweep — all feature docs ticked; the two forced-modal boxes resolved as a documented deviation in `features/session-nickname.md`
- [x] Demo script written — `docs/demo-script.md` (strict-mode flag + live leaderboard are the wow moments)
- [x] Viva prep written — `docs/viva-prep.md` (architecture diagram, Piston justification, "proctoring is deterrence" framing)
- [ ] Deploy final versions and run the Railway + Supabase + Vercel smoke test — blocked on hosting credentials

## Milestone gates

| Gate | When | Proves |
|---|---|---|
| M1 | end of week 1 | Skeleton deployed, session works on the hosted URL |
| M2 | end of week 5 | A student can complete a full test (config → run → scored results), strict mode logs violations |
| M3 | end of week 7 | Full solo journey: tests + dashboard + leaderboard + QotD live |
| M4 | week 10 | Demo-ready: seeded data, planned feature scope, both of you can explain every layer |

M2/M3 functionality exists locally but should not be called “deployed” until the hosting smoke is done. All 12 features are now built, so M4 is about seeded data, acceptance verification and the demo — not missing features.

## Weekends-only buffer

If you slip a week, cut in this order: `mock-interviews` → `question-reports` → `daily-challenge`. Never cut: question-bank, test-config, test-runner, results, leaderboard — they're the graded core.
