# Implementation Plan: Admin Navigation, Live Classes and One Courses View

**Branch**: `016-admin-courses-live-classes` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/016-admin-courses-live-classes/spec.md`

## Summary

Admins get one "Courses" list of every course, with title search and status and teacher filters, and no
"Browse courses" or "Students" entries. The "Live classes" placeholder becomes, for Admins, a list of
every live session with Finish (behind a warning) and Join. Join opens a view-only screen where the Admin
watches and reads chat as a hidden observer.

The backend already returns every course to Admins and lets them complete any session. The work is:
- a new Admin-only live-session query (R1, R2);
- a new Admin-only watch command that issues a hidden, subscribe-only LiveKit token (R4);
- search and filters on the existing course list (R6).

Chat on the view-only screen polls the existing chat-history endpoint, so the SignalR hub and its
presence are untouched (R5). No schema change.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, ASP.NET Identity, LiveKit server SDK (`Livekit.Server.Sdk.Dotnet`); frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next, `livekit-client` 2 (already a dependency, used by the recording layout)

**Storage**: PostgreSQL 17; no change

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), NetArchTest; frontend Vitest (`npm test`)

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure, Api, Web. Domain unchanged.

**Schema change**: No

**Performance Goals**: live-session list ≤ 300 ms for 50 live sessions; course list with search and filters keeps today's paging cost (one count + one page query); view-only screen shows video within 10 s (SC-006)

**Constraints**: the watching Admin must never be visible to participants or able to publish (FR-015b, FR-015f); list refresh ≤ 60 s (SC-003); no tokens, URLs or webhook bodies in logs

**Scale/Scope**: tens of concurrent live sessions, thousands of courses; 4 user stories, about 25 backend and 20 frontend files

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: the new query and command are in Application; the `ILIKE` filter and LiveKit grants are in Infrastructure; endpoints are in Api. No new project references.
- [x] **II. Domain**: no entity changes; finishing reuses `CourseSession.Complete` via the existing handler.
- [x] **III. Use cases**: `GetLiveCourseSessions` (Query, Handler, Validator, Result, Error) and `WatchLiveClassroom` (Command, Handler, Validator, Result, Error); `GetCourses`'s validator gains the filter rules. Failures return `Result.Failure`; `ICurrentUser` and `TimeProvider` are injected.
- [x] **IV. Endpoints**: `GetLiveCourseSessionsEndpoint` and `WatchLiveClassroomEndpoint` (`AdminOnly`), DTOs in `DTO/`, every error mapped (404, 403, 409 with ProblemDetails).
- [x] **V. Persistence**: new repository methods behind the existing `ICourseRepository` and `ICourseSessionRepository`; no migration needed.
- [x] **VI. Tests**: unit tests for both handlers, validators, endpoints, observer grants and the course filter (R14).
- [x] **VII. Frontend**: new `features/live-classes` folder; the course filters stay in `features/courses`; HTTP goes through `api-client`; routes are guarded; en/ro/ru keys.
- [x] **VIII. Realtime**: LiveKit changes stay in `Infrastructure/LiveKit`; `ClassroomHub` is untouched.
- [x] **Quality gates**: `dotnet format`, build, unit and architecture tests, `npm run lint`, `npm run build`, `npm test`.

No violations; Complexity Tracking stays empty.

## Project Structure

### Documentation (this feature)

```text
specs/016-admin-courses-live-classes/
├── plan.md              # This file
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── live-sessions-api.md
│   ├── classroom-watch-api.md
│   ├── courses-list-api.md
│   └── admin-ui.md
└── tasks.md             # /speckit-tasks (not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   ├── Courses/
│   │   ├── Interfaces/ICourseRepository.cs                               # MODIFIED: GetPageAsync(CourseListFilter, ...)
│   │   ├── Models/CourseListFilter.cs                                    # NEW
│   │   ├── Models/CourseListItem.cs                                      # NEW: course + teacher display name
│   │   └── UseCases/Queries/GetCourses/
│   │       ├── GetCoursesQuery.cs                                        # MODIFIED: Search, Status, TeacherId
│   │       ├── GetCoursesQueryHandler.cs                                 # MODIFIED
│   │       ├── GetCoursesQueryValidator.cs                               # MODIFIED: filter rules
│   │       └── GetCoursesResult.cs                                       # MODIFIED: CourseListItem
│   ├── CourseSessions/
│   │   ├── Interfaces/ICourseSessionRepository.cs                        # MODIFIED: GetLivePageAsync
│   │   ├── Models/LiveCourseSession.cs                                   # NEW
│   │   └── UseCases/Queries/GetLiveCourseSessions/                       # NEW: Query, Handler, Validator, Result, Error
│   └── LiveClassrooms/
│       ├── Interfaces/IClassroomConnectionTokenProvider.cs               # MODIFIED: GenerateObserverAsync
│       └── UseCases/Commands/WatchLiveClassroom/                         # NEW: Command, Handler, Validator, Result, Error
├── EducationPlatform.Infrastructure/
│   ├── LiveKit/LiveKitMediaPermissions.cs                                # MODIFIED: CreateObserverGrants
│   ├── LiveKit/LiveKitClassroomConnectionTokenProvider.cs                # MODIFIED: GenerateObserverAsync
│   └── Persistence/
│       ├── LikePatterns.cs                                               # NEW: escapes % _ \ for ILIKE
│       └── Repositories/
│           ├── CourseRepository.cs                                       # MODIFIED: filter + teacher name
│           └── CourseSessionRepository.cs                                # MODIFIED: GetLivePageAsync
└── EducationPlatform.Api/
    └── Endpoints/
        ├── Courses/GetCoursesEndpoint.cs                                 # MODIFIED: parse filters, 400s
        ├── Courses/DTO/GetCoursesRequest.cs                              # MODIFIED
        ├── Courses/DTO/CourseListItemResponse.cs                         # MODIFIED: TeacherDisplayName
        ├── CourseSessions/GetLiveCourseSessionsEndpoint.cs               # NEW
        ├── CourseSessions/DTO/GetLiveCourseSessionsRequest.cs            # NEW
        ├── CourseSessions/DTO/GetLiveCourseSessionsResponse.cs           # NEW
        ├── LiveClassrooms/WatchLiveClassroomEndpoint.cs                  # NEW
        └── LiveClassrooms/DTO/WatchLiveClassroomResponse.cs              # NEW

