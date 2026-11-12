# Database Schema (Canonical)

This is the single source of truth for the data model. Each feature doc in `docs/features/` references the entities it introduces or uses. **When implementation deviates from this doc, update this doc first, then the feature doc.**

- **Database**: PostgreSQL 16 (Supabase)
- **ORM**: EF Core 10 + Npgsql, with `UseSnakeCaseNamingConvention()` (EFCore.NamingConventions package)
- **PKs**: `integer` auto-increment, except join tables which use composite natural keys (noted inline)
- **Timestamps**: `timestamptz`, always UTC, set by app (`DateTime.UtcNow`)
- **Enums**: stored as `varchar` strings (kebab-case values below) — EF `HasConversion<string>()`
- **JSON**: all jsonb columns map to plain C# `string` properties with `.HasColumnType("jsonb")` — validate shape in app code

## Topic values (not an enum — plain string, app-validated)

Allows adding topics later without a migration. Validated against this list in application code:

| Value | Group |
|---|---|
| `quantitative` | Aptitude |
| `logical-reasoning` | Aptitude |
| `verbal` | Aptitude |
| `dsa` | Technical |
| `coding` | Technical |
| `interview-prep` | Technical |
| `system-design` | Technical |
| `cs-fundamentals` | Technical |

Mock interviews use the subset: `interview-prep`, `system-design`, `dsa`.

## Enums

| Enum | Values |
|---|---|
| `question_type` | `mcq`, `coding`, `interview-prompt` |
| `difficulty` | `easy`, `medium`, `hard` |
| `question_status` | `approved`, `pending`, `rejected` |
| `question_source` | `admin`, `community` |
| `contribution_status` | `pending`, `approved`, `rejected` |
| `report_reason` | `wrong-answer`, `typo`, `ambiguous`, `duplicate`, `other` |
| `report_status` | `open`, `resolved`, `dismissed` |
| `test_mode` | `normal`, `strict` |
| `attempt_status` | `in-progress`, `submitted`, `abandoned` |
| `violation_type` | `tab-switch`, `fullscreen-exit`, `copy-attempt`, `paste-attempt`, `context-menu`, `devtools`, `other` |
| `resource_format` | `markdown`, `link` |

## jsonb shapes (canonical)

| Column | Shape |
|---|---|
| `question.options` | `["string", ...]` — 2–5 MCQ options |
| `question.test_cases` | `[{"input": "stdin text", "expectedOutput": "stdout text", "isSample": true}]` — 1–10, at least 1 sample |
| `question.expected_points` | `["self-eval checklist point", ...]` — 1–8, interview-prompt only |
| `test.topics` | `["dsa", "coding"]` — 1–7 topic values |
| `user_answer.execution_output` | `[{"passed": true, "expected": "...", "received": "...", "error": null}]` — one per test case |
| `mock_interview_session.topics` | `["interview-prep", "system-design"]` — 1–3 of the mock subset |
| `mock_interview_session.question_ids` | `[1, 5, 9]` — ordered snapshot taken at session start |
| `mock_interview_answer.checklist_self_scores` | `[{"point": "string", "score": 1-5}]` |

## Entities (18)

### user — session identity (Feature: session-nickname)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| nickname | varchar(32) | NOT NULL, UNIQUE (case-insensitive) — enforced by a functional unique index on `lower(nickname)`; the app pre-check is retained only to return a clean 409 |
| session_token | uuid | NOT NULL, UNIQUE |
| current_streak | integer | NOT NULL DEFAULT 0 — daily-challenge streak |
| last_streak_date | date | NULL — date the streak was last advanced |
| created_at | timestamptz | NOT NULL DEFAULT now() |

### admin_user — seeded at startup (Feature: question-bank)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| username | varchar(50) | NOT NULL, UNIQUE |
| password_hash | varchar(100) | NOT NULL — BCrypt |
| created_at | timestamptz | NOT NULL DEFAULT now() |

### question — the entire question bank (Features: question-bank, contributions)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| title | varchar(200) | NOT NULL — short label |
| type | question_type | NOT NULL |
| topic | varchar(50) | NOT NULL — topic value |
| difficulty | difficulty | NOT NULL |
| statement | text | NOT NULL — question text / problem statement (markdown for coding) |
| options | jsonb | NULL — MCQ only |
| correct_option_index | integer | NULL — MCQ only, 0-based index into `options` |
| language | varchar(30) | NULL — coding only, Piston language key, default `javascript` |
| starter_code | text | NULL — coding only |
| test_cases | jsonb | NULL — coding only |
| expected_points | jsonb | NULL — interview-prompt only, self-eval checklist |
| explanation | text | NULL — shown on results page |
| status | question_status | NOT NULL DEFAULT `approved` — community submissions insert as `pending` |
| source | question_source | NOT NULL DEFAULT `admin` |
| created_at / updated_at | timestamptz | NOT NULL |

