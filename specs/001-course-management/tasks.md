---

description: "Task list for Course Management (migrated, with open gaps)"
---

# Tasks: Course Management

**Input**: [spec.md](./spec.md), [plan.md](./plan.md). There is no data-model.md, research.md or contracts/
for this migrated feature: the spec's API Surface and Data & Migrations sections stand in for them.

**Status**: migrated. T001–T032 describe work that is **already done**, rebuilt from the code and git
history. T033 onwards is the **open work**, the gaps the spec lists (Known Gaps 1–16), grouped by user story.

**Tests**: Constitution Principle VI applies. Every new or changed handler, validator, endpoint and domain
method gets unit tests (the success path and each `Error` value). Test tasks come first in each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: **US1** Create · **US2** Lifecycle (publish, unpublish, archive, restore, delete) · **US3** Edit
  details (including teacher reassignment) · **US4** Browse list · **US5** View course
- Short paths: `App/Courses/` = `src/EducationPlatform.Application/Courses/`, `Api/Courses/` =
  `src/EducationPlatform.Api/Endpoints/Courses/`, `UT/` = `tests/EducationPlatform.UnitTests/`

---

# Part A: Completed (migrated)

## Phase 1: Setup

- [x] T001 Courses table and DbSet in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs

## Phase 2: Foundational

- [x] T002 [P] `Course` entity with `Create`, `UpdateDetails`, `Publish`, `Unpublish`, `Archive` in src/EducationPlatform.Domain/Entities/Course.cs
- [x] T003 [P] `CourseStatus` enum (Draft, Published, Archived) in src/EducationPlatform.Domain/Enums/CourseStatus.cs
- [x] T004 [P] Domain tests (16) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTests.cs
- [x] T005 `ICourseRepository` in src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs
- [x] T006 `CourseConfiguration` (lengths, int status, teacher foreign key with Restrict, indexes) in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseConfiguration.cs
- [x] T007 `CourseRepository` with filtered, ordered paging in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs
- [x] T008 Migration src/EducationPlatform.Infrastructure/Persistence/Migrations/20261130222144_AddCourseManagement.cs

## Phase 3: User Story 1 - Create a course (P1)

- [x] T009 [P] [US1] `ITeacherValidator` in src/EducationPlatform.Application/Courses/Interfaces/ITeacherValidator.cs, implemented by src/EducationPlatform.Infrastructure/Identity/IdentityTeacherValidator.cs
- [x] T010 [P] [US1] `CreateCourseCommand`, `CreateCourseResult`, `CreateCourseCommandValidator` in src/EducationPlatform.Application/Courses/UseCases/Commands/CreateCourse/
- [x] T011 [US1] `CreateCourseCommandHandler` (Admin must pick a teacher, Teacher creates for self) in src/EducationPlatform.Application/Courses/UseCases/Commands/CreateCourse/CreateCourseCommandHandler.cs
- [x] T012 [US1] `POST /api/courses` → 201 in src/EducationPlatform.Api/Endpoints/Courses/CreateCourseEndpoint.cs with DTO/CreateCourseRequest.cs and DTO/CreateCourseResponse.cs
- [x] T013 [P] [US1] Handler tests (4) in tests/EducationPlatform.UnitTests/Application/Courses/CreateCourseCommandHandlerTests.cs
- [x] T014 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/Courses/CreateCourseCommandValidatorTests.cs and CourseValidatorsTests.cs

## Phase 4: User Story 2 - Publish, unpublish, archive (P1)

- [x] T015 [P] [US2] Publish: Command, Handler, Validator, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/PublishCourse/
- [x] T016 [P] [US2] Unpublish: Command, Handler, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/UnpublishCourse/
- [x] T017 [P] [US2] Archive: Command, Handler, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/ArchiveCourse/
- [x] T018 [US2] `POST /api/courses/{id}/publish|unpublish|archive` with 404, 403 and 409 ProblemDetails in src/EducationPlatform.Api/Endpoints/Courses/{Publish,Unpublish,Archive}CourseEndpoint.cs
- [x] T019 [P] [US2] Handler tests (Publish 8, Unpublish 9, Archive 9) in tests/EducationPlatform.UnitTests/Application/Courses/
- [x] T020 [P] [US2] Endpoint tests (4 each) in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/

