# Design System — Soft Blue

The visual identity for PlacePrep. Reference mock: `new design/Landing - soft blue v2-html/` (the approved direction). Pre-redesign captures live in `screenshots/current-design/`.

**Positioning:** placement prep that feels like a quiet study desk, not a war room. Off-white paper, one deep-blue accent, Instrument Serif for voice, Instrument Sans for reading, JetBrains Mono for facts. Motion is subtle and GSAP-driven; nothing loops, nothing hijacks the scroll.

## Tokens (mapped onto shadcn CSS variables)

| Token | Value | Used for |
|---|---|---|
| canvas | `#F7F7F4` | Page background (`--background`) |
| surface | `#FFFFFF` | Cards, sample question, feature panel (`--card`) |
| ink | `#1B1F26` | Headlines and primary text (`--foreground`) |
| body | `#4A5160` | Paragraphs and nav links (`--body`) |
| muted | `#5A6270` | Metadata and captions (`--muted-foreground`) |
| hairline | `#E2E3DE` | Borders and section dividers (`--border`) |
| inner hairline | `#EDEEE9` | Rules inside cards (`--inner-line`) |
| button outline | `#CFD1CA` | Secondary button border (`--input`) |
| accent | `#2B4FB8` | Primary actions, links, selection, progress (`--primary`) |
| accent tint | `#2B4FB8` at 8% | Selected options, own leaderboard row, notices |
| muted blue-grey | `#9AA3B8` | Other users' bars, unchecked boxes |
| hover | `#F1F3F8` | Hover on options and quiet controls (`--secondary`) |
| failure | `#9A4A2E` text · `#F4EBE6` bg · `#6B3118` notice | Failed tests and strict-mode flags only |

One accent only. Failure clay is the single exception; never use success green or warning amber.

## Typography

| Role | Font | Rules |
|---|---|---|
| Display | **Instrument Serif** 400 | `tracking: -0.025em`, `line-height: 0.98–1.08`. Italic allowed for one emphasis per headline |
| Body / UI | **Instrument Sans** 400/500/600 | 16–19px reading size, 1.5–1.6 leading, full `--body` ink |
| Metadata / labels / code | **JetBrains Mono** 400/500 | 11–13.5px. Scores, timers, counters, code, quiet labels |

Fonts are self-hosted through `@fontsource` (`instrument-serif`, `instrument-sans`, `jetbrains-mono`). No Google Fonts `<link>`.

## Shape & elevation

- Radius: **8px** buttons, options, inputs and chips · **12px** panels and windows. Nothing larger.
- Borders are 1px hairlines. No shadows, no gradients, no glass, no glows.
- Dialogs and menus float with a hairline border, not elevation.
- Dark mode is out of scope; the off-white canvas is the identity.

## Components

- **Buttons:** solid accent with white text; quiet variant transparent with `#CFD1CA` border. Hover brightens the accent; active scale `0.99`.
- **Cards / panels:** white surface, 1px hairline, 12px radius, generous padding.
- **Tags:** hairline or muted fill, mono 11px. Never rainbow-coded by topic.
- **Tables:** mono headers, hairline row dividers, no zebra stripes.
- **Topic labels:** uniform muted text. The accent is reserved for interaction and progress.
- **Icon tiles:** not used. Icons sit inline with text.
- **App previews:** real interface fragments built from the same tokens; no faux-grey dashboards.
- **Empty states:** one quiet icon or line, one sentence, one action. No dashed empty boxes.

## Motion — GSAP

GSAP (`gsap` + `@gsap/react`) is the animation layer. Motion is built with `useGSAP`, scoped to a ref, and cleaned up automatically.

- **Page entry:** `autoAlpha 0 → 1`, `y 10 → 0`, 450ms `power2.out` in `AppRoot`. Skipped for the runner.
- **Section reveals:** `autoAlpha` + `y 22`, 720ms `power3.out`, 60ms stagger via `Reveal`. Triggered once at `top 88%`.
- **Hero:** one timeline staggering kicker, headline, body, actions, meta and the sample card. Progress bars scale from the left.
- **Feature switcher:** the panel crossfades and rises 10px on change.
- **Micro-interaction:** hover and active states are CSS; GSAP handles sequencing, not button fidgeting.
- **Reduced motion:** every GSAP path returns early and content stays visible. No content is ever hidden without JS.
- **Never:** infinite loops, marquees, scroll-jacking, pinned scenes or scrubbed timelines in v1.

## Page patterns

- **Landing:** nav → serif hero + live sample question → feature switcher → three steps → FAQ → oversized closing statement → hairline footer. Rebuild the mock faithfully.
- **Lists (questions, resources, bookmarks):** mono kicker → serif page title → hairline filter bar → two-column editorial list with hairline separators. No card grids.
- **Test studio:** hairline-kicker header, paper-like sections separated by inner rules, sticky summary panel. Selection uses accent tint.
- **Test runner:** dense and quiet. Sans question text (never serif for question copy), mono timer, options as bordered rows, selected = accent tint, failure = clay. No page-entry animation.
- **Reader:** 900px measure, serif title, hairline metadata, Instrument Sans body, mono code. Reading progress in accent.
- **Admin:** same page-header pattern; tables stay tabular with hairline dividers. Status chips use accent / neutral / clay only.
- **Stubs & 404:** one kicker, one large serif statement, one quiet line, one action.