Indexes: `(status, type, topic, difficulty)` — random selection for test creation; `(status)` — admin queues.

App-level validation (one shape per type):
- **mcq**: `options` 2–5, `correct_option_index` in range; `test_cases`/`language`/`expected_points` NULL
- **coding**: `test_cases` 1–10 with ≥1 `isSample`, `language` set; `options`/`correct_option_index`/`expected_points` NULL
- **interview-prompt**: `expected_points` 1–8; `options`/`correct_option_index`/`test_cases` NULL

### contribution — community submission record (Feature: contributions)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| question_id | integer | FK → question, NOT NULL, UNIQUE |
| submitted_by_id | integer | FK → user, NOT NULL |
| status | contribution_status | NOT NULL DEFAULT `pending` |
| reviewer_note | varchar(500) | NULL |
| reviewed_at | timestamptz | NULL |
| created_at | timestamptz | NOT NULL DEFAULT now() |

Flow: submit → insert `question` (status `pending`, source `community`) + this row (status `pending`). Approve → both rows `approved`. Reject → both `rejected`, note required.

### question_report — flag bad questions (Feature: question-reports)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| question_id | integer | FK → question, NOT NULL |
| reported_by_id | integer | FK → user, NOT NULL |
| reason | report_reason | NOT NULL |
| details | varchar(500) | NULL |
| status | report_status | NOT NULL DEFAULT `open` |
| resolved_at | timestamptz | NULL |
| created_at | timestamptz | NOT NULL DEFAULT now() |

UNIQUE `(question_id, reported_by_id)` — one report per user per question.

### test — a configured test instance (Feature: test-config)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| created_by_id | integer | FK → user, NOT NULL |
| topics | jsonb | NOT NULL — 1–7 topic values |
| type | question_type | NOT NULL — `mcq` or `coding` (interview-prompt never enters tests) |
| difficulty | difficulty | NULL — NULL = any difficulty |
| question_count | integer | NOT NULL — 5–50 |
| time_limit_minutes | integer | NOT NULL — 5–120 |
| mode | test_mode | NOT NULL DEFAULT `normal` |
| created_at | timestamptz | NOT NULL DEFAULT now() |

### test_question — join with order (Feature: test-config)

| Column | Type | Constraints |
|---|---|---|
| test_id | integer | FK → test, part of PK |
| question_id | integer | FK → question, part of PK |
| order_index | integer | NOT NULL |

PK `(test_id, question_id)`; UNIQUE `(test_id, order_index)`.

### test_attempt — one run of a test (Feature: test-runner)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| test_id | integer | FK → test, NOT NULL |
| user_id | integer | FK → user, NOT NULL |
| status | attempt_status | NOT NULL DEFAULT `in-progress` |
| score | decimal(10,2) | NULL — set on submit; weighted points |
| max_score | integer | NULL — total possible weighted points |
| is_auto_submitted | boolean | NOT NULL DEFAULT false |
| is_flagged | boolean | NOT NULL DEFAULT false — set at 3rd violation |
| violation_count | integer | NOT NULL DEFAULT 0 — denormalized from test_violation |
| started_at | timestamptz | NOT NULL DEFAULT now() |
| expires_at | timestamptz | NOT NULL — `started_at + time_limit` — server-authoritative deadline |
| submitted_at | timestamptz | NULL |

Indexes: `(user_id, status)` — history; `(test_id, status)` — leaderboard aggregation.
App rule: only ONE `in-progress` attempt per `(user_id, test_id)`.

### user_answer — one answer row per question (Feature: test-runner)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| attempt_id | integer | FK → test_attempt ON DELETE CASCADE, NOT NULL |
| question_id | integer | FK → question, NOT NULL |
| selected_option_index | integer | NULL — MCQ |
| code | text | NULL — coding |
| language | varchar(30) | NULL — coding, student-selected language (e.g. python, javascript, cpp, java) |
| is_correct | boolean | NULL — set on submit |
| score_awarded | decimal(4,2) | NULL — MCQ: weighted difficulty points; coding: `weighted difficulty points × passed/total` |
| execution_output | jsonb | NULL — coding, per-test-case results |
| answered_at / updated_at | timestamptz | NOT NULL |

UNIQUE `(attempt_id, question_id)` — autosave = upsert on this key.

### test_violation — proctoring events (Feature: strict-mode)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| attempt_id | integer | FK → test_attempt ON DELETE CASCADE, NOT NULL |
| type | violation_type | NOT NULL |
| occurred_at | timestamptz | NOT NULL DEFAULT now() |

