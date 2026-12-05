# Implementation Plan: Course Sessions

**Branch**: `feature/course_sessions` (historical) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated.**

## Summary

Sessions are scheduled lessons inside a course. The owning teacher or an admin manages them through
6 commands: create, update details, reschedule, start, complete, cancel. There are 2 queries: a
course's sessions, and "my sessions" across all courses. The status moves Scheduled → Live →
Completed, or Scheduled → Cancelled. Starting and completing a session also change the
LiveClassrooms feature: starting creates a `LiveClassroom`, and completing closes it, clears Redis
hand-raises, and sends a SignalR message.

## Technical Context

**Language/Version**: C# on .NET 11

**Primary Dependencies**: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, SignalR (through `IClassroomNotifier`), Redis (through `IClassroomHandRaiseStore`), `ILogger` in the Complete handler (since 2026-12-05)

**Storage**: PostgreSQL `CourseSessions` table (migrations `20261201134614_AddCourseSessions` and `20261205030612_AddCourseSessionLastChangeReason`), indexed on `CourseId` and `StartsAt`

**Testing**: xUnit + Moq + Testcontainers. Unit: 16 files, 187 tests (domain, every handler, validators, every endpoint). Integration: `CourseSessionRepositoryTests` (5) and `CourseSessionArchiveRaceTests` (1) *(as of 2026-12-05; 5 files and 45 tests when migrated)*

**Target Platform**: Web API

**Project Type**: Web application (backend only for this feature)

**Layers touched**: Domain, Application, Infrastructure, Api

**Schema change**: Yes, `AddCourseSessions` and `AddCourseSessionLastChangeReason`

**Size**: 54 source files (~1,870 lines), 5 test files (~1,280 lines)

**Depends on**:
- `ICourseRepository` from 001
- `IEnrollmentRepository` from 002
- `ILiveClassroomRepository` and `IClassroomHandRaiseStore` from LiveClassrooms

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: handlers depend only on Application interfaces. The SignalR hub context is used in Api only.
- [x] **II. Domain**: sealed `CourseSession`, private setters, factory, state methods with `EnsureScheduled` and `ValidateSchedule`, time passed in.
- [x] **III. Use cases**: 8 folders with Command or Query, Handler, Validator, Result, Error. `GetMyCourseSessions` now also has a Validator, and its result uses `Succeeded` (T037, T043).
- [x] **IV. Endpoints**: every error is mapped, and every 409 is ProblemDetails (T035, 2026-12-05). Complete no longer has a side effect in the endpoint (T038).
- [x] **V. Persistence**: configuration, repository with joins, migration.
- [x] **VI. Tests**: every handler and endpoint has tests, plus PostgreSQL tests for the repository (T031–T036, T045, 2026-12-05).
- [ ] **VII. Frontend**: not built (Gap 11).
- [x] **VIII. Realtime**: the hub message goes through `ClassroomHub`, sent by the Complete use case through `IClassroomNotifier` (T038).
- [x] **Quality gates**: pass (checked 2026-12-04).

## Project Structure

### Documentation (this feature)

```text
specs/003-course-sessions/
├── spec.md
├── plan.md
└── tasks.md
```

### Source Code

