# Feature: Resource Library

Curated study materials (markdown notes + external links) per topic, with upvotes/downvotes, bookmarks, and reading progress. **Fully independent of the question/test pipeline — good first pick.**

## Dependencies

- `session-nickname`

## Database

- `resource`, `resource_vote`, `bookmark`, `reading_progress` — see `docs/db-schema.md`
- `upvote_count` is denormalized: every vote insert/update/delete recomputes `count(votes where value=1) - count(votes where value=-1)`... actually simpler: recompute `SUM(value)` and store as `upvote_count`

## API

| Method | Path | Notes |
|---|---|---|
| GET | `/api/v1/resources` | Filters: `topic`, `format`, `q` (title search). Sort: `upvotes` (default), `newest`. Paginated. Includes `upvoteCount`, `myVote`, `isBookmarked` |
| POST | `/api/v1/resources` | `{ title, topic, format, content?, url? }` → 201. Markdown needs `content`; link needs `url` |
| GET | `/api/v1/resources/{id}` | Full content + `myVote`, `myPercentRead`, `isBookmarked`; increments nothing |
| PUT | `/api/v1/resources/{id}/vote` | `{ value: 1 \| -1 }` — upsert; same value again = delete (toggle off). Returns new `upvoteCount` |
| DELETE | `/api/v1/resources/{id}/vote` | Remove vote |
| POST | `/api/v1/resources/{id}/bookmark` | 204; idempotent |
| DELETE | `/api/v1/resources/{id}/bookmark` | 204 |
| PUT | `/api/v1/resources/{id}/progress` | `{ percentRead: 0-100 }` upsert — 204 |
| GET | `/api/v1/me/bookmarks` | Paginated list of bookmarked resources |
| DELETE | `/api/v1/admin/resources/{id}` | Admin-only cleanup (JWT) |

## UI

- `/resources` — filterable/sortable card grid (topic chips, format toggle, search), upvote count + bookmark toggle per card, "Add resource" button
- `/resources/new` — form (format switch: markdown editor textarea / URL field), RHF + Zod
- `/resources/:id` — reader page: `react-markdown` renders content, top bar with vote/bookmark buttons; scroll listener computes `percentRead`, debounced PUT progress; link resources show summary + external link card
- `/me/bookmarks` — saved list with read-progress bars
- Reader progress bar at top of page

## Acceptance criteria

- [ ] Create markdown + link resources; wrong shape (markdown without content) → 400
- [ ] Vote toggles: +1 → -1 → off; `upvoteCount` always correct after refresh
- [ ] Bookmark toggle persists across sessions
- [ ] Scroll to 50% of a long markdown → refresh → progress bar restores ~50%
- [ ] Filters + sort work; `q` search matches title
- [ ] Markdown renders: headings, code blocks with syntax highlighting, lists, links

## Stretch

- Topic tag colors + reading-time estimate (word count / 200wpm)
- "Continue reading" section on home page from reading_progress
