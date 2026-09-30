# Design System — Warm Minimal

The visual identity for PlacePrep. Reference mock: `mocks/landing-v5-minimal.html` (the approved direction).

**Positioning:** placement prep that feels like a quiet library, not a war room. Calm surfaces, one serif voice for headlines, monospace for facts, color only when it means something. Every feature page carries this identity — nothing neon, nothing loud.

## Tokens (map straight onto shadcn CSS variables)

| Token | Value | Used for |
|---|---|---|
| canvas | `#F7F6F3` | Page background (shadcn `--background`) |
| card | `#FFFFFF` | Card / surface (`--card`) |
| border | `#EAEAEA` | Every border, divider, hairline (`--border`) |
| ink | `#111111` | Primary text and primary buttons (`--foreground`, `--primary`) — never `#000` |
| ink hover | `#333333` | Button hover |
| muted | `#787774` | Secondary text (`--muted-foreground`) |

### Pastels — semantic only, never decorative

| Pastel | Background | Text | Meaning |
|---|---|---|---|
| green | `#EDF3EC` | `#346538` | correct / pass / success |
| red | `#FDEBEC` | `#9F2F2D` | wrong / flagged / violations |
| blue | `#E1F3FE` | `#1F6C9F` | aptitude topics / info |
| yellow | `#FBF3DB` | `#956400` | streak / daily / interviews |

**Topic → pastel mapping (used everywhere topics appear):** quantitative + logical-reasoning + verbal = blue · dsa + coding = green · interview-prep + system-design = yellow. Danger/flag states = red, always.

## Typography

| Role | Font | Rules |
|---|---|---|
| Display (page/section headlines) | **Newsreader** 500 | tracking -0.02em, line-height 1.08, italic accents allowed. Never for question/body text |
| Body / UI | **Geist** 400/500/600 | 14–17px, muted color for secondary |
| Metadata / labels / code | **Geist Mono** 400/500 | 11–12.5px, uppercase for labels, letter-spacing 0.06–0.12em. Never for body text |

Fonts ship self-hosted via `@fontsource` packages (no Google Fonts `<link>`).

## Shape & elevation

- Radius: 4–6px buttons/kbd · 8px icon tiles/inputs · 10–12px cards/windows. Pill (999px) **only** for tags.
- Shadows: none by default; hover max `0 2px 8px rgba(0,0,0,0.04)`. No gradients, no glassmorphism, no glows.
- Dark mode: out of scope for v1 — the bone canvas IS the identity. Revisit only if a real need shows up.

## Components

- **Buttons:** solid ink bg, white text, 5px radius, hover `#333`, active `scale(0.98)`. Quiet variant: transparent + 1px border.
- **Cards:** white bg, 1px `#EAEAEA` border, 10px radius, generous padding (24–40px).
- **Tags:** pill, mono 11.5px uppercase, pastel bg + matching text.
- **Icon tiles:** 40px, 8px radius, pastel bg, Phosphor **bold** 20px — one icon family project-wide.
- **kbd chips:** 1px border, 4px radius, canvas bg, mono 11px — for shortcuts in the runner.
- **App previews:** faux-OS window — white bar, three `#E4E2DE` dots, 10px radius, mono meta right-aligned (as seen in the hero mock).
- **Empty states:** one icon tile + one quiet line + one CTA. No illustrations needed.
- **Tables (leaderboard, history, admin):** mono, hairline row dividers; the user's own row highlighted with the yellow pastel — like the mock's merit row.

## Motion — quiet

- Scroll entry: `translateY(12px)` + opacity, 600ms `cubic-bezier(0.16, 1, 0.3, 1)`, 80ms stagger via `--index`.
- Hovers: border/shadow shifts 150–200ms. Active: `scale(0.98)`.
- At most ONE ambient layer: a warm radial light at 0.03–0.10 opacity, 26s+ drift, `position: fixed`, `pointer-events: none`.
- **No marquees, no scroll-hijack, no GSAP, no infinite loops** — this identity is quiet. (The other mocks explored those; they're rejected.)
- `prefers-reduced-motion`: everything static.

## Page patterns (per feature)

- Every feature page: mono kicker line → serif headline → quiet intro → content. Topic = that topic's pastel.
- **Test runner:** question text in Geist (readability — serif is for headlines only), timer in mono, options as bordered rows, correct = green pastel, wrong = red pastel.
- **Results:** pass/fail rows with green/red pastels, coding case table in mono.
- **Leaderboard:** mono table, your row in yellow pastel.
- **Strict mode:** red pastel for warnings/flags — calm but unmistakable; never full-red blocks.
- **Landing page:** per the mock — serif hero, pastel topic tags, faux-OS test preview, feature bento, FAQ accordion, quiet footer.
