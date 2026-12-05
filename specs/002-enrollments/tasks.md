---

description: "Task list for Enrollments (migrated)"
---

# Tasks: Enrollments

**Input**: [spec.md](./spec.md), [plan.md](./plan.md)

**Status**: migrated. Tasks T001–T025 describe work **already done**, rebuilt from the code and git
history (`727f50b` … `8ca648e`). Tasks T026 and later are gaps found during migration. On 2026-12-05 T026–T030, T032 and T034–T036
were done; T031, T033 and T037 are still open.

## Format: `[ID] [P?] [Story] Description`

- **US1** Enroll · **US2** Withdraw · **US3** My enrollments · **US4** Course roster and removal

---

## Phase 1: Setup

- [x] T001 `Enrollments` DbSet in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs

---

## Phase 2: Foundational

- [x] T002 [P] `Enrollment` entity (`Create`, `Withdraw`, `Reactivate`, `Course` navigation) in src/EducationPlatform.Domain/Entities/Enrollment.cs
- [x] T003 [P] `EnrollmentStatus` enum in src/EducationPlatform.Domain/Enums/EnrollmentStatus.cs
- [x] T004 [P] Domain tests (8) in tests/EducationPlatform.UnitTests/Domain/Entities/EnrollmentTests.cs
- [x] T005 [P] `IEnrollmentRepository` and `EnrollmentWithCourse` in src/EducationPlatform.Application/Enrollments/{Interfaces,DTO}/
- [x] T006 `EnrollmentConfiguration` (unique (CourseId, StudentId), indexes, foreign keys with Restrict) in src/EducationPlatform.Infrastructure/Persistence/Configurations/EnrollmentConfiguration.cs
- [x] T007 `EnrollmentRepository` with the paged projection in src/EducationPlatform.Infrastructure/Persistence/Repositories/EnrollmentRepository.cs
- [x] T008 Migration src/EducationPlatform.Infrastructure/Persistence/Migrations/20261201120402_AddEnrollments.cs
- [x] T009 Fix the leftover `CourseId1` relationship: migration 20261201210458_FixEnrollmentCourseRelationship.cs

---

## Phase 3: User Story 1 - Enroll (P1)

- [x] T010 [P] [US1] `EnrollStudentCommand`, `Validator`, `Result`, `Error` in src/EducationPlatform.Application/Enrollments/UseCases/Commands/EnrollStudent/
- [x] T011 [US1] `EnrollStudentCommandHandler` (Student only, Published only, reactivate if withdrawn) in .../EnrollStudent/EnrollStudentCommandHandler.cs
- [x] T012 [US1] `DuplicateEnrollmentException` in src/EducationPlatform.Application/Enrollments/Exceptions/, raised from `SaveChangesAsync` in EducationPlatformDbContext.cs and caught by the handler
- [x] T013 [US1] `POST /api/courses/{id}/enrollments` → 201 / 403 / 404 / 409 in src/EducationPlatform.Api/Endpoints/Enrollments/EnrollStudentEndpoint.cs
- [x] T014 [P] [US1] Handler tests (11, including concurrent duplicate and reactivation) in tests/EducationPlatform.UnitTests/Application/Enrollments/EnrollStudentCommandHandlerTests.cs
- [x] T015 [P] [US1] Endpoint tests (4) in tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/EnrollStudentEndpointTests.cs

**Checkpoint**: students can enroll, and duplicates are rejected even when requests race.

---

## Phase 4: User Story 2 - Withdraw (P1)

- [x] T016 [P] [US2] Command, Validator, Result, Error in src/EducationPlatform.Application/Enrollments/UseCases/Commands/WithdrawEnrollment/
- [x] T017 [US2] `WithdrawEnrollmentCommandHandler` in .../WithdrawEnrollment/WithdrawEnrollmentCommandHandler.cs
- [x] T018 [US2] `DELETE /api/courses/{id}/enrollments` → 204 / 403 / 404 / 409 in src/EducationPlatform.Api/Endpoints/Enrollments/WithdrawEnrollmentEndpoint.cs
- [x] T019 [P] [US2] Handler tests (7) in tests/EducationPlatform.UnitTests/Application/Enrollments/WithdrawEnrollmentCommandHandlerTests.cs
- [x] T020 [P] [US2] Endpoint tests (4) in tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/WithdrawEnrollmentEndpointTests.cs

---

## Phase 5: User Story 3 - My enrollments (P2)

- [x] T021 [P] [US3] Query, Validator (page ≥ 1, size 1–100), Result in src/EducationPlatform.Application/Enrollments/UseCases/Queries/GetMyEnrollments/
- [x] T022 [US3] `GetMyEnrollmentsQueryHandler` in .../GetMyEnrollments/GetMyEnrollmentsQueryHandler.cs
- [x] T023 [US3] `GET /api/me/enrollments` (calculates TotalPages, catches UnauthorizedAccessException → 403) in src/EducationPlatform.Api/Endpoints/Enrollments/GetMyEnrollmentsEndpoint.cs
- [x] T024 [P] [US3] Handler tests (5) in tests/EducationPlatform.UnitTests/Application/Enrollments/GetMyEnrollmentsQueryHandlerTests.cs
- [x] T025 [P] [US3] Endpoint tests (4) in tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/GetMyEnrollmentsEndpointTests.cs

**Checkpoint**: all three stories are delivered on the API. There is no frontend.

---

## Phase 6: Open Gaps (found during migration)

