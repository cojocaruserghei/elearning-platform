# Implementation Plan: Schedule UI

**Branch**: `010-schedule-ui` (not created yet; work continues on `develop`) | **Date**: 2026-12-06 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/010-schedule-ui/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

`/schedule` replaces its placeholder with month and week calendars. They show the caller's Scheduled
(not yet ended) and Live sessions in browser local time, refresh every 60 seconds while visible, and
link each session to its course. Join stays hidden until 004's classroom page exists.

The backend endpoint from 003 (`GET /api/me/course-sessions`) is reused with two backward-compatible
changes:

- `status` may repeat, so the page asks only for Scheduled and Live (research R1).
- Users with both the Teacher and Student roles get taught and attended sessions together, and each
  item says `isTeaching` (research R2).

The calendar is a custom grid built on `Date` and `Intl`, with no new dependency (research R3). Its
date math lives in one pure, unit-tested module (R4–R6).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql; frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next, lucide-react. **No new dependency** (research R3).

**Storage**: PostgreSQL 17. 010 has no schema change.

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), Testcontainers integration tests (`tests/EducationPlatform.IntegrationTests`), NetArchTest; Vitest for the frontend (added by 007)

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application (query, handler, validator, result, DTOs, repository interface), Infrastructure (repository), Api (endpoint and DTOs), Web (new `features/schedule`, `SchedulePage`, route, translations)

**Schema change**: No

**Performance Goals**: SC-001: this week's sessions are visible within 2 s of opening `/schedule`. That means one request of at most 43 days, using the existing `StartsAt` index on `CourseSessions`.

**Constraints**:
- At most 62 days per request (FR-002).
- Times are converted from UTC in the browser (FR-003).
- The page refetches every 60 s only while visible (FR-005).
- Join is hidden until 004's classroom page exists (US2 AC3).

**Scale/Scope**: Students and teachers see a few dozen sessions per range. Admins see every session for up to 43 days. The status filter keeps Completed and Cancelled sessions out of the payload.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**: changes stay in their layers; the repository interface stays in Application, and the EF query in Infrastructure.
- [x] **II. Domain**: no domain change.
- [x] **III. Use cases**: the existing `GetMyCourseSessions` folder is changed in place (Query, Handler, Validator, Result, Error). Role scope and `IsTeaching` are decided in the handler from `ICurrentUser`. `Forbidden` is still returned as a `Result` failure.
- [x] **IV. Endpoints**: `GetMyCourseSessionsEndpoint` stays thin. It maps the repeated `status` to the query and `IsTeaching` to the response, with DTOs in `DTO/`, policy `AuthenticatedUser`, and `Forbidden` → 403.
- [x] **V. Persistence**: one repository method replaces two; no migration.
- [x] **VI. Tests**: handler, validator and endpoint unit tests; repository integration tests; Vitest tests for the calendar math (research R10).
- [x] **VII. Frontend**: `features/schedule/{api,hooks,components}` plus `types.ts`; TanStack Query through `api-client` with a key factory; the route inside `ProtectedRoute`; en, ro and ru keys.
- [x] **VIII. Realtime**: no SignalR or LiveKit change. "Goes Live" is picked up by polling (research R7).
- [x] **Quality gates**: `dotnet format`, the build, the unit, architecture and integration tests, and `npm run lint`, `npm run build` and `npm run test`.

