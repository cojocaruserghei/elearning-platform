# Implementation Plan: Course Management

**Branch**: `feature/course_management` (historical) | **Date**: 2026-12-04, updated 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation, then extended to close the spec's Known Gaps.
**Status: migrated; gap work delivered except T055 (blocked on 008).**

## Summary

Courses are the root aggregate of the platform. Teachers own courses. Admins can create courses for
any active teacher, move a course to another teacher, and restore an archived course. Each course moves
through Draft → Published → Archived, and an empty Draft can be deleted. The feature follows the
standard project layering:
- a rich `Course` entity
- one MediatR handler per use case (8 commands, 2 queries)
- thin FastEndpoints that map each `Error` value to an HTTP status
- an EF Core repository with role-filtered paging
- a read-only React list and details page (management screens are [007](../007-course-management-ui/spec.md))

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`); TypeScript 6 for the frontend

**Primary Dependencies**: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, ASP.NET Identity (`UserManager` for teacher validation); frontend: React 19, React Router 7, TanStack Query 5, i18next

**Storage**: PostgreSQL `Courses` table (migration `20261130222144_AddCourseManagement`), indexed on `TeacherId` and `Status`. `CourseSessions` carries an `xmin` concurrency token (migration `20261204232005_AddCourseSessionConcurrencyToken`).

**Testing**: xUnit + Moq; 27 unit test files with 187 cases (domain, every handler and validator, every endpoint) and 2 PostgreSQL integration test files with 7 cases (Testcontainers)

**Target Platform**: Web API + browser SPA

**Project Type**: Web application

**Layers touched**: Domain, Application, Infrastructure, Api, Web

**Schema change**: Yes, `AddCourseManagement` and `AddCourseSessionConcurrencyToken`

**Size**: about 77 backend source files (~1,870 lines) and 6 frontend files

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1 on 2026-12-05:

- [x] **I. Layers**: Domain has no references. Application declares `ICourseRepository`, `ITeacherValidator` and `ConcurrencyConflictException`; Infrastructure implements them and translates EF's `DbUpdateConcurrencyException`.
- [x] **II. Domain**: sealed `Course` with a private constructor and `private set` properties, `Create(...)` factory, `UpdateDetails`/`Publish`/`Unpublish`/`Archive`/`Restore`/`ReassignTeacher`/`EnsureCanBeDeleted` methods, time passed in.
- [x] **III. Use cases**: every command has Command, Handler, Validator, Result and Error, and returns expected failures as `Result.Failure(...)`. The two queries are a justified exception, see Complexity Tracking.
- [x] **IV. Endpoints**: every endpoint is a sealed FastEndpoints class that maps each `Error` value (403, 404, 400 or 409 ProblemDetails) and throws on an unexpected value.
- [x] **V. Persistence**: `CourseConfiguration`, `CourseSessionConfiguration` and `CourseRepository`; schema changes shipped as migrations.
- [x] **VI. Tests**: every handler, validator, endpoint and domain method has unit tests for its success path and each `Error` value; paging, role filters and the archive race are tested against PostgreSQL.
- [x] **VII. Frontend**: feature folder, query-key factory, `apiClient`, `ProtectedRoute`, i18n keys in `en`, `ro` and `ru`.
- [x] **VIII. Realtime**: not applicable.
- [x] **Quality gates**: format, build, unit, architecture and integration tests, lint and frontend build all pass (checked 2026-12-05).

## Project Structure

### Documentation (this feature)

```text
specs/001-course-management/
├── spec.md          # migrated, updated after the gap work
├── plan.md          # this file
├── tasks.md         # T001–T032 migrated, T033–T075 gap work
└── checklists/      # privacy, security, testing, ux (reviewer-owned)
```

### Source Code

```text
src/EducationPlatform.Domain/
├── Entities/Course.cs
└── Enums/CourseStatus.cs

