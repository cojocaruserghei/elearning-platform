# Implementation Plan: Course Management

**Branch**: `feature/course_management` (historical) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated.**

## Summary

Courses are the root aggregate of the platform. Teachers own courses. Admins can create courses for
any active teacher. Each course moves through Draft → Published → Archived. The feature follows the
standard project layering:
- a rich `Course` entity
- one MediatR handler per use case (5 commands, 2 queries)
- thin FastEndpoints that map each `Error` value to an HTTP status
- an EF Core repository with role-filtered paging
- a read-only React list and details page

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`); TypeScript 6 for the frontend

**Primary Dependencies**: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, ASP.NET Identity (`UserManager` for teacher validation); frontend: React 19, React Router 7, TanStack Query 5, i18next

**Storage**: PostgreSQL `Courses` table (migration `20261130222144_AddCourseManagement`), indexed on `TeacherId` and `Status`

**Testing**: xUnit + Moq; 12 test files, 92 tests (domain, handlers, validators, 3 endpoints)

**Target Platform**: Web API + browser SPA

**Project Type**: Web application

**Layers touched**: Domain, Application, Infrastructure, Api, Web

**Schema change**: Yes, `AddCourseManagement`

**Size**: about 47 backend source files (~1,460 lines) and 6 frontend files

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: Domain has no references. Application declares `ICourseRepository` and `ITeacherValidator`; Infrastructure implements them.
- [x] **II. Domain**: sealed `Course` with a private constructor and `private set` properties, `Create(...)` factory, `UpdateDetails`/`Publish`/`Unpublish`/`Archive` methods, time passed in.
- [ ] **III. Use cases**: the folder layout matches, but **CreateCourse uses a `string` error instead of an `Error` enum** (spec Gap 1). Also, `GetCourseById` returns `Course?` and `GetCourses` returns a result with no error. That exception is justified in Complexity Tracking.
- [ ] **IV. Endpoints**: Publish, Unpublish, Archive and Update map every error. **Create maps every failure to a bare 400** (Gap 1).
- [x] **V. Persistence**: `CourseConfiguration` and `CourseRepository`, schema shipped as a migration.
- [ ] **VI. Tests**: domain and command handlers are well covered. **The list handler and 4 of 7 endpoints have no tests** (Gaps 2–4).
- [x] **VII. Frontend**: feature folder, query-key factory, `apiClient`, `ProtectedRoute`, i18n keys. ro/ru are incomplete, but that is a known project-wide gap.
- [x] **VIII. Realtime**: not applicable.
- [x] **Quality gates**: build, unit tests, architecture tests, format and lint all pass (checked 2026-12-04).

## Project Structure

### Documentation (this feature)

```text
specs/001-course-management/
├── spec.md     # migrated
├── plan.md     # this file
└── tasks.md    # all tasks complete, plus open gap tasks
```

### Source Code

```text
src/EducationPlatform.Domain/
├── Entities/Course.cs
└── Enums/CourseStatus.cs

src/EducationPlatform.Application/Courses/
├── Interfaces/
│   ├── ICourseRepository.cs          # AddAsync, GetByIdAsync, GetPageAsync(teacherId?, status?, page, size)
│   └── ITeacherValidator.cs          # IsActiveTeacherAsync
└── UseCases/
    ├── Commands/
    │   ├── CreateCourse/              # Command, Handler, Validator, Result (string error)
    │   ├── UpdateCourseDetails/       # Command, Handler, Validator, Result, Error
    │   ├── PublishCourse/             # Command, Handler, Validator, Result, Error
    │   ├── UnpublishCourse/           # Command, Handler, Result, Error
    │   └── ArchiveCourse/             # Command, Handler, Result, Error
    └── Queries/
        ├── GetCourseById/             # Query, Handler (returns Course?)
        └── GetCourses/                # Query, Handler, Validator, Result (TotalPages)

src/EducationPlatform.Infrastructure/
├── Persistence/
│   ├── Configurations/CourseConfiguration.cs
│   ├── Repositories/CourseRepository.cs
│   └── Migrations/20261130222144_AddCourseManagement.cs
└── Identity/IdentityTeacherValidator.cs   # active user + Teacher role via UserManager

src/EducationPlatform.Api/Endpoints/Courses/
├── CreateCourseEndpoint.cs, UpdateCourseDetailsEndpoint.cs
├── PublishCourseEndpoint.cs, UnpublishCourseEndpoint.cs, ArchiveCourseEndpoint.cs
├── GetCourseByIdEndpoint.cs, GetCoursesEndpoint.cs
└── DTO/                               # requests + responses (status serialized as string)

tests/EducationPlatform.UnitTests/
├── Domain/Entities/CourseTests.cs
├── Application/Courses/               # 9 files: handlers + validators
└── Api/Endpoints/Courses/             # Archive, Publish, Unpublish endpoint tests

