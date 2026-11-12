# Design decisions and trade-offs

This is the short “why we built it this way” document. It is intended for code review, viva prep, and onboarding. It records deliberate trade-offs — not features we forgot.

## Student identity is nickname + session token

**Decision:** students do not create accounts. The first visit creates a nickname and a high-entropy session token stored in browser localStorage; the API receives it as `X-Session-Token`.

**Why:** campus-placement tools are often used from shared/lab machines, and account creation adds friction without improving the core learning journey. The project is a semester mini-project, so the identity layer stays invisible.

**Trade-off:** clearing localStorage or switching devices loses access to history. The leaderboard is not tamper-proof; nickname identity is casual, not competitive integrity.

**What we would need to harden it:** real accounts, server-side sessions/refresh tokens, account recovery, abuse prevention, and support/deletion workflows.

## Admin access is separate JWT auth

**Decision:** admins use a seeded `admin_user` and JWT bearer tokens. Student session tokens are not accepted for admin routes.

**Why:** questions, reports, and seed operations must be controlled without forcing student registration.

**Trade-off:** a small admin credential is less comfortable than a full identity provider, but it is the right scope for a 2-person semester build. The password and JWT secret must come from environment configuration only.

## User code is executed by an external sandbox

**Decision:** coding answers are sent to an OnlineCompiler/Piston-compatible execution service, with Wandbox fallback. User code is not executed inside the API process or on the project’s own database server.

**Why:** running arbitrary student code safely would require a real sandbox, resource isolation, process limits, monitoring, and incident response — far outside the semester scope.

**Trade-off:** execution availability, latency, and rate limits are controlled by third parties. The service handles failures by retrying where appropriate and returning a non-punishing `CODE_EXECUTION_UNAVAILABLE` response when infrastructure fails.

**What we would need for production:** self-hosted sandbox workers, network isolation, queueing, resource quotas, image patching, abuse monitoring, and SLAs.

## Tests are frozen at creation

**Decision:** the backend selects a random set of approved questions once, writes `test_question`, and keeps that selection frozen for the test instance.

**Why:** users must get the same questions after refresh/crash recovery. A test that changes between page loads would be unfair and impossible to grade consistently.

**Trade-off:** a created test cannot transparently adapt to newly approved questions. That is acceptable because tests are instances of a frozen exam, not live queries.

## Scoring is weighted, not flat

**Decision:** MCQ questions earn 10/20/30 and coding questions earn 20/40/60 for easy/medium/hard. Coding receives proportional credit by passed test cases.

**Why:** flat `1`-point scoring made a hard coding solve indistinguishable from an easy MCQ. Weighted points reward difficulty and give partial credit for partially correct code.

**Trade-off:** total points are not directly comparable to old historical attempt scores. Leaderboard ranking uses the new weighted totals and average accuracy as the accuracy tie-breaker.

## Leaderboard ranks submitted, non-flagged attempts

**Decision:** only submitted attempts appear. Strict-mode flagged attempts are excluded. Ranking sorts by weighted score, average accuracy, then earlier last submission.

**Why:** otherwise the board would reward incomplete/cheated runs and ties would look random.

**Trade-off:** the no-login identity model means “top student” is an engagement signal, not verified competitive integrity. This is a demo/learning leaderboard, not a cheat-proof contest system.

## Strict mode is deterrence, not anti-cheat security

**Decision:** strict tests use fullscreen, tab-switch detection, copy/paste blocking, right-click blocking, violation logging, and flagging after 3 violations.

**Why:** browser proctoring catches casual distraction and makes behavior visible. It is the right level of friction for a placement-prep classroom setting.

**Trade-off:** a sufficiently determined user can bypass these browser APIs. We may log and flag suspicious behavior; we cannot honestly promise prevention.

**What we would need for stronger proctoring:** controlled lab machines, locked-down browsers/kiosk mode, identity verification, and human proctoring.

## PostgreSQL with JSONB and snake_case

**Decision:** question topics/test cases/report metadata are stored as JSONB, tables use snake_case, enums are strings, and join tables use composite natural keys.

**Why:** the project needs flexible payloads and readable queries without introducing a separate document database. JSONB keeps the relational model honest while supporting nested question/code payloads.

**Trade-off:** JSON querying has its own ergonomics and must use the right PostgreSQL operators/functions. The leaderboard topic filter was deliberately corrected to use JSONB containment rather than `LIKE`.

## Public payloads never contain answers

**Decision:** student-facing question APIs omit correct options, explanations, and hidden test cases; those values are only returned after submission through owner-only result endpoints.

**Why:** leaking answers before submit would defeat both assessment and the daily challenge.

**Trade-off:** public and admin/results DTOs cannot be freely interchanged. The test suite should keep a raw-JSON sanitization contract test so this does not regress silently.

## Docs are team contracts

**Decision:** `docs/features.md` is the working pick board; individual feature docs record contracts, DB expectations, acceptance criteria, and known deviations.

**Why:** in a two-person project, undocumented architecture knowledge becomes duplicated work and merge conflicts. Docs are not decoration — they are how the team coordinates.

**Trade-off:** docs can drift. When implementation changes, the doc must change in the same commit.

## Explicitly deferred

- **Community Contributions** — cut for the semester; it adds moderation burden and little demo value.
- **Mock Interviews** — useful placement framing, but only after the existing loop is demo-safe.
- **Student OAuth/accounts** — unnecessary complexity for the demo and the current identity model.
- **Real anti-cheat** — dishonest to claim; outside scope.
- **Self-hosted code execution** — major ops/security commitment, not worth it for the semester.

## Rate limiting protects shared infrastructure

**Decision:** session creation is limited per IP and code execution/submission endpoints are limited per session.

**Why:** the app uses a no-login identity and external execution APIs; without limits, anonymous traffic could farm sessions or spend the execution quota.

**Trade-off:** legitimate bursts can be rejected temporarily. The limits are intentionally small and conservative for a semester demo; production would need per-user policies, observability, and tuning.
