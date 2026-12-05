# Implementation Plan: Course Management UI

**Branch**: `007-course-management-ui` (not created yet; repository convention: `feature/course_management_ui`) | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/007-course-management-ui/spec.md`

## Summary

Teachers and Admins get a UI for the course work they can only do through the API today:
- create a course (title and Markdown description; Admins also pick the teacher)
- edit it, publish, unpublish, archive, and (Admin) restore it
- delete a Draft with no content
- plan, edit, reschedule, cancel, start and complete sessions
- see the roster, remove a student and lift a block

`/courses/:id` shows a management view with tabs to the owner and Admins, and a read-only student view
to everyone else.

The backend changes are small: one new AdminOnly endpoint, `GET /api/users/teachers`, for the Admin's
teacher picker. Every other call already exists (001, 002, 003).

The Invitations, Materials and FAQ tabs are not built, because 008 and 012 have no backend yet (research
R1). This plan also adds the frontend's first test runner, Vitest, to cover the Markdown safety check
(SC-003) and the error-message mapping (SC-002).

See [research.md](./research.md) for each decision.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**:
- Backend (no new packages): ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, ASP.NET
  Identity
- Frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next, react-markdown
  (from 006), lucide-react
- **New (dev only)**: `vitest`, `@testing-library/react`, `@testing-library/jest-dom`, `jsdom`
  (research R11)

**Storage**: PostgreSQL 17. No schema change.

**Testing**:
- xUnit + Moq (`tests/EducationPlatform.UnitTests`) for the new query, validator and endpoint
- Testcontainers PostgreSQL integration test for the teacher filter (`tests/EducationPlatform.IntegrationTests`)
- NetArchTest stays green
- **New**: Vitest unit tests in the frontend (research R11)

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Api (one query and one endpoint); Web (most of the work). Domain and
Infrastructure are unchanged.

**Schema change**: No.

**Performance Goals**: No new server-side load beyond the teacher search (one paged query). Pages show
skeletons while loading; mutations refresh only the affected query keys (research R12). SC-001: create a
course and plan its first session in under 2 minutes.

**Constraints**:
- Client validation matches the API limits (FR-004): title 1–200 after trimming, description at most
  4000 characters of Markdown source; session title, description and reason per 003
- Times entered and shown in browser local time, sent as UTC (FR-008)
- Every API failure shows a translated message (SC-002)
- Markdown never renders raw HTML (SC-003)
- No new runtime npm dependency

**Scale/Scope**:
- 1 new endpoint
- 3 routes (`/courses`, `/courses/new`, `/courses/:id`), 2 new pages, 1 changed page
- 3 management tabs, about 15 components, 3 shared UI components (toast, confirm dialog, Markdown editor)
- about 120 new translation keys in en, ro and ru

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**: `ListTeachers` lives in Application and uses the existing `IIdentityService`
  interface. The endpoint is in Api. No new project references.
- [x] **II. Domain**: no entity changes.
- [x] **III. Use cases**: `Identity/UseCases/Queries/ListTeachers/` has Query, Handler, Validator, Result
  and Error (`Forbidden`). `ICurrentUser` is injected for the Admin check; nothing is thrown for an
  expected failure.
- [x] **IV. Endpoints**: one sealed `ListTeachersEndpoint` with DTOs in `Users/DTO/`, policy `AdminOnly`,
  `Forbidden` → 403, any other error → `InvalidOperationException`.
- [x] **V. Persistence**: no change. The query reuses `IIdentityService.ListAsync`.
- [x] **VI. Tests**: unit tests for the handler (success, `Forbidden`), the validator and the endpoint;
  one integration test that only Active users in the Teacher role are listed.
- [x] **VII. Frontend**:
  - Code stays in `features/courses`, `features/course-sessions`, `features/enrollments` and
    `features/users`, each with `api/`, `hooks/`, `components/` and `types.ts`.
  - Every call goes through `api-client` with query-key factories.
  - `/courses/new` uses `RoleProtectedRoute`; `/courses/:id` stays inside `ProtectedRoute` and picks the
    view by ownership.
  - All new text is in en, ro and ru.
- [x] **VIII. Realtime**: not touched. Start and Complete use the existing session endpoints; no
  SignalR or LiveKit changes.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, architecture and integration tests,
  `npm run lint`, `npm run build`, and the new `npm run test`.

**Result**: pass, with one justified exception (Complexity Tracking).

**Re-check after Phase 1 design**: still a pass.
- The data model adds no entities; it only lists the frontend view models.
- The contract adds one endpoint and reuses the existing ones unchanged.
- The test runner is a dev dependency and doesn't ship to the browser.

## Project Structure

### Documentation (this feature)

```text
specs/007-course-management-ui/
├── spec.md              # Feature spec (input)
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R15
├── data-model.md        # Phase 1: view models, validation, action rules
├── quickstart.md        # Phase 1: end-to-end validation guide
├── contracts/
│   └── course-management-api.md   # Phase 1: new endpoint, reused endpoints, error mapping, routes
├── checklists/          # Reviewer-owned (security, testing, ux)
└── tasks.md             # Phase 2 (/speckit-tasks; not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   └── Identity/
│       ├── DTO/TeacherOption.cs                                          # NEW (Id, DisplayName)
│       └── UseCases/Queries/ListTeachers/
│           ├── ListTeachersQuery.cs                                      # NEW
│           ├── ListTeachersQueryHandler.cs                               # NEW (R2)
│           ├── ListTeachersQueryValidator.cs                             # NEW
│           ├── ListTeachersResult.cs                                     # NEW
│           └── ListTeachersError.cs                                      # NEW (Forbidden)
└── EducationPlatform.Api/
    └── Endpoints/Users/
        ├── ListTeachersEndpoint.cs                                       # NEW
        └── DTO/
            ├── ListTeachersRequest.cs                                    # NEW (search, page, pageSize)
            └── TeacherListResponse.cs                                    # NEW

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/Identity/ListTeachersQueryHandlerTests.cs             # NEW
│   ├── Application/Identity/ListTeachersQueryValidatorTests.cs           # NEW
│   └── Api/Endpoints/Users/ListTeachersEndpointTests.cs                  # NEW
└── EducationPlatform.IntegrationTests/
    └── Identity/ListTeachersTests.cs                                     # NEW

