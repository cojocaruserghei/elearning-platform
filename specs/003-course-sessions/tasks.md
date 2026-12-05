---

description: "Task list for Course Sessions (migrated)"
---

# Tasks: Course Sessions

**Input**: [spec.md](./spec.md), [plan.md](./plan.md)

**Status**: migrated. Tasks T001–T030 describe work **already done**, rebuilt from the code and git
history (`1ccb072` … `633ad7e`). Tasks T031 and later are **open gaps** found during migration.

## Format: `[ID] [P?] [Story] Description`

- **US1** Schedule · **US2** Edit/reschedule · **US3** Start/complete/cancel · **US4** Course sessions · **US5** My sessions

---

## Phase 1: Setup

- [x] T001 `CourseSessions` DbSet in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs

---

## Phase 2: Foundational

- [x] T002 [P] `CourseSession` entity in src/EducationPlatform.Domain/Entities/CourseSession.cs and `Course.Sessions` collection in Course.cs
- [x] T003 [P] `CourseSessionStatus` enum in src/EducationPlatform.Domain/Enums/CourseSessionStatus.cs
- [x] T004 [P] Domain tests (18) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseSessionTests.cs
- [x] T005 [P] `ICourseSessionRepository` and `CourseSessionWithCourse` in src/EducationPlatform.Application/CourseSessions/{Interfaces,DTO}/
- [x] T006 `CourseSessionConfiguration` in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseSessionConfiguration.cs
- [x] T007 `CourseSessionRepository` with course and enrollment joins in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs
- [x] T008 Migration src/EducationPlatform.Infrastructure/Persistence/Migrations/20261201134614_AddCourseSessions.cs

---

## Phase 3: User Story 1 - Schedule a session (P1)

- [x] T009 [P] [US1] Command, Validator, Result, Error (`CourseArchived`) in src/EducationPlatform.Application/CourseSessions/UseCases/Commands/CreateCourseSession/
- [x] T010 [US1] `CreateCourseSessionCommandHandler` in .../CreateCourseSession/CreateCourseSessionCommandHandler.cs
- [x] T011 [US1] `POST /api/courses/{CourseId}/sessions` → 201 in src/EducationPlatform.Api/Endpoints/CourseSessions/CreateCourseSessionEndpoint.cs
- [x] T012 [P] [US1] Handler tests (8) in tests/EducationPlatform.UnitTests/Application/CourseSessions/CreateCourseSessionCommandHandlerTests.cs
- [x] T013 [P] [US1] Endpoint tests (4) in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseSessions/CreateCourseSessionEndpointTests.cs

---

## Phase 4: User Story 4 - Course sessions list (P1)

- [x] T014 [P] [US4] Query, Result, Error in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetCourseSessions/
- [x] T015 [US4] `GetCourseSessionsQueryHandler` (Admin / owner / Active enrollment) in .../GetCourseSessions/GetCourseSessionsQueryHandler.cs
- [x] T016 [US4] `GET /api/courses/{CourseId}/sessions` in src/EducationPlatform.Api/Endpoints/CourseSessions/GetCourseSessionsEndpoint.cs
- [x] T017 [P] [US4] Handler tests (11) in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetCourseSessionsQueryHandlerTests.cs
- [x] T018 [P] [US4] Endpoint tests (4) in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseSessions/GetCourseSessionsEndpointTests.cs

---

## Phase 5: User Story 2 - Edit and reschedule (P2)

- [x] T019 [P] [US2] Reschedule: Command, Handler, Validator, Result, Error in .../Commands/RescheduleCourseSession/
- [x] T020 [P] [US2] Update details: Command, Handler, Validator, Result, Error in .../Commands/UpdateCourseSessionDetails/
- [x] T021 [US2] `PUT .../sessions/{SessionId}/schedule` and `PUT .../sessions/{SessionId}` in src/EducationPlatform.Api/Endpoints/CourseSessions/{Reschedule,UpdateCourseSessionDetails}*Endpoint.cs

---

## Phase 6: User Story 3 - Start, complete, cancel (P1)

- [x] T022 [P] [US3] Cancel: Command, Handler, Validator, Result, Error in .../Commands/CancelCourseSession/
- [x] T023 [P] [US3] Start: Command, Handler (+ `LiveClassroom.Create`), Validator, Result, Error in .../Commands/StartCourseSession/
- [x] T024 [P] [US3] Complete: Command, Handler (+ `classroom.Close`, `IClassroomHandRaiseStore.ClearAsync`), Validator, Result, Error in .../Commands/CompleteCourseSession/
- [x] T025 [US3] `DELETE .../sessions/{SessionId}`, `POST .../start`, `POST .../complete` (+ SignalR `ClassroomClosed`) in src/EducationPlatform.Api/Endpoints/CourseSessions/
- [x] T026 [US3] Clean up resources when a session completes (commit `633ad7e`)