## Phase 5: User Story 3 - Edit details (P2)

- [x] T021 [P] [US3] Command, Validator, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/UpdateCourseDetails/
- [x] T022 [US3] `UpdateCourseDetailsCommandHandler` in src/EducationPlatform.Application/Courses/UseCases/Commands/UpdateCourseDetails/UpdateCourseDetailsCommandHandler.cs
- [x] T023 [US3] `PUT /api/courses/{id}` with 409 when archived in src/EducationPlatform.Api/Endpoints/Courses/UpdateCourseDetailsEndpoint.cs
- [x] T024 [P] [US3] Handler tests (7) in tests/EducationPlatform.UnitTests/Application/Courses/UpdateCourseDetailsCommandHandlerTests.cs

## Phase 6: User Story 4 - Browse courses by role (P1)

- [x] T025 [P] [US4] `GetCoursesQuery`, `GetCoursesResult` (TotalPages), `GetCoursesQueryValidator` (page ≥ 1, size 1–100) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/
- [x] T026 [US4] `GetCoursesQueryHandler` with role filters in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQueryHandler.cs
- [x] T027 [US4] `GET /api/courses` in src/EducationPlatform.Api/Endpoints/Courses/GetCoursesEndpoint.cs
- [x] T028 [P] [US4] Validator tests in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryValidatorTests.cs
- [x] T029 [US4] Frontend: `coursesApi.getCourses`, `useCourses`, `CoursesPage` (paged, loading, error, empty), the `/courses` route and the nav entry in frontend/education-platform-web/src/

## Phase 7: User Story 5 - View a course (P2)

- [x] T030 [US5] `GetCourseByIdQuery` and handler (hidden → null) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseById/
- [x] T031 [US5] `GET /api/courses/{id}` → 404 when null in src/EducationPlatform.Api/Endpoints/Courses/GetCourseByIdEndpoint.cs; handler tests (8) in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseByIdQueryHandlerTests.cs
- [x] T032 [US5] Frontend: `coursesApi.getCourseById`, `useCourse`, `CourseDetailsPage` and the `/courses/:id` route

**Checkpoint**: all five stories are delivered on the API as the code stands today. The frontend covers
US4 and US5 only. Course management screens are a separate feature,
[007-course-management-ui](../007-course-management-ui/spec.md) (Gap 8).

---

# Part B: Open work (Known Gaps)

## Phase 8: Setup

**Purpose**: confirm a green baseline before changing anything.

- [X] T033 Start local services (`docker compose up -d`) and confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit tests, architecture tests, and the PostgreSQL fixture test in tests/EducationPlatform.IntegrationTests/PostgresFixtureTests.cs (Docker must be running)

No foundational phase: each story below changes its own use cases. The two stories that change
`ICourseRepository` (US2 T050, US4 T058) touch the same two files, so do them one after the other.

---

## Phase 9: User Story 1 - Create a course (P1) 🎯 MVP

**Goal**: create-course failures follow the result pattern (Gap 1), so each one gets its own status code and
a ProblemDetails message, and a successful create returns the course in the body (today it returns 201 with
an empty body).

**Independent Test**: As an Admin, `POST /api/courses` without `teacherId` returns 400 with "An administrator
must specify a teacher." As a Teacher, posting a title returns 201 with the Draft course in the body and a
`Location: /api/courses/{id}` header.

### Tests for User Story 1

