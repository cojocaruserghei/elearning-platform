---

description: "Task list for 027: Admin assigns the teacher of an existing course"
---

# Tasks: Admin Assigns the Teacher of an Existing Course

**Input**: Design documents from `/specs/027-admin-assign-teacher/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Constitution Principle VI: unit tests for the new entity, handlers, validators and endpoints (success
path + each `Error` value), and Vitest for the frontend logic (research R11). Repository queries are checked with
quickstart.md, as integration tests are a known gap.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Domain | `src/EducationPlatform.Domain/{Entities,Enums}/` |
| Application | `src/EducationPlatform.Application/<Feature>/{Interfaces,UseCases/{Commands,Queries}/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/{Configurations,Repositories,Migrations}/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/Endpoints/<Feature>/` (+ `DTO/`) |
| Unit tests | `tests/EducationPlatform.UnitTests/{Domain/Entities,Application/<Feature>,Api/Endpoints/<Feature>}/` |
| Frontend | `frontend/education-platform-web/src/{features/<feature>/{api,hooks,components},i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddCourseTeacherChanges --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: Make sure the local environment can build and run the feature

- [X] T001 Start the local stack from the Aspire AppHost (src/EducationPlatform.AppHost) and confirm the `education-platform-db` user secret is set for `dotnet ef`
- [X] T002 Confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit tests, and `npm run build` in frontend/education-platform-web

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The teacher's name and status on a single course read. The reassign endpoint (US1) and the Details
tab (US1, US3) both return or show it.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T003 Add `GetSummaryAsync(Guid userId)` returning display name and `IsActive` (null when the user is missing) to src/EducationPlatform.Application/Common/Interfaces/IUserProfileRepository.cs and implement it in one query in src/EducationPlatform.Infrastructure/Persistence/Repositories/UserProfileRepository.cs (research R7)
- [X] T004 [P] Add `CourseDetails` (`Course`, `TeacherDisplayName`, `TeacherIsActive`) per data-model.md `CourseDetails.TeacherDisplayName` and `CourseDetails.TeacherIsActive` (Admins only) in src/EducationPlatform.Application/Courses/Models/CourseDetails.cs
- [X] T005 Write tests first: name returned for Admin, owner Teacher and Student; `TeacherIsActive` only for Admin (null otherwise); hidden course still null; in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseByIdQueryHandlerTests.cs
- [X] T006 Change `GetCourseByIdQuery`/`GetCourseByIdQueryHandler` to return `CourseDetails?` using `GetSummaryAsync`, in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseById/ (depends on T003, T004)
- [X] T007 Add `TeacherDisplayName` and `TeacherIsActive` to src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCourseByIdResponse.cs and map them in src/EducationPlatform.Api/Endpoints/Courses/GetCourseByIdEndpoint.cs, updating tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetCourseByIdEndpointTests.cs (contracts/course-teacher-api.md §4; depends on T006)
- [X] T008 Update every other use of `GetCourseByIdQuery` and its `Course?` result in src/ and tests/EducationPlatform.UnitTests/ (today only GetCourseByIdEndpoint and its tests) so the build passes (depends on T006)
- [X] T009 [P] Add `teacherDisplayName` (already optional) and `teacherIsActive?: boolean | null` to `Course` in frontend/education-platform-web/src/features/courses/types.ts

**Checkpoint**: `dotnet build`, unit and architecture tests pass; `GET /api/courses/{id}` returns the teacher's name

---

## Phase 3: User Story 1 - The Admin changes a course's teacher (Priority: P1) 🎯 MVP

**Goal**: An Admin sees the teacher on the Details tab, changes it through a dialog with a clash warning, sees the
change history, and finds courses with an inactive teacher.

**Independent Test**: As Admin, open a Published course of Teacher A, change it to Teacher B (clash warning shown
when schedules overlap), confirm; the page shows Teacher B and one history entry; Teacher B sees the course,
Teacher A does not. Deactivate a teacher and filter the list to "Inactive teacher only" (quickstart 1–5, 12–16, 18).

### Tests for User Story 1

- [X] T010 [P] [US1] Entity tests for `CourseTeacherChange.Create` (valid; each empty ID throws; equal teacher IDs throw) per data-model.md `CourseTeacherChange.NewTeacherId` in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTeacherChangeTests.cs
- [X] T011 [P] [US1] Add `Course.ReassignTeacher` same-teacher test (throws `InvalidOperationException`) in tests/EducationPlatform.UnitTests/Domain/Entities/CourseTests.cs
- [X] T012 [P] [US1] Extend reassign handler tests: `SameTeacher` before `InvalidTeacher`; on success one `CourseTeacherChange` added with the Admin, previous and new teacher and `TimeProvider` time; no history entry on any failure; the concurrency retry discards and adds exactly one entry; in tests/EducationPlatform.UnitTests/Application/Courses/ReassignCourseTeacherCommandHandlerTests.cs
- [X] T013 [P] [US1] Clash query handler tests (Forbidden, NotFound, InvalidTeacher, empty list, ordering) in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseTeacherClashesQueryHandlerTests.cs, and validator test (empty `TeacherId`) in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseTeacherClashesQueryValidatorTests.cs
- [X] T014 [P] [US1] History query handler tests (Forbidden, NotFound, newest first, missing user gives null name) in tests/EducationPlatform.UnitTests/Application/Courses/GetCourseTeacherChangesQueryHandlerTests.cs
- [X] T015 [P] [US1] List handler tests: `InactiveTeacherOnly` passed through for Admins and forced false for others; `TeacherIsActive` cleared to null for non-Admins; in tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryHandlerTests.cs
- [X] T016 [P] [US1] Endpoint tests: reassign maps `SameTeacher` to 400 and returns the new teacher's name; clashes endpoint maps 400/403/404; history endpoint maps 403/404; in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/ReassignCourseTeacherEndpointTests.cs, GetCourseTeacherClashesEndpointTests.cs and GetCourseTeacherChangesEndpointTests.cs

### Implementation for User Story 1: history and reassign

- [X] T017 [P] [US1] Create `CourseTeacherChange` (sealed, private ctor, `private set`, `Create` factory) with fields per data-model.md `CourseTeacherChange.Id`, `CourseTeacherChange.CourseId`, `CourseTeacherChange.ChangedByUserId`, `CourseTeacherChange.PreviousTeacherId`, `CourseTeacherChange.NewTeacherId`, `CourseTeacherChange.ChangedAt` in src/EducationPlatform.Domain/Entities/CourseTeacherChange.cs
- [X] T018 [P] [US1] Add the same-teacher guard to `ReassignTeacher` in src/EducationPlatform.Domain/Entities/Course.cs (data-model.md "Course")
- [X] T019 [US1] Add `CourseTeacherChangeConfiguration` (table `CourseTeacherChanges`, index `(CourseId, ChangedAt)`, FK to `Course` with `DeleteBehavior.Cascade`, no FK to users) per data-model.md `CourseTeacherChange.CourseId` and `CourseTeacherChange.ChangedAt`, in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseTeacherChangeConfiguration.cs, and a `DbSet` in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs (depends on T017)
- [X] T020 [US1] Declare `ICourseTeacherChangeRepository` (`AddAsync`, `ListByCourseAsync` newest first) in src/EducationPlatform.Application/Courses/Interfaces/ICourseTeacherChangeRepository.cs, implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseTeacherChangeRepository.cs, register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T017)
- [X] T021 [US1] Create the migration `AddCourseTeacherChanges` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ and check it creates only the table, index and cascade FK (depends on T019)
- [X] T022 [US1] Add `SameTeacher` to src/EducationPlatform.Application/Courses/UseCases/Commands/ReassignCourseTeacher/ReassignCourseTeacherError.cs and extend src/EducationPlatform.Application/Courses/UseCases/Commands/ReassignCourseTeacher/ReassignCourseTeacherCommandHandler.cs: check `SameTeacher` after `Archived` (research R2), add a `CourseTeacherChange` via `ICourseTeacherChangeRepository` before the single save, and return `CourseDetails` for the new teacher (depends on T006, T018, T020)
- [X] T023 [US1] Map `SameTeacher` to 400 "The course already has this teacher." and return the extended course response in src/EducationPlatform.Api/Endpoints/Courses/ReassignCourseTeacherEndpoint.cs (contracts/course-teacher-api.md §1; depends on T007, T022)

### Implementation for User Story 1: clash and history queries

- [X] T024 [P] [US1] Add `TeacherClash` per data-model.md `TeacherClash` and the clash rule in data-model.md "Clash rule", in src/EducationPlatform.Application/Courses/Models/TeacherClash.cs, and `GetTeacherClashesAsync(courseId, teacherId, now)` to src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs
- [X] T025 [US1] Implement `GetTeacherClashesAsync` in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs with the same overlap expression as `HasOverlappingSessionAsync`, ordered by this course's start then the other session's start (depends on T024)
- [X] T026 [US1] Create `GetCourseTeacherClashes` (Query, Validator, Handler with Admin check, `ITeacherValidator`, `TimeProvider`; Result; Error `Forbidden`, `NotFound`, `InvalidTeacher`) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseTeacherClashes/ (depends on T024)
- [X] T027 [US1] Add `GET /api/courses/{id:guid}/teacher-clashes` (AdminOnly) with DTOs in src/EducationPlatform.Api/Endpoints/Courses/GetCourseTeacherClashesEndpoint.cs and src/EducationPlatform.Api/Endpoints/Courses/DTO/ (contracts/course-teacher-api.md §2; depends on T026)
- [X] T028 [P] [US1] Add `CourseTeacherChangeItem` per data-model.md `CourseTeacherChangeItem` in src/EducationPlatform.Application/Courses/Models/CourseTeacherChangeItem.cs and create `GetCourseTeacherChanges` (Query, Handler resolving names with one `GetDisplayNamesAsync` call, Result, Error `Forbidden`, `NotFound`) in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourseTeacherChanges/ (depends on T020)
- [X] T029 [US1] Add `GET /api/courses/{id:guid}/teacher-changes` (AdminOnly) with DTOs in src/EducationPlatform.Api/Endpoints/Courses/GetCourseTeacherChangesEndpoint.cs and src/EducationPlatform.Api/Endpoints/Courses/DTO/ (contracts/course-teacher-api.md §3; depends on T028)

### Implementation for User Story 1: inactive teacher on the list

- [X] T030 [US1] Add `TeacherIsActive` per data-model.md `CourseListItem.TeacherIsActive` to src/EducationPlatform.Application/Courses/Models/CourseListItem.cs and `InactiveTeacherOnly` per data-model.md `CourseListFilter.InactiveTeacherOnly` to src/EducationPlatform.Application/Courses/Models/CourseListFilter.cs; select `teacher.IsActive` in the existing join and apply the filter (missing teacher row counts as inactive) in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs
- [X] T031 [US1] Add `InactiveTeacher` to `GetCoursesQuery`, apply it and keep `TeacherIsActive` for Admins only in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/; add `InactiveTeacher` to src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCoursesRequest.cs and `TeacherIsActive` to src/EducationPlatform.Api/Endpoints/Courses/DTO/CourseListItemResponse.cs, mapped in src/EducationPlatform.Api/Endpoints/Courses/GetCoursesEndpoint.cs (contracts/course-teacher-api.md §5; depends on T030)

### Frontend for User Story 1

- [X] T032 [P] [US1] Add `inactiveTeacher` to `GetCoursesParams` and the `TeacherClash` and `CourseTeacherChange` types in frontend/education-platform-web/src/features/courses/types.ts; add `reassignCourseTeacher`, `getCourseTeacherClashes`, `getCourseTeacherChanges` and the `inactiveTeacher` param in frontend/education-platform-web/src/features/courses/api/courses-api.ts (contracts/course-teacher-api.md "Frontend mapping")
- [X] T033 [US1] Add hooks with `coursesQueryKeys` entries: frontend/education-platform-web/src/features/courses/hooks/use-course-mutations.ts (`useReassignCourseTeacher`, implemented there next to the other course mutations; the clash and history queries are in use-course-teacher.ts) (mutation; invalidates the course, list and history), use-course-teacher-clashes.ts (enabled once a teacher is selected), use-course-teacher-changes.ts (depends on T032)
- [X] T034 [P] [US1] Add an `excludeId` prop to frontend/education-platform-web/src/features/courses/components/TeacherPicker.tsx that shows that teacher as current and not selectable, plus the "no other teachers" state
- [X] T035 [US1] Create frontend/education-platform-web/src/features/courses/components/ChangeTeacherDialog.tsx: picker → clash warning list (waits while loading; "clashes could not be checked" on error, still confirmable) → confirm; shows 400 `InvalidTeacher`/`SameTeacher` and 409 Archived messages in the dialog (spec US1 #2–#5, #8; depends on T033, T034)
- [X] T036 [P] [US1] Create frontend/education-platform-web/src/features/courses/components/TeacherChangeHistory.tsx (Admin only, newest first, "Unknown user", "No changes yet") (depends on T033)
- [X] T037 [US1] Create frontend/education-platform-web/src/features/courses/components/CourseTeacherSection.tsx (name, "Inactive teacher" badge for Admins, "Change teacher" for Admins on non-Archived courses, success message, history) and place it in frontend/education-platform-web/src/features/courses/components/CourseDetailsTab.tsx (spec US1 #1, #6, #7; depends on T035, T036)
- [X] T038 [P] [US1] Show the "Inactive teacher" badge in frontend/education-platform-web/src/features/courses/components/CourseCard.tsx when `teacherIsActive === false`, and add the Admin-only "Inactive teacher only" checkbox to frontend/education-platform-web/src/features/courses/components/CourseFilters.tsx with URL mapping in frontend/education-platform-web/src/features/courses/course-filters.ts (FR-017)
- [X] T039 [P] [US1] Vitest: dialog flow and error messages in frontend/education-platform-web/src/features/courses/components/ChangeTeacherDialog.test.tsx; `inactiveTeacher` URL mapping in frontend/education-platform-web/src/features/courses/course-filters.test.ts
- [X] T040 [P] [US1] Add `courses.teacher.*` keys (label, change, dialog, clash warning, errors, success, history, "Unknown user", "No changes yet", inactive badge and filter) to frontend/education-platform-web/src/i18n/locales/en/translation.json, ro/translation.json and ru/translation.json

**Checkpoint**: User Story 1 works on its own; quickstart scenarios 1–5, 12–16 and 18 pass

---

## Phase 4: User Story 2 - The teachers involved are told (Priority: P2)

**Goal**: The new teacher gets "course assigned to you" and the former teacher gets "course reassigned", in the
app, live and by email per preference. Students are not notified.

**Independent Test**: Reassign a course from Teacher A to Teacher B. B gets a live notification that opens the
course and an email; A gets a plain-text notification (and no email if theirs are off); the student gets nothing
(quickstart 6–8, 17).

### Tests for User Story 2

- [X] T041 [P] [US2] Notifier tests: two `PublishAsync` calls, `CourseAssigned` to the new teacher and `CourseUnassigned` to the former teacher, payload per data-model.md `CourseTeacherChangedPayload.courseTitle`, each email factory builds the right email, no other recipients; in tests/EducationPlatform.UnitTests/Application/Notifications/CourseTeacherNotifierTests.cs
- [X] T042 [P] [US2] Extend reassign handler tests: notifier called once with the previous teacher on success, never on any failure, and once in total after a concurrency retry; in tests/EducationPlatform.UnitTests/Application/Courses/ReassignCourseTeacherCommandHandlerTests.cs

### Implementation for User Story 2

- [X] T043 [P] [US2] Add `CourseAssigned = 12` and `CourseUnassigned = 13` to src/EducationPlatform.Domain/Enums/NotificationType.cs (data-model.md "NotificationType")
- [X] T044 [P] [US2] Add `CourseTeacherChangedPayload(CourseId, CourseTitle)` per data-model.md `CourseTeacherChangedPayload.courseId` and `CourseTeacherChangedPayload.courseTitle` in src/EducationPlatform.Application/Notifications/Payloads/CourseTeacherChangedPayload.cs, and `CourseAssignedEmail` / `CourseUnassignedEmail` (`RecipientName`, `CourseId`, `CourseTitle`) in src/EducationPlatform.Application/Notifications/Emails/
- [X] T045 [US2] Create `ICourseTeacherNotifier` in src/EducationPlatform.Application/Notifications/Interfaces/ICourseTeacherNotifier.cs and `CourseTeacherNotifier` in src/EducationPlatform.Application/Notifications/Services/CourseTeacherNotifier.cs; register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (research R5; depends on T043, T044)
- [X] T046 [US2] Call `ICourseTeacherNotifier.TeacherChangedAsync` before the save in src/EducationPlatform.Application/Courses/UseCases/Commands/ReassignCourseTeacher/ReassignCourseTeacherCommandHandler.cs (depends on T022, T045)
- [X] T047 [P] [US2] Add templates src/EducationPlatform.Infrastructure/Email/Templates/CourseAssigned/{en,ro,ru}.{subject,txt,html}.liquid (course link) and src/EducationPlatform.Infrastructure/Email/Templates/CourseUnassigned/{en,ro,ru}.{subject,txt,html}.liquid (no course link), modelled on SessionScheduled (contracts/notifications.md "Email")
- [X] T048 [P] [US2] Add both types and `CourseTeacherChangedPayload` to frontend/education-platform-web/src/features/notifications/types.ts; text in notification-text.ts; targets in notification-target.ts (`CourseUnassigned` returns none); icons in notification-icons.ts (contracts/notifications.md "Frontend mapping")
- [X] T049 [P] [US2] Vitest for the two texts and targets in frontend/education-platform-web/src/features/notifications/notification-text.test.ts and notification-target.test.ts
- [X] T050 [P] [US2] Add `notifications.types.CourseAssigned` and `notifications.types.CourseUnassigned` keys (the existing per-type layout) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: User Stories 1 and 2 work; quickstart 6–8 and 17 pass

---

## Phase 5: User Story 3 - The former teacher's access ends cleanly (Priority: P2)

**Goal**: The change is refused while a session is Live, and the former teacher's open page reacts predictably.

**Independent Test**: With a session of the course Live, the Admin's change is refused with "End the live session
first" and nothing changes. With Teacher A's page open, after a change A's next action shows "You no longer own this
course" (quickstart 9–11).

### Tests for User Story 3

- [X] T051 [P] [US3] Extend reassign handler tests: `SessionLive` when any session is Live (checked after `Archived`, before `SameTeacher`); no history entry and no notifier call; in tests/EducationPlatform.UnitTests/Application/Courses/ReassignCourseTeacherCommandHandlerTests.cs
- [X] T052 [P] [US3] Extend endpoint tests: `SessionLive` maps to 409 "Complete the live session before changing the teacher." in tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/ReassignCourseTeacherEndpointTests.cs

### Implementation for User Story 3

- [X] T053 [US3] Add `SessionLive` to ReassignCourseTeacherError.cs and check `ICourseSessionRepository.GetByCourseAsync(...).Any(Live)` after `Archived` in src/EducationPlatform.Application/Courses/UseCases/Commands/ReassignCourseTeacher/ReassignCourseTeacherCommandHandler.cs (research R2, R3; depends on T022)
- [X] T054 [US3] Map `SessionLive` to 409 in src/EducationPlatform.Api/Endpoints/Courses/ReassignCourseTeacherEndpoint.cs (contracts/course-teacher-api.md §1; depends on T053)
- [X] T055 [US3] Show "End the live session first" for the live-session 409 in frontend/education-platform-web/src/features/courses/components/ChangeTeacherDialog.tsx, telling it apart from Archived by the reloaded course status, with keys in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (depends on T035)
- [X] T056 [US3] Check that a 403/404 from any course action shows "You no longer own this course" and returns to the course list (007 edge case) in frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx and the course mutation hooks; fix only if it does not

**Checkpoint**: All user stories work; quickstart 9–11 pass

---

## Phase 6: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution

- [X] T057 `dotnet format EducationPlatform.slnx --verify-no-changes` (pre-commit gate)
- [X] T058 `dotnet build EducationPlatform.slnx` + unit tests (pre-push gate)
- [X] T059 Architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj`
- [X] T060 [P] `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web
- [X] T061 [P] Check en/ro/ru translations are complete for every new key in frontend/education-platform-web/src/i18n/locales/
- [ ] T062 Run specs/027-admin-assign-teacher/quickstart.md scenarios 1–19 against the running stack, with Mailpit for the emails
- [X] T063 Update specs/001-course-management/spec.md FR-006b and BR-003d to point to 027 for the two new refusals (`SessionLive`, `SameTeacher`) and the side effects

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies
- **Foundational (Phase 2)**: depends on Setup; BLOCKS all user stories
- **US1 (Phase 3)**: depends on Foundational
- **US2 (Phase 4)**: depends on Foundational; T046 edits the reassign handler after T022 (US1)
- **US3 (Phase 5)**: depends on Foundational; T053 edits the reassign handler after T022, T055 the dialog after T035 (US1)
- **Polish (Phase 6)**: depends on all stories

US2 and US3 each add one step to the reassign handler built in US1, so they follow US1's handler change but not its
frontend. US2 and US3 can run in parallel with each other if T046 and T053 are done one after the other (same file).

### Within Each User Story

- Tests written first and failing before implementation
- Domain → Application → Infrastructure → Api endpoint → Frontend

### Parallel Opportunities

- Phase 2: T004 and T009 alongside T003
- US1: all tests T010–T016; T017, T018, T024 together; then the reassign, clash, history and list tracks (T019–T023, T025–T027, T028–T029, T030–T031) in parallel; frontend T032, T034, T038, T040 together
- US2: T041–T044, T047–T050 together
- US3: T051, T052 together

### Parallel Example: User Story 1

```text
Task: "T010 Entity tests for CourseTeacherChange.Create in tests/.../CourseTeacherChangeTests.cs"
Task: "T013 Clash query handler and validator tests in tests/.../GetCourseTeacherClashes*Tests.cs"
Task: "T014 History query handler tests in tests/.../GetCourseTeacherChangesQueryHandlerTests.cs"
Task: "T017 Create CourseTeacherChange in src/EducationPlatform.Domain/Entities/CourseTeacherChange.cs"
Task: "T024 Add TeacherClash and GetTeacherClashesAsync"
```

### Parallel Example: User Story 2

```text
Task: "T043 Add CourseAssigned and CourseUnassigned to NotificationType.cs"
Task: "T044 Add CourseTeacherChangedPayload and the two email models"
Task: "T047 Add CourseAssigned and CourseUnassigned email templates"
Task: "T048 Add the two types to the frontend notifications feature"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1: Setup
2. Phase 2: Foundational
3. Phase 3: User Story 1
4. **STOP and VALIDATE**: quickstart 1–5, 12–16 and 18
5. Note: without US3 the change is not yet refused during a live session; ship US1 together with US3 if that gap
   matters for the release

### Incremental Delivery

1. Setup + Foundational → teacher name on the course
2. US1 → Admin can change the teacher, with history, clash warning and inactive filter (MVP)
3. US3 → live-session refusal and the former teacher's page
4. US2 → notifications and emails
5. Polish

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Backend owns the contract: the API DTOs (T007, T023, T027, T029, T031) land before the frontend types (T032)
- Work on a `feature/admin_assign_teacher` branch
- Avoid: business logic in endpoints, throwing for expected failures, reading the clock directly, cross-layer
  references