---

## Phase 7: User Story 5 - My sessions (P2)

- [x] T027 [P] [US5] Query, Result, Error in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/
- [x] T028 [US5] `GetMyCourseSessionsQueryHandler` (role-scoped) in .../GetMyCourseSessions/GetMyCourseSessionsQueryHandler.cs
- [x] T029 [US5] `GET /api/me/course-sessions` in src/EducationPlatform.Api/Endpoints/CourseSessions/GetMyCourseSessionsEndpoint.cs
- [x] T030 [US5] Repository methods `GetAll/ByTeacher/ByStudentWithCoursesAsync` in CourseSessionRepository.cs

**Checkpoint**: all five stories are delivered on the API. There is no frontend. *(When migrated, most
commands were untested; T031–T036 closed that on 2026-12-05.)*

---

## Phase 8: Open Gaps (found during migration)

Each one points to a gap in [spec.md](./spec.md#known-gaps). As of 2026-12-05 only T044 (frontend, a
new feature), T047 (needs 011) and T048 (needs 013 and 008) are open, and the T040 question of
cancelling a Live session is still undecided.

- [X] T031 [P] [US3] **Highest priority.** Handler tests for `StartCourseSession` (creates classroom; not Scheduled → error) and `CompleteCourseSession` (closes classroom, clears hands; no classroom; not Live → error) (Gap 1) *(Done 2026-12-05: `StartCourseSessionCommandHandlerTests`; `CompleteCourseSessionCommandHandlerTests` already covered completion and now also the notifier and Redis failures.)*
- [X] T032 [P] [US3] Handler tests for `CancelCourseSession` (Gap 1) *(Done 2026-12-05: `CancelCourseSessionCommandHandlerTests`.)*
- [X] T033 [P] [US2] Handler tests for `RescheduleCourseSession` and `UpdateCourseSessionDetails`, including the wrong-course case (Gap 1) *(Done 2026-12-05: `RescheduleCourseSessionCommandHandlerTests`, `UpdateCourseSessionDetailsCommandHandlerTests`.)*
- [X] T034 [P] [US5] Handler tests for `GetMyCourseSessions` for each role (Gap 1) *(Done 2026-12-05 together with T043: `GetMyCourseSessionsQueryHandlerTests`.)*
- [X] T035 [P] Return ProblemDetails with a title and detail for the five bare 409 responses (Update, Reschedule, Start, Complete, Cancel) (Gap 3) *(Done 2026-12-05: `CourseSessionConflicts.SendInvalidStatusAsync`, titles such as "Session cannot be started.")*
- [X] T036 [P] Endpoint tests for the six untested endpoints, including the `ClassroomClosed` broadcast on Complete (Gap 2) *(Done 2026-12-05: `CourseSessionCommandEndpointTests` and `GetMyCourseSessionsEndpointTests`. The `ClassroomClosed` broadcast moved to the handler (T038), so its test is in `CompleteCourseSessionCommandHandlerTests`.)*
- [X] T037 [P] [US5] Rename `GetMyCourseSessionsResult.IsSuccess` to `Succeeded`, and drop the explicit `= 1` in `GetMyCourseSessionsError` (Gap 8) *(Done 2026-12-05.)*
- [X] T038 [US3] Move the `ClassroomClosed` broadcast behind an Application interface called from the Complete handler. Decide how to handle a Redis failure after the save, for example best-effort clearing with logging (Gap 9) *(Done 2026-12-05: `IClassroomNotifier` in Application/LiveClassrooms, `SignalRClassroomNotifier` in Api. After the save, clearing hands and notifying are best effort: a failure is logged and the request still answers 204.)*
- [X] T039 [P] [US1] Return 201 from `CreateCourseSessionEndpoint` with a `Location` header (Gap 10) *(Done 2026-12-05: `Location: /api/courses/{courseId}/sessions/{sessionId}`. There is no single-session GET, so the Location is the URL that edits and cancels the session.)*
- [X] T040 Time rules (decided 2026-12-04): refuse a past `startsAt` on create and reschedule (400, FR-003a), and allow Start only from 15 minutes before `startsAt` until `endsAt` (409 ProblemDetails, FR-005a). No auto-complete. Whether Live sessions can be cancelled is still undecided (Gap 4) *(Done 2026-12-05: the create and reschedule validators refuse a past start; Start returns `OutsideStartWindow`, 409 "Session is outside its start window." A Live session still can't be cancelled; the open decision is unchanged.)*
- [X] T041 Refuse create and reschedule when the range overlaps another Scheduled or Live session of the same teacher across all their courses (409, FR-003b). Add a repository query; back-to-back sessions are allowed (Gap 5) *(Done 2026-12-05: `ICourseSessionRepository.HasOverlappingSessionAsync`, checked against the course's teacher (also when an admin acts); `ScheduleOverlap` → 409 "Session overlaps another session.")*
- [X] T042 [P] Add a `CourseArchived` error to every session command (update, reschedule, start, complete, cancel) per FR-002. Coordinate with 001 so archiving a course with a Live session is refused or handled (Gap 6). *(Done 2026-12-05: checked after the session lookups and before the session status; 409 ProblemDetails "Course is archived." from `Api/Endpoints/CourseSessions/CourseSessionConflicts.cs`. 001 refuses archiving while a session is Live (001 FR-006a). Tests in `CourseSessionCommandConflictTests` and `CourseSessionCommandEndpointConflictTests`.)*
- [X] T043 [US5] "My sessions" for the calendar (010): required `from` and `to` (max 62 days, 400 otherwise), optional `status`, ordered by `startsAt`, plus `teacherDisplayName` and `liveClassroomId`. Handler, endpoint and tests (FR-013, flow modeling 2026-12-04) (Gap 7) *(Done 2026-12-05: `GET /api/me/course-sessions?from=&to=&status=`, a validator for the 62-day range, `CourseSessionRange`, and `teacherDisplayName` and `liveClassroomId` on each item. Contract change for 010.)*
- [ ] T044 Schedule page and a sessions list on the course details page. This is a new feature: `/speckit-specify` (Gap 11)
- [X] T045 Integration tests: repository joins (Active-enrollment filter, course title) and start saving the session and classroom together (Gap 12) *(Done 2026-12-05: `tests/EducationPlatform.IntegrationTests/CourseSessions/CourseSessionRepositoryTests.cs`, 5 tests.)*
- [X] T046 Required `reason` (1–500) on reschedule and cancel: requests, validators, a `CourseSession.LastChangeReason` column and migration, and tests (FR-014, flow modeling 2026-12-04) (Gap 13) *(Done 2026-12-05: `Reason` on the reschedule body and on a JSON body for `DELETE`; migration `20261205030612_AddCourseSessionLastChangeReason`. Archiving a course cancels its sessions without a reason.)*
- [ ] T047 `ISessionChangeNotifier` called by the create, reschedule and cancel handlers, with tests that it is called once per change (FR-015, needs 011) (Gap 14)
- [ ] T048 Start: call `ISessionRecorder` after saving, ignoring and logging failures (FR-016, needs 013), and expire Pending invitations on the course's first start (FR-017, needs 008), with tests (Gap 15)
- [X] T049 Catch `ConcurrencyConflictException` around the save in update, reschedule, start, complete and cancel, and return a new `ConcurrentChange` error, mapped to 409 ProblemDetails "Session was changed by another request." A command that loses the race with archiving no longer answers 500 (001 FR-006a, 001 Gap 18). Handler and endpoint unit tests, plus `CourseSessionArchiveRaceTests` against PostgreSQL *(added and done 2026-12-05)*

---

## Dependencies & Execution Order

- Do T031–T034 (handler tests) **before** T035, T037, T038 and T042, so those refactors are protected by tests.
- T040–T042 were decided on 2026-12-04 (see the spec's Clarifications). Only cancelling a Live session is still open. T043 may depend on T040 (for example, hiding past sessions).
- T044 depends on 007 (course management UI) and 002's T033 (frontend course and enrollment work).
- T045 shares integration-test setup with 001's T060 and 002's T034.
- T046 has no dependency. T047 needs 011, and T048 needs 013 and 008; the interfaces can be added first with no-op implementations.

## Notes

- Quality gates for any gap fix: `dotnet format`, `dotnet build`, unit tests, architecture tests.
- The 2026-12-05 gap fixes change the API contract: reschedule and cancel need a `reason`, and "my sessions"
  needs `from` and `to`. No frontend code calls these endpoints yet; 007 and 010 must use the new shapes.