- [X] T034 [P] [US1] Add handler tests for each `CreateCourseError` value: unauthenticated and a user with neither role → `Forbidden`; Admin without a teacher ID → `TeacherRequired`; Teacher sending any teacher ID, their own included → `TeacherAssignmentNotAllowed`; unknown, inactive or non-Teacher user → `InvalidTeacher` (Gaps 1, 4) in tests/EducationPlatform.UnitTests/Application/Courses/CreateCourseCommandHandlerTests.cs
- [X] T035 [P] [US1] Add endpoint tests: success → 201 with the course in the body and the `Location` header; `Forbidden` → 403; `TeacherRequired`, `TeacherAssignmentNotAllowed` and `InvalidTeacher` → 400 ProblemDetails with the handler's message (Gap 3) in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/CreateCourseEndpointTests.cs
- [X] T036 [P] [US1] Split tests/EducationPlatform.UnitTests/Application/Courses/CourseValidatorsTests.cs into one file per validator: move its `CreateCourse_*` cases into CreateCourseCommandValidatorTests.cs (dropping duplicates), its `UpdateCourseDetails_*` cases into a new UpdateCourseDetailsCommandValidatorTests.cs, and its `GetCourses_*` cases into GetCoursesQueryValidatorTests.cs; then delete CourseValidatorsTests.cs (Gap 7)

### Implementation for User Story 1

- [X] T037 [US1] Add `CreateCourseError` (`Forbidden`, `TeacherRequired`, `TeacherAssignmentNotAllowed`, `InvalidTeacher`) in src/EducationPlatform.Application/Courses/UseCases/Commands/CreateCourse/CreateCourseError.cs, and change `CreateCourseResult` to carry the enum instead of a `string`, like `ArchiveCourseResult` (Gap 1)
- [X] T038 [US1] Return the enum values from src/EducationPlatform.Application/Courses/UseCases/Commands/CreateCourse/CreateCourseCommandHandler.cs (depends on T037)
- [X] T039 [US1] Map each `CreateCourseError` to its status with a ProblemDetails message (FR-013 style) in src/EducationPlatform.Api/Endpoints/Courses/CreateCourseEndpoint.cs, and fix the success path so 201 carries the response body and `Location: /api/courses/{id}` (today `Send.CreatedAtAsync` is given a path instead of an endpoint type, and the body is lost) (depends on T038)

**Checkpoint**: T034 and T035 pass; Constitution Check III and IV are no longer open for Create.

---

## Phase 10: User Story 2 - Publish, unpublish, archive, restore, delete (P1)

**Goal**: archiving respects sessions (FR-006a, Gap 11), an Admin can restore an archived course (FR-007a,
Gap 14), an empty Draft can be deleted (FR-014a, Gap 15), every lifecycle command validates its ID (Gap 5),
and unpublish and archive revoke pending invitations once 008 exists (FR-019, Gap 16).

**Independent Test**: Archive a course with a Live session → 409. Complete the session, add a Scheduled one,
archive → 200 and the Scheduled session is Cancelled. As Admin, `POST /api/courses/{id:guid}/restore` → Draft.
Create a new Draft and `DELETE /api/courses/{id:guid}` → 204; with a session → 409 "Course has content; archive it
instead."

### Tests for User Story 2

- [X] T040 [P] [US2] Validator tests (empty `Id` fails, valid passes) in tests/EducationPlatform.UnitTests/Application/Courses/ArchiveCourseCommandValidatorTests.cs and UnpublishCourseCommandValidatorTests.cs (Gap 5)
- [X] T041 [P] [US2] Archive handler tests: a Live session → `SessionLive` and nothing saved; Scheduled sessions become Cancelled with `updatedAt` from `TimeProvider`; Completed and Cancelled sessions are untouched; one `SaveChangesAsync` call; `SaveChangesAsync` throwing `ConcurrencyConflictException` → `ConcurrentChange` (FR-006a, Gap 11) in tests/EducationPlatform.UnitTests/Application/Courses/ArchiveCourseCommandHandlerTests.cs
- [X] T042 [P] [US2] Domain tests for `Course.Restore` (Archived → Draft and `updatedAt` set; Draft or Published throws) and for the delete guard `Course.EnsureCanBeDeleted` (only Draft) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTests.cs
- [X] T043 [P] [US2] Restore handler tests: Admin restores → Draft; Teacher, even the owner → `Forbidden`; unauthenticated → `Forbidden`; missing → `NotFound`; not Archived → `InvalidStatus`; sessions and enrollments are not touched (FR-007a; holds by construction, since the handler has no session or enrollment dependency, so there is no assertion for it) in tests/EducationPlatform.UnitTests/Application/Courses/RestoreCourseCommandHandlerTests.cs
- [X] T044 [P] [US2] Delete handler tests: owner or Admin deletes an empty Draft; Published or Archived → `InvalidStatus`; has sessions or enrollments → `HasContent`; another teacher → `Forbidden`; missing → `NotFound` (FR-014a) in tests/EducationPlatform.UnitTests/Application/Courses/DeleteCourseCommandHandlerTests.cs

