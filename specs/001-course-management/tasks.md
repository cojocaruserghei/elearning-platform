---

description: "Task list for Course Management (migrated)"
---

# Tasks: Course Management

**Input**: [spec.md](./spec.md), [plan.md](./plan.md)

**Status**: migrated. Tasks T001–T032 describe work that is **already done**, rebuilt from the code
and git history. Tasks T033 and later are **open gaps** found during migration.

## Format: `[ID] [P?] [Story] Description`

- **US1** Create · **US2** Lifecycle · **US3** Edit details · **US4** Browse list · **US5** View course

---

## Phase 1: Setup

- [x] T001 Courses table and DbSet in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs

---

## Phase 2: Foundational

- [x] T002 [P] `Course` entity with `Create`, `UpdateDetails`, `Publish`, `Unpublish`, `Archive` in src/EducationPlatform.Domain/Entities/Course.cs
- [x] T003 [P] `CourseStatus` enum (Draft, Published, Archived) in src/EducationPlatform.Domain/Enums/CourseStatus.cs
- [x] T004 [P] Domain tests (16) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTests.cs
- [x] T005 `ICourseRepository` in src/EducationPlatform.Application/Courses/Interfaces/ICourseRepository.cs
- [x] T006 `CourseConfiguration` (lengths, int status, teacher foreign key with Restrict, indexes) in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseConfiguration.cs
- [x] T007 `CourseRepository` with filtered, ordered paging in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs
- [x] T008 Migration src/EducationPlatform.Infrastructure/Persistence/Migrations/20261130222144_AddCourseManagement.cs

---

## Phase 3: User Story 1 - Create a course (P1)

- [x] T009 [P] [US1] `ITeacherValidator` in src/EducationPlatform.Application/Courses/Interfaces/ITeacherValidator.cs, implemented by src/EducationPlatform.Infrastructure/Identity/IdentityTeacherValidator.cs
- [x] T010 [P] [US1] `CreateCourseCommand`, `CreateCourseResult`, `CreateCourseCommandValidator` in src/EducationPlatform.Application/Courses/UseCases/Commands/CreateCourse/
- [x] T011 [US1] `CreateCourseCommandHandler` (Admin must pick a teacher, Teacher creates for self) in .../CreateCourse/CreateCourseCommandHandler.cs
- [x] T012 [US1] `POST /api/courses` → 201 in src/EducationPlatform.Api/Endpoints/Courses/CreateCourseEndpoint.cs with DTO/CreateCourseRequest.cs and DTO/CreateCourseResponse.cs
- [x] T013 [P] [US1] Handler tests (4) in tests/EducationPlatform.UnitTests/Application/Courses/CreateCourseCommandHandlerTests.cs
- [x] T014 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/Courses/CreateCourseCommandValidatorTests.cs and CourseValidatorsTests.cs

**Checkpoint**: courses can be created through the API.

---

## Phase 4: User Story 2 - Publish, unpublish, archive (P1)

- [x] T015 [P] [US2] Publish: Command, Handler, Validator, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/PublishCourse/
- [x] T016 [P] [US2] Unpublish: Command, Handler, Result, Error in .../Commands/UnpublishCourse/
- [x] T017 [P] [US2] Archive: Command, Handler, Result, Error in .../Commands/ArchiveCourse/
- [x] T018 [US2] `POST /api/courses/{id}/publish|unpublish|archive` with 404, 403 and 409 ProblemDetails in src/EducationPlatform.Api/Endpoints/Courses/{Publish,Unpublish,Archive}CourseEndpoint.cs
- [x] T019 [P] [US2] Handler tests (Publish 8, Unpublish 9, Archive 9) in tests/EducationPlatform.UnitTests/Application/Courses/
- [x] T020 [P] [US2] Endpoint tests (4 each) in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/

**Checkpoint**: the full status lifecycle works and is tested.

---

## Phase 5: User Story 3 - Edit details (P2)

- [x] T021 [P] [US3] Command, Validator, Result, Error in src/EducationPlatform.Application/Courses/UseCases/Commands/UpdateCourseDetails/
- [x] T022 [US3] `UpdateCourseDetailsCommandHandler` in .../UpdateCourseDetails/UpdateCourseDetailsCommandHandler.cs
- [x] T023 [US3] `PUT /api/courses/{id}` with 409 when archived in src/EducationPlatform.Api/Endpoints/Courses/UpdateCourseDetailsEndpoint.cs
- [x] T024 [P] [US3] Handler tests (7) in tests/EducationPlatform.UnitTests/Application/Courses/UpdateCourseDetailsCommandHandlerTests.cs

---

## Phase 6: User Story 4 - Browse courses by role (P1)

- [x] T025 [P] [US4] `GetCoursesQuery`, `GetCoursesResult` (TotalPages), `GetCoursesQueryValidator` (page ≥ 1, size 1–100) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/
- [x] T026 [US4] `GetCoursesQueryHandler` with role filters in .../GetCourses/GetCoursesQueryHandler.cs
- [x] T027 [US4] `GET /api/courses` in src/EducationPlatform.Api/Endpoints/Courses/GetCoursesEndpoint.cs
- [x] T028 [P] [US4] Validator tests in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryValidatorTests.cs
- [x] T029 [US4] Frontend: `coursesApi.getCourses`, `useCourses`, `CoursesPage` (paged, loading, error, empty) and the `/courses` route and nav entry in frontend/education-platform-web/src/