frontend/education-platform-web/src/
├── features/courses/{api/courses-api.ts, hooks/use-courses.ts, types.ts}
├── pages/{CoursesPage.tsx, CourseDetailsPage.tsx}
├── App.tsx                            # /courses, /courses/:id inside ProtectedRoute
└── components/layout/navigation.ts    # "Courses" for Admin, Teacher, Student
```

**Structure Decision**: the standard four-layer structure from the constitution, with no exceptions.

## Key Technical Decisions (as found)

1. **Ownership is checked in handlers, not by policy.** Endpoints only require `TeacherOrAdmin`, and
   each handler compares `course.TeacherId` with `ICurrentUser.UserId`. This is the pattern the
   constitution requires.
2. **Hidden courses return 404, not 403.** `GetCourseByIdQueryHandler` returns `null` for courses
   the user can't see, so the endpoint can't tell "missing" from "not allowed".
3. **Role filtering happens in the database.** `GetCoursesQueryHandler` turns the role into
   `teacherId` or `status` filters, and `CourseRepository.GetPageAsync` applies them in SQL.
4. **Status rules are checked twice.** Handlers check the status first and return a typed error;
   the entity methods throw as a backstop.
5. **Archive is how a course is retired.** Archived rows are kept, and the teacher foreign key is
   `Restrict`. Today there is no delete endpoint. The only hard delete planned is for an empty Draft
   (FR-014a, see Planned Changes).
6. **Paging is stable.** Courses are ordered by `CreatedAt` descending, then `Id`.
   `TotalPages = ceil(TotalCount / PageSize)`.
7. **The status is sent as a string** (`course.Status.ToString()`), which matches the frontend type
   `'Draft' | 'Published' | 'Archived'`.
8. **Teacher validity is checked through Identity.** `ITeacherValidator` keeps `UserManager` out of
   the Application layer.

## Planned Changes (open gaps, tasks T033–T075)

These close the spec's Known Gaps 1–16. All routes constrain the ID with `{id:guid}`.

| Use case | Folder under `Application/Courses/UseCases/` | Route | Policy | Errors → HTTP |
|----------|-----------------------------------------------|-------|--------|---------------|
| CreateCourse (changed) | `Commands/CreateCourse/` | `POST /api/courses` | TeacherOrAdmin | `Forbidden` 403; `TeacherRequired`, `TeacherAssignmentNotAllowed`, `InvalidTeacher` 400 ProblemDetails; success 201 with body and `Location` |
| ArchiveCourse (changed) | `Commands/ArchiveCourse/` | `POST /api/courses/{id:guid}/archive` | TeacherOrAdmin | adds `SessionLive` 409 and `ConcurrentChange` 409 |
| RestoreCourse (new) | `Commands/RestoreCourse/` | `POST /api/courses/{id:guid}/restore` | AdminOnly | `Forbidden` 403, `NotFound` 404, `InvalidStatus` 409 |
| DeleteCourse (new) | `Commands/DeleteCourse/` | `DELETE /api/courses/{id:guid}` → 204 | TeacherOrAdmin | `Forbidden` 403, `NotFound` 404, `InvalidStatus` 409, `HasContent` 409 |
| ReassignCourseTeacher (new) | `Commands/ReassignCourseTeacher/` | `PUT /api/courses/{id:guid}/teacher` | AdminOnly | `InvalidTeacher` 400, `Forbidden` 403, `NotFound` 404, `Archived` 409 |
| GetCourses, GetCourseById (changed) | `Queries/` | unchanged | AuthenticatedUser | Students also see courses with an Active enrollment |

**Domain** (`Course.cs`): `Restore(updatedAt)`, which is the only method allowed on an Archived course;
`EnsureCanBeDeleted()`, Draft only; `ReassignTeacher(teacherId, updatedAt)`, not when Archived.

**Repository** (`ICourseRepository`, `CourseRepository`):
- `GetByIdWithSessionsAsync`: tracked, includes `Sessions`. Archive needs it, because
  `ICourseSessionRepository.GetByCourseAsync` is `AsNoTracking`.
- `HasContentAsync`: sessions or enrollments, plus materials once 012 exists.
- `Remove`.
- `GetPageAsync`: the student filter changes from `status` to `visibleToStudentId` (Published, or an Active
  enrollment).

**Archive race (FR-006a)**: a session started while the course is being archived could otherwise leave an
Archived course with a Live session.
- `CourseSession` gets an optimistic concurrency token: PostgreSQL `xmin`, mapped with `IsRowVersion()`.
- `EducationPlatformDbContext.SaveChangesAsync` translates `DbUpdateConcurrencyException` into
  `Application/Common/Exceptions/ConcurrencyConflictException`, as it already does for
  `UniqueConstraintViolationException`.
- The archive handler catches it and returns `ConcurrentChange` (409). Whichever save comes second fails, so
  the two outcomes are "archived with the session Cancelled" or "the session is Live and archiving is refused".

**Schema**: migration `AddCourseSessionConcurrencyToken`. It changes the model snapshot only, because `xmin`
is a system column. There are no table changes.

**Outside this feature**:
- 003 T042 (session commands refuse archived courses) lands with the archive change.
- Until 003 catches `ConcurrencyConflictException`, a session command that loses the race returns 500.
  No data is overwritten.
- Invitations (FR-019) wait on 008. The materials check waits on 012.

## Complexity Assessment

- **Low to moderate.** 7 use cases with identical authorization and status checks. The only
  outside dependency is the Identity lookup on create.
- **Duplication.** The "authenticated → load → owner-or-admin → status check" sequence is repeated
  in four command handlers. It hasn't been pulled into shared code yet; this is a possible
  refactoring, not a requirement.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| `CreateCourseResult` with a `string` error (Principle III) | Not justified. It came before the `Error` enum pattern was adopted. | — tracked as Gap 1 / tasks T037–T039 |
| `GetCourseById` returns `Course?`, and `GetCourses` has no `Error` enum (Principle III) | These are read-only queries whose only failure is "not visible to you". That failure must look exactly like "doesn't exist" (404, Decision 2), and `null` says exactly that. | A `GetCourseByIdError` with a single `NotFound` value adds a type and a Result wrapper but no information. The list can't fail: a user with no role gets an empty page. |