Index: `(attempt_id)`.

### resource — study material (Feature: resource-library)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| title | varchar(200) | NOT NULL |
| topic | varchar(50) | NOT NULL |
| format | resource_format | NOT NULL |
| content | text | NULL — markdown only |
| url | varchar(500) | NULL — link only |
| created_by_id | integer | FK → user, NOT NULL |
| upvote_count | integer | NOT NULL DEFAULT 0 — denormalized, kept in sync by resource_vote changes |
| created_at / updated_at | timestamptz | NOT NULL |

App rule: `markdown` → `content` required; `link` → `url` required.

### resource_vote (Feature: resource-library)

| Column | Type | Constraints |
|---|---|---|
| resource_id | integer | FK → resource ON DELETE CASCADE, part of PK |
| user_id | integer | FK → user ON DELETE CASCADE, part of PK |
| value | smallint | NOT NULL CHECK (value IN (1, -1)) |
| created_at | timestamptz | NOT NULL DEFAULT now() |

PK `(resource_id, user_id)` — one vote per user; toggling = delete row.

### bookmark (Feature: resource-library)

| Column | Type | Constraints |
|---|---|---|
| resource_id | integer | FK → resource ON DELETE CASCADE, part of PK |
| user_id | integer | FK → user ON DELETE CASCADE, part of PK |
| created_at | timestamptz | NOT NULL DEFAULT now() |

PK `(resource_id, user_id)`.

### reading_progress (Feature: resource-library)

| Column | Type | Constraints |
|---|---|---|
| resource_id | integer | FK → resource ON DELETE CASCADE, part of PK |
| user_id | integer | FK → user ON DELETE CASCADE, part of PK |
| percent_read | integer | NOT NULL DEFAULT 0 — 0–100 |
| last_read_at | timestamptz | NOT NULL DEFAULT now() |

PK `(resource_id, user_id)`.

### mock_interview_session (Feature: mock-interviews)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| user_id | integer | FK → user, NOT NULL |
| topics | jsonb | NOT NULL — 1–3 of mock subset |
| question_count | integer | NOT NULL — 3–10 |
| question_ids | jsonb | NOT NULL — snapshot, ordered |
| total_self_score | decimal(4,2) | NULL — set on complete, avg of self ratings |
| started_at | timestamptz | NOT NULL DEFAULT now() |
| completed_at | timestamptz | NULL |

### mock_interview_answer (Feature: mock-interviews)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| session_id | integer | FK → mock_interview_session ON DELETE CASCADE, NOT NULL |
| question_id | integer | FK → question, NOT NULL |
| response_notes | text | NULL — what you said, bullets |
| checklist_self_scores | jsonb | NULL — matches question's `expected_points` |
| self_rating | integer | NULL — 1–5 |
| duration_seconds | integer | NULL |
| updated_at | timestamptz | NOT NULL |

UNIQUE `(session_id, question_id)` — autosave = upsert.

### daily_challenge — question of the day (Feature: daily-challenge)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| challenge_date | date | NOT NULL, UNIQUE |
| question_id | integer | FK → question, NOT NULL — must be `approved` MCQ |
| created_at | timestamptz | NOT NULL DEFAULT now() |

Race-safe creation: `INSERT ... ON CONFLICT (challenge_date) DO NOTHING`, then re-read.

### daily_challenge_answer — one user's answer to the QotD (Feature: daily-challenge)

| Column | Type | Constraints |
|---|---|---|
| id | integer | PK, identity |
| challenge_id | integer | FK → daily_challenge, NOT NULL |
| user_id | integer | FK → user, NOT NULL |
| selected_option_index | integer | NOT NULL, 0-based |
| is_correct | boolean | NOT NULL |
| answered_at | timestamptz | NOT NULL DEFAULT now() |

UNIQUE `(challenge_id, user_id)` — one answer per user per day; also what makes `completedToday` and `ALREADY_ANSWERED` derivable. (Added during Phase 3 — the original blueprint tracked only the global challenge row and could not persist per-user correctness.)

## Relations map

```
user 1──* test_attempt *──1 test *──* question (via test_question)
user 1──* contribution *──1 question
user 1──* question_report *──1 question
user 1──* resource 1──* resource_vote / bookmark / reading_progress
user 1──* mock_interview_session 1──* mock_interview_answer *──1 question
user 1──* daily_challenge_answer *──1 daily_challenge (one global challenge per date)
admin_user — standalone
test_attempt 1──* user_answer, 1──* test_violation
```

## Migration strategy

Each feature doc owns its entities' EF migration — do NOT create one giant migration up front. The foundation (Phase 0) migrates `user` + `admin_user` only; every feature adds its own migration when picked. This doc is the blueprint that keeps them coherent.