src/EducationPlatform.Application/
├── Common/Exceptions/ConcurrencyConflictException.cs
├── CourseSessions/Interfaces/ICourseSessionRepository.cs   # + GetByCourseForUpdateAsync (tracked)
└── Courses/
    ├── Interfaces/
    │   ├── ICourseRepository.cs       # AddAsync, GetByIdAsync, HasContentAsync, Remove,
    │   │                              # GetPageAsync(teacherId?, visibleToStudentId?, page, size)
    │   └── ITeacherValidator.cs       # IsActiveTeacherAsync
    └── UseCases/
        ├── Commands/                  # each: Command, Handler, Validator, Result, Error
        │   ├── CreateCourse/
        │   ├── UpdateCourseDetails/
        │   ├── PublishCourse/
        │   ├── UnpublishCourse/
        │   ├── ArchiveCourse/
        │   ├── RestoreCourse/
        │   ├── DeleteCourse/
        │   └── ReassignCourseTeacher/
        └── Queries/
            ├── GetCourseById/         # Query, Handler (returns Course?)
            └── GetCourses/            # Query, Handler, Validator, Result (TotalPages)

src/EducationPlatform.Infrastructure/
├── Persistence/
│   ├── EducationPlatformDbContext.cs            # translates concurrency and unique-key errors
│   ├── Configurations/CourseConfiguration.cs, CourseSessionConfiguration.cs (xmin token)
│   ├── Repositories/CourseRepository.cs, CourseSessionRepository.cs
│   └── Migrations/20261130222144_AddCourseManagement.cs, 20261204232005_AddCourseSessionConcurrencyToken.cs
└── Identity/IdentityTeacherValidator.cs         # active user + Teacher role via UserManager

src/EducationPlatform.Api/Endpoints/Courses/
├── CreateCourseEndpoint.cs, UpdateCourseDetailsEndpoint.cs, ReassignCourseTeacherEndpoint.cs
├── PublishCourseEndpoint.cs, UnpublishCourseEndpoint.cs, ArchiveCourseEndpoint.cs
├── RestoreCourseEndpoint.cs, DeleteCourseEndpoint.cs
├── GetCourseByIdEndpoint.cs, GetCoursesEndpoint.cs
└── DTO/                                         # requests + responses (status serialized as string)

tests/EducationPlatform.UnitTests/
├── Domain/Entities/CourseTests.cs
├── Application/Courses/                         # 16 files: every handler and validator
└── Api/Endpoints/Courses/                       # 10 files: every endpoint

tests/EducationPlatform.IntegrationTests/Courses/
├── CourseArchiveConcurrencyTests.cs             # xmin race, tracked sessions, HasContent/Remove
└── CourseRepositoryTests.cs                     # ordering, paging, teacher and student filters