### Implementation for User Story 2

- [X] T045 [P] [US2] Add `ArchiveCourseCommandValidator` and `UnpublishCourseCommandValidator` (`Id` not empty, like `PublishCourseCommandValidator`) in src/EducationPlatform.Application/Courses/UseCases/Commands/ArchiveCourse/ and UnpublishCourse/ (Gap 5)
- [X] T046 [P] [US2] Add an optimistic concurrency token to `CourseSession`: PostgreSQL `xmin` as a shadow property marked `IsRowVersion()` in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseSessionConfiguration.cs, and migration `AddCourseSessionConcurrencyToken` (`xmin` is a system column, so check that its `Up` is empty and only the model snapshot changes). *Done: EF writes an `AddColumn` for `xmin` in C#, but the Npgsql SQL generator skips system columns, so the script is only the history insert (checked with `dotnet ef migrations script`). Covered against PostgreSQL by tests/EducationPlatform.IntegrationTests/Courses/CourseArchiveConcurrencyTests.cs.* In `EducationPlatformDbContext.SaveChangesAsync`, turn `DbUpdateConcurrencyException` into a new `ConcurrencyConflictException` in src/EducationPlatform.Application/Common/Exceptions/ConcurrencyConflictException.cs, the way `UniqueConstraintViolationException` is done, so Application code never references EF (FR-006a race)
- [X] T047 [US2] Archive with sessions: add a tracked `GetByCourseForUpdateAsync` to src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs. Don't use `GetByCourseAsync`: it is `AsNoTracking`, so the cancellations would never be saved. *(Changed during implementation from `ICourseRepository.GetByIdWithSessionsAsync`: `Course.Sessions` is never loaded anywhere else, and the session repository can be mocked in handler tests.)* Add `SessionLive` and `ConcurrentChange` to ArchiveCourseError.cs. In ArchiveCourseCommandHandler.cs return `SessionLive` if any of those sessions is Live, otherwise call `Cancel(now)` on each Scheduled session, then `course.Archive(now)`, then the single save; catch `ConcurrencyConflictException` and return `ConcurrentChange`. All in src/EducationPlatform.Application/Courses/UseCases/Commands/ArchiveCourse/ (FR-006a, BR-003a; depends on T046; land together with 003 T042)
- [X] T048 [US2] Map `SessionLive` → 409 ProblemDetails "Complete the live session before archiving the course." and `ConcurrentChange` → 409 "The course's sessions changed while it was being archived. Try again." in src/EducationPlatform.Api/Endpoints/Courses/ArchiveCourseEndpoint.cs, with a new case in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/ArchiveCourseEndpointTests.cs (depends on T047)
- [X] T049 [US2] Add `Restore(DateTimeOffset updatedAt)` and `EnsureCanBeDeleted()` to src/EducationPlatform.Domain/Entities/Course.cs; `Restore` is the only method allowed on an Archived course (FR-007, FR-007a)
- [X] T050 [US2] Add `HasContentAsync(Guid courseId)` (any session or enrollment; add materials once 012 exists) and `Remove(Course course)` to src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs and implement them in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs (FR-014a)
- [X] T051 [US2] RestoreCourse use case: Command, Validator, Result, Error (`Forbidden`, `NotFound`, `InvalidStatus`), Handler (Admin only, `TimeProvider`) in src/EducationPlatform.Application/Courses/UseCases/Commands/RestoreCourse/ (depends on T049)
- [X] T052 [US2] `POST /api/courses/{id:guid}/restore` with the `AdminOnly` policy, 200 with the course, 403/404/409 ProblemDetails, in src/EducationPlatform.Api/Endpoints/Courses/RestoreCourseEndpoint.cs and DTO/RestoreCourseRequest.cs, with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/RestoreCourseEndpointTests.cs (depends on T051)
- [X] T053 [US2] DeleteCourse use case: Command, Validator, Result, Error (`Forbidden`, `NotFound`, `InvalidStatus`, `HasContent`), Handler (owner or Admin, Draft only, `HasContentAsync` false) in src/EducationPlatform.Application/Courses/UseCases/Commands/DeleteCourse/ (depends on T049, T050)
- [X] T054 [US2] `DELETE /api/courses/{id:guid}` with the `TeacherOrAdmin` policy → 204; `HasContent` and `InvalidStatus` → 409 ProblemDetails "Course has content; archive it instead." / "Only draft courses can be deleted."; 403, 404; in src/EducationPlatform.Api/Endpoints/Courses/DeleteCourseEndpoint.cs and DTO/DeleteCourseRequest.cs, with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/DeleteCourseEndpointTests.cs (depends on T053)
- [ ] T055 [US2] **Blocked on 008.** Revoke every Pending `CourseInvitation` of the course in the same save in src/EducationPlatform.Application/Courses/UseCases/Commands/UnpublishCourse/UnpublishCourseCommandHandler.cs and ArchiveCourse/ArchiveCourseCommandHandler.cs, with handler tests in tests/EducationPlatform.UnitTests/Application/Courses/{Unpublish,Archive}CourseCommandHandlerTests.cs (FR-019, Gap 16)