```text
src/EducationPlatform.Domain/
├── Entities/CourseSession.cs                    # Create, UpdateDetails, Reschedule, Start, Complete, Cancel
└── Enums/CourseSessionStatus.cs

src/EducationPlatform.Application/CourseSessions/
├── DTO/CourseSessionWithCourse.cs
├── Interfaces/ICourseSessionRepository.cs       # AddAsync, GetByIdAsync, GetByCourseAsync,
│                                                # GetAll/ByTeacher/ByStudentWithCoursesAsync
└── UseCases/
    ├── Commands/
    │   ├── CreateCourseSession/                 # returns the session; CourseArchived error
    │   ├── UpdateCourseSessionDetails/
    │   ├── RescheduleCourseSession/
    │   ├── StartCourseSession/                  # + LiveClassroom.Create
    │   ├── CompleteCourseSession/               # + classroom.Close, hand-raise ClearAsync
    │   └── CancelCourseSession/
    └── Queries/
        ├── GetCourseSessions/                   # role + Active-enrollment check
        └── GetMyCourseSessions/                 # role-scoped, unpaged

src/EducationPlatform.Infrastructure/Persistence/
├── Configurations/CourseSessionConfiguration.cs
├── Repositories/CourseSessionRepository.cs      # LINQ joins to Courses; Enrollments.Any for students
└── Migrations/20261201134614_AddCourseSessions.cs

src/EducationPlatform.Api/Endpoints/CourseSessions/
├── CreateCourseSessionEndpoint.cs               # POST   /api/courses/{CourseId}/sessions
├── GetCourseSessionsEndpoint.cs                 # GET    /api/courses/{CourseId}/sessions
├── UpdateCourseSessionDetailsEndpoint.cs        # PUT    .../sessions/{SessionId}
├── RescheduleCourseSessionEndpoint.cs           # PUT    .../sessions/{SessionId}/schedule
├── StartCourseSessionEndpoint.cs                # POST   .../sessions/{SessionId}/start
├── CompleteCourseSessionEndpoint.cs             # POST   .../sessions/{SessionId}/complete (+ SignalR)
├── CancelCourseSessionEndpoint.cs               # DELETE .../sessions/{SessionId}
├── GetMyCourseSessionsEndpoint.cs               # GET    /api/me/course-sessions
└── DTO/

tests/EducationPlatform.UnitTests/
├── Domain/Entities/CourseSessionTests.cs        # 18
├── Application/CourseSessions/                  # Create 8, GetCourseSessions 11
└── Api/Endpoints/CourseSessions/                # Create 4, GetCourseSessions 4
```

**Structure Decision**: the standard four-layer structure. Session routes sit under their course,
and each handler checks that the session belongs to that course.

## Key Technical Decisions (as found)

1. **Every action goes through the course.** Commands take `(CourseId, SessionId)`. The handler loads
   the course for the ownership check, then the session, then confirms `session.CourseId ==
   CourseId`. A mismatch returns 404, so sessions can't be reached through another course's URL.
2. **Commands return no data.** Every command except Create returns `Succeeded` + `Error` only, and
   the endpoints answer 204.
3. **Starting a session creates its classroom.** `StartCourseSessionCommandHandler` adds a
   `LiveClassroom` in the same unit of work, so both are saved together.
4. **Completing a session has three side effects:**
   - The classroom is closed in the same database save.
   - Redis hand-raises are cleared after the save.
   - The handler sends `ClassroomClosed` through `IClassroomNotifier` after the save *(moved from the
     endpoint, T038)*. The last two are best effort: failures are logged, and the request still succeeds.
5. **Student access depends on enrollment.** `GetCourseSessions` checks for an Active enrollment.
   `GetByStudentWithCoursesAsync` uses an `Enrollments.Any(... Active)` subquery.
6. **Lists are ordered by time.** All lists sort by `StartsAt` ascending, backed by the `StartsAt`
   index.
7. ~~Course status is checked only on create.~~ Every command checks it since T042 (2026-12-05).

### Added on 2026-12-05

8. **Time rules.** The create and reschedule validators take `TimeProvider` and refuse a past start (400).
   `CourseSession.IsInStartWindow` decides Start; outside it the handler returns `OutsideStartWindow`
   (409).
9. **Overlap is a repository query.** `HasOverlappingSessionAsync` joins the teacher's courses and uses
   half-open ranges, so back-to-back sessions pass. It checks the course's teacher, not the caller.
10. **"My sessions" takes a range.** `CourseSessionRange` goes to each role's repository method; the
    projection joins Identity for the teacher name and the open `LiveClassroom` while Live.
11. **The change reason is optional in the domain.** Use cases require it through validators; archiving a
    course (001) cancels sessions without one.

## Complexity Assessment

- **Moderate.** 8 use cases, 4 states, and links to three other features (Courses, Enrollments,
  LiveClassrooms).
- **Duplication.** Five command handlers repeat the same sequence: check the user, load the course,
  check owner-or-admin, load the session, check it belongs to the course, check its status. It could
  be shared.
- **Risk.** Start and Complete touch the database, Redis and SignalR. They have handler tests, and Start
  has a PostgreSQL test (since 2026-12-05).

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| ~~SignalR broadcast in `CompleteCourseSessionEndpoint` instead of the use case~~ | Resolved 2026-12-05 by `IClassroomNotifier` (T038) | — |
| ~~Bare 409 without ProblemDetails (Principle IV)~~ | Resolved 2026-12-05 (T035) | — |
