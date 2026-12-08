# Implementation Plan: "Live Now" Page and Teacher "Students" Page

**Branch**: `018-teacher-live-now-students` (work continues on `develop`) | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/018-teacher-live-now-students/spec.md`

## Summary

Teachers and Students who are not Admins get a "Live Now" page in place of the "Live Classes"
placeholder. It shows their live sessions with Join, and their sessions in the next 7 days grouped by day
with dates and hours. Teachers also get Start on sessions whose start window is open. Teachers who are not
Admins get a real "Students" page: everyone who is or was enrolled in their courses, once per student, with
search, course and status filters, and a link to the profile.

Two read-only endpoints are added:

- `GET /api/me/live-now` (research R1–R3).
- `GET /api/me/students` (research R4–R6).

Nothing is stored and there is no migration. The frontend adds two pages, two feature folders and the new
labels in en, ro and ru (research R7).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**:

- Backend: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql.
- Frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next.
- No new dependency.

**Storage**: PostgreSQL 17, read only for this feature

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`); Vitest + Testing Library in the frontend

**Target Platform**: Web API + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure (repositories), Api, Web. Domain is read only:
`CourseSession.StartWindowLead` is reused.

**Schema change**: No

**Performance Goals**:

- Each endpoint answers in under 500 ms for a teacher with 50 courses and 500 students.
- Students: a page of 20 plus their enrollments takes two queries.
- Live Now: one query per section.

**Constraints**:

- "Now" is server time.
- The page refreshes at least once a minute (SC-004).
- No new push channel.

**Scale/Scope**: up to about 500 students per teacher (SC-006) and about 50 sessions in 7 days.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: queries in Application; EF code (including `ILike`) only in Infrastructure
  repositories; endpoints in Api.
- [x] **II. Domain**: no entity changes; `StartWindowLead` is read, not duplicated.
- [x] **III. Use cases**: `GetMyLiveNow` and `GetTeacherStudents` each get Query, Handler, Validator
  (students), Result and Error. Forbidden is returned, not thrown. `TimeProvider` and `ICurrentUser` are
  injected.
- [x] **IV. Endpoints**: one class each, DTOs in `DTO/`, policies `AuthenticatedUser` and
  `TeacherOrAdmin`, `Forbidden` → 403, and validation → 400.
- [x] **V. Persistence**: new methods on the existing repositories behind their Application interfaces;
  no migration needed.
- [x] **VI. Tests**: handler, validator and endpoint tests planned (research R8).
- [x] **VII. Frontend**: `features/live-now` and `features/students` follow the folder layout; data goes
  through `api-client` and query-key factories; routes keep their guards; keys are added in en, ro and ru.
- [x] **VIII. Realtime**: no hub or LiveKit change; Join uses 017's classroom as is.
- [x] **Quality gates**: format, build, unit and architecture tests, and frontend lint, build and test.

Post-design re-check (after Phase 1): still all pass; nothing in data-model or contracts needs an
exception.

## Project Structure

### Documentation (this feature)

```text
specs/018-teacher-live-now-students/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── live-now-api.md
│   ├── teacher-students-api.md
│   └── ui.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   ├── CourseSessions/
│   │   ├── Interfaces/ICourseSessionRepository.cs                     # MODIFIED: GetLiveNowForUserAsync
│   │   ├── Models/LiveNowSession.cs                                   # NEW read model
│   │   └── UseCases/Queries/GetMyLiveNow/
│   │       ├── GetMyLiveNowQuery.cs                                   # NEW
│   │       ├── GetMyLiveNowQueryHandler.cs                            # NEW
│   │       ├── GetMyLiveNowResult.cs                                  # NEW
│   │       └── GetMyLiveNowError.cs                                   # NEW
│   └── Enrollments/
│       ├── Interfaces/IEnrollmentRepository.cs                        # MODIFIED: GetTeacherStudentsPageAsync
│       ├── DTO/TeacherStudent.cs, TeacherStudentCourse.cs, TeacherStudentFilter.cs   # NEW
│       └── UseCases/Queries/GetTeacherStudents/
│           ├── GetTeacherStudentsQuery.cs                             # NEW
│           ├── GetTeacherStudentsQueryHandler.cs                      # NEW
│           ├── GetTeacherStudentsQueryValidator.cs                    # NEW
│           ├── GetTeacherStudentsResult.cs                            # NEW
│           └── GetTeacherStudentsError.cs                             # NEW
├── EducationPlatform.Infrastructure/
│   └── Persistence/Repositories/
│       ├── CourseSessionRepository.cs                                 # MODIFIED
│       └── EnrollmentRepository.cs                                    # MODIFIED
└── EducationPlatform.Api/
    └── Endpoints/
        ├── CourseSessions/GetMyLiveNowEndpoint.cs                     # NEW
        ├── CourseSessions/DTO/GetMyLiveNowResponse.cs                 # NEW
        ├── Enrollments/GetMyStudentsEndpoint.cs                       # NEW
        └── Enrollments/DTO/GetMyStudentsRequest.cs, GetMyStudentsResponse.cs   # NEW

tests/EducationPlatform.UnitTests/
├── Application/CourseSessions/GetMyLiveNowQueryHandlerTests.cs        # NEW
├── Application/Enrollments/GetTeacherStudentsQueryHandlerTests.cs     # NEW
├── Application/Enrollments/GetTeacherStudentsQueryValidatorTests.cs   # NEW
├── Api/Endpoints/CourseSessions/GetMyLiveNowEndpointTests.cs          # NEW
└── Api/Endpoints/Enrollments/GetMyStudentsEndpointTests.cs            # NEW

frontend/education-platform-web/src/
├── features/live-now/
│   ├── api/live-now-api.ts                                            # NEW
│   ├── hooks/use-live-now.ts, use-start-from-live-now.ts              # NEW
│   ├── components/LiveNowSection.tsx, UpcomingSessions.tsx, UpcomingSessionItem.tsx   # NEW
│   ├── day-groups.ts (+ .test.ts)                                     # NEW
│   └── types.ts                                                       # NEW
├── features/students/
│   ├── api/students-api.ts                                            # NEW
│   ├── hooks/use-my-students.ts                                       # NEW
│   ├── components/StudentsFilters.tsx, StudentRow.tsx                 # NEW
│   └── types.ts                                                       # NEW
├── pages/LiveNowPage.tsx (+ .test.tsx)                                # NEW
├── pages/StudentsPage.tsx (+ .test.tsx)                               # NEW
├── pages/LiveClassesRoute.tsx                                         # MODIFIED: non-Admins get LiveNowPage
├── App.tsx                                                            # MODIFIED: /students renders StudentsPage
├── components/layout/navigation.ts, AppHeader.tsx                     # MODIFIED: "Live Now" label
└── i18n/locales/{en,ro,ru}/translation.json                           # MODIFIED
```

**Structure Decision**:

- The Live Now query lives in `CourseSessions`, next to `GetMyCourseSessions`, whose filter it reuses.
- The students query lives in `Enrollments`, because it is about enrollments and the roster precedent.
  Its endpoint sits in `Endpoints/Enrollments` under the `/api/me/` prefix, as `/api/me/enrollments` does.
- The frontend gets two feature folders: the 016 `live-classes` folder is Admin-specific, and
  `students` is new.

## Complexity Tracking

No violations.