frontend/education-platform-web/src/
├── features/courses/{api/courses-api.ts, hooks/use-courses.ts, types.ts}
├── pages/{CoursesPage.tsx, CourseDetailsPage.tsx}
├── i18n/locales/{en,ro,ru}/translation.json     # courses.* keys
├── App.tsx                                      # /courses, /courses/:id inside ProtectedRoute
└── components/layout/navigation.ts              # "Courses" for Admin, Teacher, Student
```

**Structure Decision**: the standard four-layer structure from the constitution, with no exceptions.

## Key Technical Decisions

1. **Ownership is checked in handlers, not by policy.** Endpoints only require `TeacherOrAdmin`, and
   each handler compares `course.TeacherId` with `ICurrentUser.UserId`. Admin-only actions (restore,
   reassign) also use the `AdminOnly` policy, and the handler checks the role again.
2. **Hidden courses return 404, not 403.** `GetCourseByIdQueryHandler` returns `null` for courses
   the user can't see, so the endpoint can't tell "missing" from "not allowed".
3. **Role filtering happens in the database.** `GetCoursesQueryHandler` turns the role into a
   `teacherId` or `visibleToStudentId` filter, and `CourseRepository.GetPageAsync` applies it in SQL.
   Students see Published courses plus courses with an Active enrollment (an `EXISTS` on `Enrollments`).
   The single-course view applies the same rule through `IEnrollmentRepository`.
4. **Status rules are checked twice.** Handlers check the status first and return a typed error;
   the entity methods throw as a backstop.
5. **Archive is how a course is retired.** Archived rows are kept, and the teacher foreign key is
   `Restrict`. An Admin can restore an archived course to Draft. The only hard delete is for an empty
   Draft (FR-014a): the handler checks `HasContentAsync`, and the foreign keys from sessions and
   enrollments are `Restrict`, so the database refuses a delete that races with new content.
6. **Archiving and session changes can't both win (FR-006a).** `CourseSession` has an `xmin` row
   version. The archive handler loads the sessions tracked (`GetByCourseForUpdateAsync`), cancels the
   Scheduled ones and archives the course in one save. If a session changed after it was read, the save
   throws `ConcurrencyConflictException` and the handler returns `ConcurrentChange` (409).
7. **Paging is stable.** Courses are ordered by `CreatedAt` descending, then `Id`.
   `TotalPages = ceil(TotalCount / PageSize)`.
8. **The status is sent as a string** (`course.Status.ToString()`), which matches the frontend type
   `'Draft' | 'Published' | 'Archived'`.
9. **Teacher validity is checked through Identity.** `ITeacherValidator` keeps `UserManager` out of
   the Application layer, and both create and reassign use it.

## Delivered Changes (tasks T033–T069)

These closed the spec's Known Gaps 1–7 and 9–14, and most of 15. All routes constrain the ID with `{id:guid}`.

| Use case | Folder under `Application/Courses/UseCases/` | Route | Policy | Errors → HTTP |
|----------|-----------------------------------------------|-------|--------|---------------|
| CreateCourse (changed) | `Commands/CreateCourse/` | `POST /api/courses` | TeacherOrAdmin | `Forbidden` 403; `TeacherRequired`, `TeacherAssignmentNotAllowed`, `InvalidTeacher` 400 ProblemDetails; success 201 with body and `Location` |
| ArchiveCourse (changed) | `Commands/ArchiveCourse/` | `POST /api/courses/{id:guid}/archive` | TeacherOrAdmin | adds `SessionLive` 409 and `ConcurrentChange` 409 |
| RestoreCourse (new) | `Commands/RestoreCourse/` | `POST /api/courses/{id:guid}/restore` | AdminOnly | `Forbidden` 403, `NotFound` 404, `InvalidStatus` 409 |
| DeleteCourse (new) | `Commands/DeleteCourse/` | `DELETE /api/courses/{id:guid}` → 204 | TeacherOrAdmin | `Forbidden` 403, `NotFound` 404, `InvalidStatus` 409, `HasContent` 409 |
| ReassignCourseTeacher (new) | `Commands/ReassignCourseTeacher/` | `PUT /api/courses/{id:guid}/teacher` | AdminOnly | `InvalidTeacher` 400, `Forbidden` 403, `NotFound` 404, `Archived` 409 |
| GetCourses, GetCourseById (changed) | `Queries/` | unchanged | AuthenticatedUser | Students also see courses with an Active enrollment |

**Schema**: migration `AddCourseSessionConcurrencyToken`. Because `xmin` is a system column, EF writes an
`AddColumn` in the migration's C#, but the Npgsql SQL generator skips it: the script is only the history
insert, and no table changes.

**Outside this feature**:
- 003 T042 and T049 (done 2026-12-05): session commands refuse an Archived course with 409 "Course is
  archived.", and a session command that loses the archive race answers 409 `ConcurrentChange` instead of
  500. This closed spec Gap 18.
- A delete that races with a new session or enrollment returns 500 instead of 409 (spec Gap 17).
- Invitations (FR-019, T055) wait on 008. The materials check in `HasContentAsync` waits on 012.

## Complexity Assessment

- **Moderate.** 10 use cases, most with the same authorization and status checks. Outside dependencies
  are the Identity lookup (create, reassign), the session repository (archive) and the enrollment
  repository (student visibility).
- **Duplication.** The "authenticated → load → owner-or-admin → status check" sequence is repeated
  in six command handlers. It hasn't been pulled into shared code yet; this is a possible
  refactoring, not a requirement.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| `GetCourseById` returns `Course?`, and `GetCourses` has no `Error` enum (Principle III) | These are read-only queries whose only failure is "not visible to you". That failure must look exactly like "doesn't exist" (404, Decision 2), and `null` says exactly that. | A `GetCourseByIdError` with a single `NotFound` value adds a type and a Result wrapper but no information. The list can't fail: a user with no role gets an empty page. |
