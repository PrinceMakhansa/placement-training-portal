# Current Task: Phase 1 — Question Bank + Admin Panel

## Status: Done ✅ (113/113 backend tests passing, frontend built and linted clean)

Built end-to-end per `docs/features/question-bank.md` and `docs/superpowers/specs/2026-10-06-question-bank-design.md`.

## Backend
- [x] `Question` domain entity + EF Core migration `AddQuestionEntity` + snake_case PostgreSQL schema
- [x] Seed catalog (`SeedQuestionsCatalog`) with 38 verified placement questions across all 7 topics
- [x] Startup `QuestionSeeder` service (idempotent, registers in DI)
- [x] Admin JWT Authentication (`POST /api/v1/auth/login`, BCrypt password verification, HMAC-SHA256 tokens)
- [x] `SessionTokenMiddleware` bypass for `/api/v1/auth/*` and `/api/v1/admin/*`
- [x] Public sanitized questions API (`GET /api/v1/questions` with filters and pagination; zero leak of correct answers or non-sample test cases)
- [x] Admin Question Management API (`GET`, `POST`, `PUT`, `DELETE /api/v1/admin/questions` with polymorphic type validation)
- [x] Admin Bulk JSON Import API (`POST /api/v1/admin/questions/bulk` with per-row failure reporting)
- [x] 113/113 backend unit & integration tests passing

## Frontend
- [x] Public `/questions` catalog with search, topic/difficulty/type filters, pagination, and question cards
- [x] Admin authentication store (`useAdminStore`) with JWT localStorage persistence and Axios Bearer interceptor
- [x] `/admin/login` page with authentication and redirection
- [x] `/admin/questions` dashboard with management table, search, filters, and delete confirmation dialog
- [x] Polymorphic `QuestionForm` supporting MCQ, Coding, and Interview Prompt shapes
- [x] `BulkImportDialog` supporting JSON file upload or raw JSON paste with row error feedback
- [x] Vite build and oxlint clean (0 errors, 0 warnings)

## Next Available Features
Unblocked on the pick board:
1. `resource-library` (independent parallel track)
2. `test-config` (unblocked by question-bank)
3. `daily-challenge` (unblocked by question-bank)
4. `contributions` (unblocked by question-bank)
5. `question-reports` (unblocked by question-bank)
6. `mock-interviews` (unblocked by question-bank)