tests/EducationPlatform.UnitTests/
├── Application/Courses/GetCoursesQueryHandlerTests.cs                    # MODIFIED: filters
├── Application/Courses/GetCoursesQueryValidatorTests.cs                   # MODIFIED
├── Application/CourseSessions/GetLiveCourseSessionsQueryHandlerTests.cs  # NEW
├── Application/LiveClassrooms/WatchLiveClassroomCommandHandlerTests.cs   # NEW
├── Infrastructure/LiveKit/LiveKitMediaPermissionsTests.cs                # NEW: observer grants
├── Infrastructure/Persistence/LikePatternsTests.cs                       # NEW
└── Api/Endpoints/
    ├── Courses/GetCoursesEndpointTests.cs                                # MODIFIED
    ├── CourseSessions/GetLiveCourseSessionsEndpointTests.cs              # NEW
    └── LiveClassrooms/WatchLiveClassroomEndpointTests.cs                 # NEW

frontend/education-platform-web/src/
├── components/layout/navigation.ts                                       # MODIFIED: excludedRoles, labelKeyByRole
├── components/layout/visible-navigation.ts (+ .test.ts)                  # NEW: role filter shared by Sidebar and header
├── features/auth/components/RoleProtectedRoute.tsx                       # MODIFIED: deniedRoles
├── features/courses/
│   ├── api/courses-api.ts, types.ts, hooks/use-courses.ts                # MODIFIED: filters, teacherDisplayName
│   ├── components/CourseFilters.tsx                                      # NEW
│   ├── course-filters.ts (+ .test.ts)                                    # NEW: address <-> filters
│   └── components/CourseCard.tsx                                         # MODIFIED: teacher name
├── features/live-classes/                                                # NEW
│   ├── api/live-classes-api.ts
│   ├── hooks/use-live-sessions.ts, use-finish-session.ts, use-watch-classroom.ts, use-classroom-chat.ts
│   ├── components/LiveSessionRow.tsx, FinishSessionDialog.tsx, ObserverStage.tsx, ObserverChat.tsx
│   ├── finish-errors.ts (+ .test.ts)
│   └── types.ts
├── pages/
│   ├── CoursesPage.tsx                                                   # MODIFIED: Admin title + filters
│   ├── CatalogPage.tsx, CatalogCoursePage.tsx                            # MODIFIED: Admin redirect
│   ├── LiveClassesPage.tsx (+ .test.tsx)                                 # NEW
│   └── WatchClassroomPage.tsx                                            # NEW
├── App.tsx                                                               # MODIFIED: routes
└── i18n/locales/{en,ro,ru}/translation.json                              # MODIFIED
```

**Structure Decision**: Backend changes follow the existing feature folders (Courses, CourseSessions,
LiveClassrooms). The live-session list is a CourseSessions query because it lists sessions; watching is a
LiveClassrooms command because it issues a classroom token. The frontend gets a `live-classes` feature
folder for the list and the view-only screen; course filters stay with `courses`.

## Delivery Order

1. **US4 + navigation (frontend only)**: navigation filter, `deniedRoles`, Students redirect.
2. **US1**: course filters (backend, then frontend), Admin title, catalog redirect.
3. **US2**: live-session query and endpoint, Live classes page with Finish.
4. **US3**: observer token, watch endpoint, view-only screen and chat polling.

Each step ships on its own: after step 1 the menu is right; after step 2 Admins have one Courses list;
after step 3 they can see and finish live sessions; step 4 adds watching.

## Complexity Tracking

No violations.

## Post-Design Constitution Re-check

Rechecked after writing data-model.md and contracts: no new entities, no new dependencies, no hub
changes; all gates above still hold.