Each one points to a gap in [spec.md](./spec.md#known-gaps). Done 2026-12-05 unless still `[ ]`.

- [X] T026 [US3] Replace the `UnauthorizedAccessException` in `GetMyEnrollmentsQueryHandler` with a result error, and drop the try/catch in `GetMyEnrollmentsEndpoint` (Gap 1). *`GetMyEnrollmentsError.Forbidden`; the result now has `Success`/`Failure` factories.*
- [X] T027 [P] [US3] Move the `TotalPages` calculation into `GetMyEnrollmentsResult` to match `GetCoursesResult` (Gap 2)
- [X] T028 [P] [US1] Return 201 from `EnrollStudentEndpoint` with `Send.CreatedAtAsync` and a `Location` header. First decide what URL it should point to (Gap 3). *Decided: `Location: /api/courses/{id}/enrollments/me`, a new `GetMyCourseEnrollment` query and endpoint (the student's own enrollment in one course, any status; 403 for non-students, 404 when none). The header is set by hand and the body sent with `Send.ResponseAsync(…, 201)`, because `Send.CreatedAtAsync` needs `LinkGenerator`, which the endpoint unit tests don't have. `EnrollmentResponse` gained `withdrawnAt` (always null on enroll).*
- [X] T029 [P] [US1] Add an endpoint test for the `CourseNotAvailable` 409 response, separate from `AlreadyEnrolled` (Gap 8). *Already covered: `EnrollStudentEndpointTests.Handle_ConflictOccurs_ReturnsConflictWithProblemDetails` has one case per 409. A third case was added for `RemovedByStaff` (T035).*
- [X] T030 Enrollments stay Active on any course status change (decided 2026-12-04). Add `courseStatus` to "my enrollments" items (FR-009a), and refuse withdrawing from Archived courses with 409 `CourseArchived` (FR-006a), with handler and endpoint tests (Gap 5). *The withdraw handler now also reads the course; the archived check comes before the status check.*
- [ ] T031 Decide whether re-enrolling should keep the first enrollment date and withdrawal history (for example a separate `FirstEnrolledAt` or a history table) (Gap 4)
- [X] T032 Course roster for the owning teacher and admins: paged, Active and Withdrawn, with display name, avatar and `isBlocked` from Identity (005); email for Admins only (updated by flow modeling 2026-12-04). Query, handler, endpoint and tests (FR-009c, decided 2026-12-04) (Gap 6). *`GET /api/courses/{id:guid}/enrollments` (TeacherOrAdmin, paging 1–100, default 20), Active first then by display name. `isBlocked` comes from the enrollment's `RemovedBy` (T035), not Identity. **No avatar**: there is no avatar field until 014 (new Gap 13).*
- [ ] T033 Student frontend: enroll and withdraw buttons on the course details page, a "My courses" page, and a real dashboard count, plus the recording notice (FR-001a). Enroll from the catalog is specified in [006](../006-public-course-catalog/spec.md) (Gap 7)
- [X] T034 Integration test for the unique index and the concurrent-duplicate path against PostgreSQL (Gap 9). *`tests/EducationPlatform.IntegrationTests/Enrollments/EnrollmentRepositoryTests.cs`: the raw `DuplicateEnrollmentException`, the real enroll handler losing the race (`AlreadyEnrolled`), and the roster, teacher-link and course-status queries.*
- [X] T035 Staff removal: a removal mark on `Enrollment` (domain method and EF migration), a "remove student" command and endpoint for the owning teacher and admins, a "lift block" command and endpoint, and a new 409 error on enroll for blocked students. Include tests (FR-006b, FR-006c, decided 2026-12-04) (Gap 10). *`Enrollment.RemovedBy` (the remover's ID, no foreign key) with `RemoveByStaff`, `LiftRemovalBlock` and `IsBlocked`; `Reactivate` refuses while blocked. Migration `20261205003542_AddEnrollmentRemovedBy`. `DELETE /api/courses/{id:guid}/enrollments/{studentId:guid}` and `POST …/{studentId:guid}/unblock` (TeacherOrAdmin). Enroll returns 409 "You were removed from this course." (`RemovedByStaff`).*
- [X] T036 Enrollments by student for Admins and linked Teachers: Query, Handler, `GET /api/users/{id}/enrollments` and tests (FR-009d, flow modeling 2026-12-04) (Gap 11). *Policy `AuthenticatedUser`, so everyone else gets 404 from the handler instead of 403. A teacher is linked when the student has any enrollment, in any status, in one of their courses. Admins get an empty list for an unknown ID. Items use the "my enrollments" shape.*
- [ ] T037 Enroll with an invitation: optional `invitationToken` on enroll, email match check, skip and clear the removal block, mark the invitation Accepted in the same save, with tests (FR-006d, flow modeling 2026-12-04) (Gap 12)

---

## Dependencies & Execution Order

- T026–T029 are independent of each other and can run in parallel.
- T030, T032 and T035 were decided on 2026-12-04. T031 (keeping enrollment history) still needs a product decision.
- T032 should come before T035, since the roster shows blocked students and is where staff remove them. *(Done the other way round on 2026-12-05: the roster's `isBlocked` needs T035's column.)*
- T033 is a separate feature, and also depends on the frontend work in 001 (course details page).
- T034 shares integration-test setup with 001's T060.
- T036 is needed by 014's profile page. T037 needs 008's `CourseInvitation` and should come after T035.

## Notes

- Quality gates for any gap fix: `dotnet format`, `dotnet build`, unit tests, architecture tests.