**Post-design re-check (after Phase 1)**: still passes. The contract change is additive: one new
response field, and a query parameter that may now repeat. Both are owned by Backend, which ships first,
and the frontend follows (AGENTS.md, "Backend owns the API contract"). There is nothing to justify in
Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/010-schedule-ui/
├── plan.md                         # This file
├── research.md                     # Phase 0: R1–R10
├── data-model.md                   # Phase 1: changed DTOs and frontend view models
├── quickstart.md                   # Phase 1: validation run
├── contracts/
│   ├── my-course-sessions-api.md   # GET /api/me/course-sessions (changed)
│   └── schedule-page.md            # /schedule page
└── tasks.md                        # Phase 2 (/speckit-tasks, not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/CourseSessions/
│   ├── DTO/CourseSessionRange.cs                         # MODIFIED: Status → Statuses
│   ├── DTO/CourseSessionWithCourse.cs                    # MODIFIED: + TeacherId
│   ├── Interfaces/ICourseSessionRepository.cs            # MODIFIED: GetForUserWithCoursesAsync replaces two methods
│   └── UseCases/Queries/GetMyCourseSessions/
│       ├── GetMyCourseSessionsQuery.cs                   # MODIFIED: Statuses
│       ├── GetMyCourseSessionsQueryValidator.cs          # MODIFIED: each status IsInEnum
│       ├── GetMyCourseSessionsQueryHandler.cs            # MODIFIED: role union, IsTeaching
│       ├── GetMyCourseSessionsResult.cs                  # MODIFIED: IReadOnlyList<MyCourseSession>
│       └── MyCourseSession.cs                            # NEW
├── EducationPlatform.Infrastructure/Persistence/Repositories/
│   └── CourseSessionRepository.cs                        # MODIFIED: OR scope, status list, TeacherId
└── EducationPlatform.Api/Endpoints/CourseSessions/
    ├── GetMyCourseSessionsEndpoint.cs                    # MODIFIED
    └── DTO/
        ├── GetMyCourseSessionsRequest.cs                 # MODIFIED: List<CourseSessionStatus>? Status
        └── GetMyCourseSessionsResponse.cs                # MODIFIED: + IsTeaching

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/CourseSessions/GetMyCourseSessionsQueryHandlerTests.cs     # MODIFIED
│   ├── Application/CourseSessions/GetMyCourseSessionsQueryValidatorTests.cs   # NEW
│   └── Api/Endpoints/CourseSessions/GetMyCourseSessionsEndpointTests.cs       # MODIFIED
└── EducationPlatform.IntegrationTests/CourseSessions/CourseSessionRepositoryTests.cs  # MODIFIED

frontend/education-platform-web/src/
├── features/schedule/
│   ├── types.ts                                          # NEW: MySession, GetMySessionsResponse, ScheduleView
│   ├── api/schedule-api.ts                               # NEW: scheduleKeys, getMySessions(from, to)
│   ├── hooks/use-my-sessions.ts                          # NEW: 60 s polling, placeholderData, isShown filter
│   ├── hooks/use-narrow-screen.ts                        # NEW: matchMedia(max-width: 767px)
│   ├── calendar.ts                                       # NEW: ranges, week start, segments, overlap layout
│   ├── calendar.test.ts                                  # NEW
│   ├── classroom-link.ts                                 # NEW: classroomPath() → null until 004's page
│   └── components/
│       ├── ScheduleToolbar.tsx                           # NEW
│       ├── MonthView.tsx                                 # NEW
│       ├── WeekView.tsx                                  # NEW
│       ├── SessionEntry.tsx                              # NEW: labels, Live, Teaching, Join
│       └── ScheduleSkeleton.tsx                          # NEW
├── pages/SchedulePage.tsx                                # NEW: URL state, states, views
├── App.tsx                                               # MODIFIED: /schedule → SchedulePage
└── i18n/locales/{en,ro,ru}/translation.json              # MODIFIED: schedule.*
```

**Structure Decision**:
- **Backend**: changes the existing 003 use case in place instead of adding a second endpoint, so
  there's one way to read "my sessions".
- **Frontend**: a new `schedule` feature folder, because the page belongs to no single course. It reuses
  `CourseSessionStatus` from `features/course-sessions/types.ts` and the formatters in
  `lib/date-time.ts`.
- **Order**: Backend changes the contract first; the frontend follows.

## Complexity Tracking

No constitution violations and no new dependency.