frontend/education-platform-web/
├── package.json                                                          # MODIFIED (vitest etc., "test" script)
├── vite.config.ts                                                        # MODIFIED (test: jsdom, setup file)
└── src/
    ├── test/setup.ts                                                     # NEW (jest-dom matchers)
    ├── App.tsx                                                           # MODIFIED (/courses/new, CoursePage)
    ├── main.tsx                                                          # MODIFIED (ToastProvider)
    ├── lib/
    │   ├── date-time.ts                                                  # NEW (moved from catalog/format.ts, R7)
    │   ├── problem-messages.ts                                           # NEW (R3)
    │   └── *.test.ts                                                     # NEW
    ├── components/ui/
    │   ├── Toast.tsx                                                     # NEW (ToastProvider, useToast; R5)
    │   ├── ConfirmDialog.tsx                                             # NEW (R6)
    │   ├── MarkdownEditor.tsx                                            # NEW (R4)
    │   ├── CharacterCounter.tsx                                          # NEW
    │   ├── StatusBadge.tsx                                               # NEW
    │   └── MarkdownContent.test.tsx                                      # NEW (SC-003)
    ├── features/
    │   ├── courses/
    │   │   ├── types.ts                                                  # MODIFIED (request types)
    │   │   ├── api/courses-api.ts                                        # MODIFIED (create, update, status, delete)
    │   │   ├── hooks/use-courses.ts                                      # MODIFIED (keys unchanged)
    │   │   ├── hooks/use-course-mutations.ts                             # NEW
    │   │   ├── course-actions.ts (+ .test.ts)                            # NEW (R14)
    │   │   ├── course-validation.ts (+ .test.ts)                         # NEW (FR-004)
    │   │   └── components/
    │   │       ├── CourseForm.tsx                                        # NEW (create + details tab)
    │   │       ├── TeacherPicker.tsx                                     # NEW (R15)
    │   │       ├── CourseCard.tsx                                        # NEW (badge, Delete on Draft)
    │   │       ├── CourseStatusActions.tsx                               # NEW
    │   │       ├── CourseManagementView.tsx                              # NEW (tabs)
    │   │       ├── CourseDetailsTab.tsx                                  # NEW
    │   │       └── CourseStudentView.tsx                                 # NEW (replaces CourseDetailsPage body)
    │   ├── course-sessions/                                              # NEW feature folder
    │   │   ├── types.ts
    │   │   ├── api/course-sessions-api.ts
    │   │   ├── hooks/use-course-sessions.ts (+ courseSessionsQueryKeys)
    │   │   ├── hooks/use-course-session-mutations.ts
    │   │   ├── session-actions.ts (+ .test.ts)                           # R13
    │   │   └── components/
    │   │       ├── SessionsTab.tsx
    │   │       ├── SessionForm.tsx                                       # plan + edit details
    │   │       ├── RescheduleSessionDialog.tsx
    │   │       └── CancelSessionDialog.tsx
    │   ├── enrollments/
    │   │   ├── types.ts                                                  # MODIFIED (roster types)
    │   │   ├── api/enrollments-api.ts                                    # MODIFIED (roster, remove, unblock)
    │   │   ├── hooks/use-course-roster.ts                                # NEW
    │   │   ├── hooks/use-roster-mutations.ts                             # NEW
    │   │   └── components/StudentsTab.tsx                                # NEW
    │   ├── users/                                                        # NEW feature folder
    │   │   ├── types.ts
    │   │   ├── api/users-api.ts                                          # listTeachers
    │   │   └── hooks/use-teachers.ts
    │   └── catalog/format.ts                                             # MODIFIED (re-export from lib/date-time)
    ├── pages/
    │   ├── CoursesPage.tsx                                               # MODIFIED (New course, cards, toast)
    │   ├── CreateCoursePage.tsx                                          # NEW
    │   ├── CoursePage.tsx                                                # NEW (picks view, R9)
    │   └── CourseDetailsPage.tsx                                         # REMOVED (replaced by CoursePage)
    └── i18n/locales/{en,ro,ru}/translation.json                          # MODIFIED
```

**Structure Decision**:
- Backend: one read-only query in the existing `Identity` feature, because users and roles live there.
  No Infrastructure change.
- Frontend: course work stays in `features/courses`. Sessions get their own `features/course-sessions`
  folder, matching the backend's `CourseSessions` feature. The roster goes in the existing
  `features/enrollments`. The teacher list goes in a new `features/users`, which 014 will extend.
- Toast, confirm dialog, Markdown editor, counter and status badge are shared UI, so they go in
  `components/ui/`. Date formatting and error mapping are shared infrastructure, so they go in `lib/`.
- **Agent hand-off (AGENTS.md)**: Backend delivers `GET /api/users/teachers` first, against
  [contracts/course-management-api.md](./contracts/course-management-api.md). Frontend builds against
  that contract and the existing endpoints. The new dev dependencies are Frontend's to add.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New frontend test framework (Vitest, Testing Library, jsdom; dev dependencies only). The constitution records "no frontend test framework" as a gap and asks that adding one be a deliberate decision. | SC-003 requires the Markdown safety rule to be **tested**. SC-002 and FR-004 rely on mapping and validation logic that can break silently. | Manual checks don't meet "tested". Playwright needs the whole stack running and is a larger step; it can come later on top of this. |