---

## Phase 7: User Story 5 - View a course (P2)

- [x] T030 [US5] `GetCourseByIdQuery` and handler (hidden → null) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseById/
- [x] T031 [US5] `GET /api/courses/{id}` → 404 when null in src/EducationPlatform.Api/Endpoints/Courses/GetCourseByIdEndpoint.cs; handler tests (8) in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseByIdQueryHandlerTests.cs
- [x] T032 [US5] Frontend: `coursesApi.getCourseById`, `useCourse`, `CourseDetailsPage` and the `/courses/:id` route

**Checkpoint**: all five stories are delivered on the API. The frontend covers US4 and US5 only.

---

## Phase 8: Open Gaps (found during migration)

These are **not done**. Each one points to a gap in [spec.md](./spec.md#known-gaps).

- [ ] T033 [P] [US4] Add `GetCoursesQueryHandlerTests` for Admin (all), Teacher (own, every status), Student (Published only), no role (empty), unauthenticated (empty), and TotalPages (Gap 2)
- [ ] T034 [US1] Replace the `string` error in `CreateCourseResult` with a `CreateCourseError` enum, and map each value to a status with a ProblemDetails message in `CreateCourseEndpoint` (Gap 1)
- [ ] T035 [P] [US1] Add create handler tests for an unauthenticated user, an admin without a teacher ID, and a teacher sending a teacher ID (Gap 4)
- [ ] T036 [P] Add endpoint tests for Create, Update details, Get by ID and List in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/ (Gap 3)
- [ ] T037 [P] [US2] Add `ArchiveCourseCommandValidator` and `UnpublishCourseCommandValidator` (`Id` not empty) (Gap 5)
- [ ] T038 [P] Seal `UpdateCourseDetailsCommandHandler`, `CreateCourseCommandValidator` and `CourseRepository` (Gap 6)
- [ ] T039 [P] Merge `CourseValidatorsTests` and `CreateCourseCommandValidatorTests` into one file per validator (Gap 7)
- [ ] T040 [P] Add the 13 missing `courses.*` keys to frontend/education-platform-web/src/i18n/locales/{ro,ru}/translation.json (Gap 9)
- [ ] T041 Frontend course management actions (create, edit, publish, unpublish, archive) for Teacher and Admin. Specified in [007-course-management-ui](../007-course-management-ui/spec.md) (Gap 8)
- [ ] T042 Integration tests for paging, ordering and role filters against PostgreSQL in tests/EducationPlatform.IntegrationTests (Gap 10)
- [ ] T043 [US2] Archive: return 409 ProblemDetails while any session is Live, and cancel all Scheduled sessions in the same save. Add handler tests for both (FR-006a, decided 2026-12-04) (Gap 11)
- [ ] T044 Admin-only teacher reassignment: Command, Handler, Validator, Result, Error, a `Course.ReassignTeacher` domain method, an endpoint and tests. Check the new teacher with `ITeacherValidator`; Archived returns 409 (FR-006b, decided 2026-12-04) (Gap 12)
- [ ] T045 [US4] [US5] Let students with an Active enrollment list and open Draft or Archived courses: repository join to Enrollments (002), handler changes, and tests. Update T033's Student case to match (FR-009, FR-012, decided 2026-12-04) (Gap 13)
- [ ] T046 [US2] Admin-only restore from Archived to Draft: a `Course.Restore` domain method, a use case, an endpoint and tests. Cancelled sessions stay cancelled (FR-007a, decided 2026-12-04) (Gap 14)
- [ ] T047 [US2] Delete an empty Draft: `Course` delete rule, a repository check for sessions, enrollments and materials, Command, Handler, Validator, Result, Error, `DELETE /api/courses/{id}` and tests (FR-014a, flow modeling 2026-12-04) (Gap 15)
- [ ] T048 [US2] Revoke Pending invitations in the unpublish and archive handlers, in the same save, with tests (FR-019, flow modeling 2026-12-04) (Gap 16)

---

## Dependencies & Execution Order

- T033–T040 are independent of each other and can run in parallel, except that T035 should follow T034.
- T041 is a separate feature and needs its own spec.
- T042 first needs integration test setup (a test database), which doesn't exist yet.
- T043 should land with 003's T042 (archived-course checks on session commands), so a course can't be archived with a session left stuck.
- T045 touches the same query as T033; write T033's tests with the new Student rule.
- T044 and T046 add routes; the Frontend reflects them only through T041.
- T047's materials check needs 012; until 012 exists, check sessions and enrollments only.
- T048 needs 008's `CourseInvitation` and lands with 008.

## Notes

- Quality gates for any gap fix: `dotnet format`, `dotnet build`, unit tests, architecture tests; plus `npm run lint` and `npm run build` for T040 and T041.