**Checkpoint**: every transition in the spec's state diagram, restore included, is covered by handler and
endpoint tests (SC-001). Only T055 waits on 008.

---

## Phase 11: User Story 4 - Browse courses by role (P1)

**Goal**: students also see Draft and Archived courses they have an Active enrollment in (FR-009, Gap 13),
and the role filter, paging and ordering are covered by handler, endpoint and PostgreSQL tests (Gaps 2, 3, 10).

**Independent Test**: Enroll a student in a Published course, then unpublish it. The student's
`GET /api/courses` still lists it; another student's list doesn't.

### Tests for User Story 4

- [X] T056 [P] [US4] Add handler tests: Admin → no filters; Teacher → own `teacherId`, every status; Student → Published plus their Active enrollments (passes the student's ID); no recognized role → empty; unauthenticated → empty; `TotalPages` rounds up (SC-002, Gap 2) in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryHandlerTests.cs
- [X] T057 [P] [US4] Endpoint tests: 200 maps items, status as a string, and the paging fields (FR-011) in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetCoursesEndpointTests.cs

### Implementation for User Story 4

- [X] T058 [US4] Replace the `CourseStatus? status` filter of `GetPageAsync` with a `Guid? visibleToStudentId` filter (Published, or an Active `Enrollment` for that student) in src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs (FR-009, Gap 13; after T050, same files)
- [X] T059 [US4] Pass the student's ID instead of `CourseStatus.Published` for Students in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQueryHandler.cs (depends on T058)
- [X] T060 [US4] PostgreSQL tests with `PostgresFixture` and `PostgresCollection`: newest first with `Id` as tie-breaker, page sizes and totals, the teacher filter, and student visibility with Active and Withdrawn enrollments, in tests/EducationPlatform.IntegrationTests/Courses/CourseRepositoryTests.cs (SC-004, Gap 10; depends on T058) *(PostgreSQL orders `uuid` differently from .NET's `Guid.CompareTo`, so the tie-breaker test checks that paging through tied rows is stable and returns each one once, not a fixed order.)*

**Checkpoint**: SC-002 is covered for the list as well as the single course.

---

## Phase 12: User Story 3 - Edit details and reassign the teacher (P2)

**Goal**: the update endpoint is tested (Gap 3), and an Admin can move a course to another active Teacher
(FR-006b, Gap 12).

**Independent Test**: As Admin, `PUT /api/courses/{id:guid}/teacher` with another teacher's ID → 200 and the new
`teacherId`. The previous teacher now gets 404 for the course. An Archived course → 409.

### Tests for User Story 3

- [X] T061 [P] [US3] Endpoint tests: 200 with the trimmed values, 403, 404, 409 for an Archived course in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/UpdateCourseDetailsEndpointTests.cs (Gap 3)
- [X] T062 [P] [US3] Domain tests for `Course.ReassignTeacher` (changes `TeacherId` and `updatedAt`; throws when Archived) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTests.cs (after T042, same file)
- [X] T063 [P] [US3] Reassign handler tests: Admin success; Teacher → `Forbidden`; missing → `NotFound`; Archived → `Archived`; invalid teacher (via `ITeacherValidator`) → `InvalidTeacher`; sessions and enrollments are not touched in tests/EducationPlatform.UnitTests/Application/Courses/ReassignCourseTeacherCommandHandlerTests.cs

### Implementation for User Story 3

- [X] T064 [US3] Add `ReassignTeacher(Guid teacherId, DateTimeOffset updatedAt)` to src/EducationPlatform.Domain/Entities/Course.cs (after T049, same file)
- [X] T065 [US3] ReassignCourseTeacher use case: Command, Validator (`Id` and `TeacherId` not empty), Result, Error (`Forbidden`, `NotFound`, `Archived`, `InvalidTeacher`), Handler (Admin only, `ITeacherValidator.IsActiveTeacherAsync`, `TimeProvider`) in src/EducationPlatform.Application/Courses/UseCases/Commands/ReassignCourseTeacher/ (depends on T064)
- [X] T066 [US3] `PUT /api/courses/{id:guid}/teacher` with the `AdminOnly` policy, 200 with the course, 400 `InvalidTeacher`, 403, 404, 409 `Archived`, in src/EducationPlatform.Api/Endpoints/Courses/ReassignCourseTeacherEndpoint.cs and DTO/ReassignCourseTeacherRequest.cs, with tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/ReassignCourseTeacherEndpointTests.cs (depends on T065)

**Checkpoint**: an Admin can take over the courses of a deactivated teacher without touching the database.

---

## Phase 13: User Story 5 - View a course (P2)

**Goal**: an actively enrolled student can still open a course after it is unpublished or archived (FR-012,
Gap 13), and the endpoint is tested (Gap 3).

**Independent Test**: The student from the US4 test opens `/api/courses/{id:guid}` for the unpublished course → 200.
After withdrawing → 404.

### Tests for User Story 5

- [X] T067 [P] [US5] Add handler tests: Student with an Active enrollment sees a Draft or Archived course; with a Withdrawn enrollment or none → null in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseByIdQueryHandlerTests.cs
- [X] T068 [P] [US5] Endpoint tests: 200 with the mapped course, 404 when the handler returns null in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetCourseByIdEndpointTests.cs

### Implementation for User Story 5

- [X] T069 [US5] For a Student and a course that isn't Published, check `IEnrollmentRepository.GetByCourseAndStudentAsync` for an Active enrollment in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseById/GetCourseByIdQueryHandler.cs (FR-012)

**Checkpoint**: the list (US4) and the single course (US5) apply the same visibility rule.

---

## Phase 14: Polish & Quality Gates

- [X] T070 [P] Seal `UpdateCourseDetailsCommandHandler`, `CreateCourseCommandValidator` and `CourseRepository` in their files under src/EducationPlatform.Application/Courses/UseCases/Commands/ and src/EducationPlatform.Infrastructure/Persistence/Repositories/ (Gap 6). *Also sealed `GetCourseByIdEndpoint`, which the constitution requires and the gap list missed.*
- [X] T071 [P] Add the 13 missing `courses.*` keys (including `title`, `description`, `pagination`, `backToCourses`) to frontend/education-platform-web/src/i18n/locales/ro/translation.json and ru/translation.json (Gap 9)
- [X] T072 Update specs/001-course-management/spec.md (mark fixed Known Gaps, drop "not implemented yet" notes, fix the restore and reassign routes in API Surface, add Delete) and specs/001-course-management/plan.md (Constitution Check III, IV, VI; source tree; test counts)
- [X] T073 Run the gates: `dotnet format EducationPlatform.slnx --verify-no-changes`, `dotnet build EducationPlatform.slnx`, unit tests, architecture tests, and `dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj`
- [X] T074 [P] `npm run lint` and `npm run build` in frontend/education-platform-web (for T071)
- [X] T075 Check the stories' Independent Tests through Swagger against the running API with the seeded Admin, Teacher and Student users *(Done 2026-12-05 with scripted HTTP calls instead of Swagger, using the development users from User Secrets: all five stories pass.)*

---

## Dependencies & Execution Order

### Phase Dependencies

- **Part A (T001–T032)**: done.
- **Setup (Phase 8)**: first.
- **User stories (Phases 9–13)**: each depends only on Setup, with these exceptions:
  - US2 T050 and US4 T058 change the same repository files. Do T050 first.
  - US2 T049 and US3 T064 change `Course.cs`; T042 and T062 change `CourseTests.cs`. Do the US2 change first.
  - US4 and US5 implement the same visibility rule. Ship them together, so the list and the single
    course never disagree.
- **Polish (Phase 14)**: after the stories you plan to ship. T072 reflects whatever was done.

### Outside this feature

- 003 T042 (`CourseArchived` errors on session commands) was planned to land with T047, but T047 shipped
  first and that was safe: after archiving, every session is Completed or Cancelled, and the domain refuses
  changes to those. 003 T042 and T049 landed on 2026-12-05: clearer 409s for archived courses, and a 409
  instead of 500 when a session command loses the archive race (spec Gap 18, resolved).
- T050's materials check needs 012; until 012 exists, check sessions and enrollments only.
- T055 needs 008's `CourseInvitation` and lands with 008.
- Course management screens (create, edit, publish, unpublish, archive, restore, delete, reassign) are
  feature 007; they use the routes from T039, T052, T054 and T066.

### Within Each User Story

- Tests first, and they fail before the change.
- Domain → Application (command, validator, handler) → Infrastructure → Api endpoint.

### Parallel Opportunities

- **US1**: T034, T035, T036 together; then T037 → T038 → T039.
- **US2**: T040–T044 together; T045, T046, T049 together; then T047 → T050 (same repository files); then
  restore (T051 → T052), delete (T053 → T054) and archive (T048) as parallel tracks.
- **US4**: T056 and T057 together, then T058 → T059 → T060.
- **US3**: T061 and T063 together (T062 after T042); then T064 → T065 → T066.
- **US5**: T067 and T068 together, then T069.
- **Polish**: T070 and T071 together.
- Across stories: US1 has no shared files with any other story and can run alongside all of them.

### Parallel Example: User Story 2

```text
Task: "Validator tests in UT/Application/Courses/ArchiveCourseCommandValidatorTests.cs and UnpublishCourseCommandValidatorTests.cs"  (T040)
Task: "Archive handler tests for SessionLive and cancelled sessions in UT/Application/Courses/ArchiveCourseCommandHandlerTests.cs"  (T041)
Task: "Restore handler tests in UT/Application/Courses/RestoreCourseCommandHandlerTests.cs"  (T043)
Task: "Delete handler tests in UT/Application/Courses/DeleteCourseCommandHandlerTests.cs"  (T044)
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 8: Setup.
2. Phase 9: US1. It is small, touches no other story's files, and fixes the most visible API defect (a 201
   with no body and anonymous 400s).
3. **Stop and validate** with US1's Independent Test.

### Incremental Delivery

1. US1 → clear create errors and a usable 201.
2. US2 → archive is safe with sessions; restore and delete exist (invitations wait for 008).
3. US4 + US5 together → enrolled students keep their courses.
4. US3 → reassignment.
5. Polish → spec and plan updated, gates green.

---

## Notes

- [P] tasks touch different files and depend on no unfinished task.
- Work on a `feature/<snake_case_name>` branch. The pre-commit hook runs `dotnet format`.
- The only migration is T046's `AddCourseSessionConcurrencyToken`. Its C# has an `AddColumn` for `xmin`, but the
  generated SQL doesn't change the table (`xmin` already exists on every PostgreSQL row). Delete, restore and reassign use existing columns, and the
  visibility rule reads the existing `Enrollments` table.
- The concurrency token also protects 003's session commands. Until 003 catches `ConcurrencyConflictException`,
  a session command that loses the race fails with 500 instead of 409, but no data is overwritten.
- Avoid business logic in endpoints, throwing for expected failures, reading the clock directly, and
  cross-layer references.
