---

description: "Task list for 018: Live Now page and teacher Students page"
---

# Tasks: "Live Now" Page and Teacher "Students" Page

**Input**: Design documents from `/specs/018-teacher-live-now-students/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (live-now-api.md, teacher-students-api.md, ui.md), quickstart.md

**Tests**: Included. Constitution Principle VI expects handler, validator and endpoint tests. research R8 adds
Vitest tests for the new frontend logic and pages.

**Organization**: Tasks are grouped by user story so each story can be built and checked on its own.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: US1–US4 from spec.md
- Paths are from the repository root; the frontend root is `frontend/education-platform-web/`

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

No migration: the feature is read only (plan.md, Schema change: No).

---

## Phase 1: Setup

**Purpose**: Make sure the baseline is green before changing anything

- [X] T001 Start local services with `docker compose up -d` and confirm the API and web app run (quickstart.md Prerequisites)
- [X] T002 Record the baseline: `dotnet build EducationPlatform.slnx`, unit tests, and `npm test` in frontend/education-platform-web pass; note the counts in the Notes section of specs/018-teacher-live-now-students/tasks.md

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The Live Now endpoint and page shell that US1, US2 and US3 all read (research R1–R3, R7)

**⚠️ CRITICAL**: US1–US3 can't start until this phase is done. US4 depends only on Phase 1.

### Tests for the Live Now query

- [X] T003 [P] Handler tests in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetMyLiveNowQueryHandlerTests.cs:
  - Teacher only, Student only, and Teacher + Student pass `includeTaught` and `includeEnrolled` as research R2 says.
  - A caller with neither role, or not signed in, gets `Forbidden`.
  - "now" comes from `TimeProvider` and the 7-day bound is now + 7 × 24 h.
  - `IsTeaching` is set from the course's teacher.
- [X] T004 [P] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseSessions/GetMyLiveNowEndpointTests.cs:
  - 200 with `serverNow`, `live` and `upcoming` as in contracts/live-now-api.md.
  - `startWindowOpensAt = startsAt − CourseSession.StartWindowLead`.
  - `startedAt` and `liveClassroomId` appear only on live items.
  - `Forbidden` → 403.

### Implementation of the Live Now query

- [X] T005 [P] Add the read model `LiveNowSession` in src/EducationPlatform.Application/CourseSessions/Models/LiveNowSession.cs, with the fields of data-model.md `LiveNowSession` (`LiveNowSession.StartedAt` and `LiveNowSession.LiveClassroomId` are null for upcoming items)
- [X] T006 Declare `GetLiveNowForUserAsync(userId, includeTaught, includeEnrolled, now, until, ct)` returning `(Live, Upcoming)` in src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs (depends on T005)
- [X] T007 Implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs:
  - Reuse the taught-OR-actively-enrolled filter of `GetForUserWithCoursesAsync`.
  - Return only the two statuses allowed by data-model.md `LiveNowSession.Status` (Live or Scheduled).
  - Live: status Live with an Open classroom, `StartedAt` from the classroom as in `GetLivePageAsync`, ordered by `StartedAt`, then `SessionId`.
  - Upcoming: Scheduled with `EndsAt > now` and `StartsAt < until`, ordered by `StartsAt`, then `SessionId`.
  - Use `AsNoTracking` (data-model.md "Selection"). Depends on T006.
- [X] T008 [P] Add `GetMyLiveNowQuery`, `GetMyLiveNowResult` (with `Now`, `Live`, `Upcoming`) and `GetMyLiveNowError { Forbidden }` in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyLiveNow/
- [X] T009 Implement `GetMyLiveNowQueryHandler` in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyLiveNow/GetMyLiveNowQueryHandler.cs, with `ICurrentUser`, `TimeProvider` and the role rules of research R2 (depends on T006, T008)
- [X] T010 [P] Add the response DTOs `GetMyLiveNowResponse`, `LiveNowLiveItemResponse` and `LiveNowUpcomingItemResponse` in src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/GetMyLiveNowResponse.cs, per contracts/live-now-api.md
- [X] T011 Add `GetMyLiveNowEndpoint` in src/EducationPlatform.Api/Endpoints/CourseSessions/GetMyLiveNowEndpoint.cs:
  - `GET /api/me/live-now`, `Policies("AuthenticatedUser")`.
  - Map `startWindowOpensAt` from `CourseSession.StartWindowLead`.
  - `Forbidden` → 403; any other error → `InvalidOperationException`.
  - Depends on T009, T010.

### Frontend shell

- [X] T012 [P] Add `LiveNowResponse`, `LiveNowLiveItem` and `LiveNowUpcomingItem` types in frontend/education-platform-web/src/features/live-now/types.ts, and `liveNowApi.get()` through `apiClient` in frontend/education-platform-web/src/features/live-now/api/live-now-api.ts
- [X] T013 Add `liveNowQueryKeys` and `useLiveNow()` in frontend/education-platform-web/src/features/live-now/hooks/use-live-now.ts, with `refetchInterval: 60_000` and refetch on window focus (research R7; depends on T012)
- [X] T014 Add the page shell frontend/education-platform-web/src/pages/LiveNowPage.tsx:
  - PageHeader with title and subtitle, and slots for the live and upcoming sections.
  - Error with Retry that keeps the data already shown.
- [X] T015 Switch frontend/education-platform-web/src/pages/LiveClassesRoute.tsx so Admins keep `LiveClassesPage` and everyone else gets `LiveNowPage` (contracts/ui.md "Navigation and routes")
- [X] T016 [P] Set the label to `navigation.liveNow` with `labelKeyByRole: { Admin: 'navigation.liveClasses' }` in frontend/education-platform-web/src/components/layout/navigation.ts, and make the `/live-classes` header title and subtitle follow the same rule in frontend/education-platform-web/src/components/layout/AppHeader.tsx
- [X] T017 [P] Add `navigation.liveNow` and the `liveNow.title` and `liveNow.subtitle` keys in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: `GET /api/me/live-now` answers for a teacher and a student. Non-Admins see "Live Now" in the menu
and an empty page shell; Admins still get the 016 page.

---

## Phase 3: User Story 1 - Teacher joins the session that is live now (Priority: P1) 🎯 MVP

**Goal**: The live section lists the caller's live sessions with running time and Join.

**Independent Test**: Start a session on the teacher's course, open Live Now and press Join: the classroom opens.
End it: within a minute the page shows "No session is live right now" (spec US1).

### Tests for User Story 1

- [X] T018 [P] [US1] Page test in frontend/education-platform-web/src/pages/LiveNowPage.test.tsx (live section):
  - A live item shows the course, title, start time, running time and a Join link to `/classrooms/{liveClassroomId}`.
  - Two live items appear in `startedAt` order.
  - The empty state and loading skeleton show.
  - Error + Retry works.

### Implementation for User Story 1

- [X] T019 [US1] Create frontend/education-platform-web/src/features/live-now/components/LiveNowSection.tsx:
  - Each item shows the course link `/courses/{courseId}`, session title, "Started at", `runningTimeLabel` with `useNow` from features/live-classes, a "Teaching" badge when `isTeaching`, and Join via `classroomPath` from features/schedule/classroom-link.ts.
  - It has skeleton and empty states.
- [X] T020 [US1] Render `LiveNowSection` in frontend/education-platform-web/src/pages/LiveNowPage.tsx (depends on T019)
- [X] T021 [P] [US1] Add the `liveNow.live.*` keys (section title, startedAt, join, teaching, empty) in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: A teacher reaches a running class in two clicks (SC-001).

---

## Phase 4: User Story 2 - Teacher sees the next sessions with dates and hours (Priority: P1)

**Goal**: The next 7 days, grouped by day with dates, hours and duration. Start appears on taught sessions
once their window opens.

**Independent Test**: Use the sessions later today, tomorrow, in 3 days, in 10 days and a cancelled one. Only the
first three are listed, under Today, Tomorrow and the date. Start appears inside the window and starts the session
(spec US2).

### Tests for User Story 2

- [X] T022 [P] [US2] Unit tests in frontend/education-platform-web/src/features/live-now/day-groups.test.ts:
  - Grouping by local date with "today", "tomorrow" and later dates.
  - A session ending on a later local date.
  - Duration formatting.
  - `canStart(item, now)`: true only when `isTeaching` and now ≥ `startWindowOpensAt`.
- [X] T023 [P] [US2] Page test cases in frontend/education-platform-web/src/pages/LiveNowPage.test.tsx (upcoming section):
  - Groups and hours render; no Start before the window, and Start after it.
  - Start calls `courseSessionsApi.startSession` and refetches.
  - A 409 shows the existing message.
  - The empty state has Schedule and My courses links, and the "See later sessions in the Schedule" link shows.

### Implementation for User Story 2

- [X] T024 [P] [US2] Add `groupByDay(items, now, locale)`, `formatHours`, `formatDuration` and `canStart` in frontend/education-platform-web/src/features/live-now/day-groups.ts:
  - Use `Intl.DateTimeFormat` in the browser time zone and the i18n language, as the Schedule (010) does.
  - `now` is the browser's clock (from `useNow`), for both grouping and `canStart`. `serverNow` from the response is not used for either (contracts/live-now-api.md).
- [X] T025 [P] [US2] Add `useStartFromLiveNow()` in frontend/education-platform-web/src/features/live-now/hooks/use-start-from-live-now.ts:
  - Wraps `courseSessionsApi.startSession(courseId, sessionId)`.
  - Shows the problem message the course page uses for start failures (features/course-sessions/session-actions.ts).
  - Invalidates `liveNowQueryKeys` on success and on error.
- [X] T026 [US2] Create frontend/education-platform-web/src/features/live-now/components/UpcomingSessionItem.tsx:
  - Hours, duration, session title, course link and "Teaching" badge.
  - Start shown when `canStart`; re-checked each minute with `useNow`; disabled while pending.
  - Depends on T024, T025.
- [X] T027 [US2] Create frontend/education-platform-web/src/features/live-now/components/UpcomingSessions.tsx:
  - Day headings (Today, Tomorrow, then weekday and date).
  - A closing "See later sessions in the Schedule" link to `/schedule`.
  - Empty state "No sessions in the next 7 days" with links to `/schedule` and `/courses`.
  - Depends on T026.
- [X] T028 [US2] Render `UpcomingSessions` below the live section in frontend/education-platform-web/src/pages/LiveNowPage.tsx (depends on T027)
- [X] T029 [P] [US2] Add the `liveNow.upcoming.*` keys (section title, today, tomorrow, hours and duration formats, start, starting, see later, empty, links) in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: Teachers see every session in their next 7 days on one screen and can start the next one (SC-002, SC-003).

---

## Phase 5: User Story 3 - Student joins a live class and sees what comes next (Priority: P1)

**Goal**: Students (and Teacher + Student users) get the same page with only their courses, Join as a participant,
and Start only on sessions they teach.

**Independent Test**: As a student enrolled in two courses, the live session has Join and no Start, and the upcoming
list has no Start. After withdrawing from a course its sessions disappear (spec US3).

### Tests for User Story 3

- [X] T030 [P] [US3] Add Student, Teacher + Student and withdrawn-course cases to tests/EducationPlatform.UnitTests/Application/CourseSessions/GetMyLiveNowQueryHandlerTests.cs:
  - A Student passes only `includeEnrolled`.
  - A Teacher + Student gets each session once, with the right `IsTeaching`.
- [X] T031 [P] [US3] Page test cases in frontend/education-platform-web/src/pages/LiveNowPage.test.tsx:
  - With `isTeaching: false` items, no Start and no "Teaching" badge show, and Join still shows.
  - A mixed list shows Start only on the taught items.
  - The menu label is "Live Now" for Students and Teachers and "Live Classes" for Admins, in frontend/education-platform-web/src/components/layout/visible-navigation.test.ts.

### Implementation for User Story 3

- [X] T032 [US3] Check that `LiveNowSection` and `UpcomingSessionItem` hide Start and the "Teaching" badge when `isTeaching` is false, and fix them if needed (frontend/education-platform-web/src/features/live-now/components/)
- [X] T033 [US3] Check that the student empty state links to `/schedule` and `/courses` (My courses), as spec US3 scenario 5 says, in frontend/education-platform-web/src/features/live-now/components/UpcomingSessions.tsx

**Checkpoint**: Live Now shows the right sessions for a teacher, a student and a teacher who is also a student (SC-003).

---

## Phase 6: User Story 4 - Teacher sees every student who was or is in their courses (Priority: P2)

**Goal**: A view-only Students page listing everyone who is or was enrolled in the teacher's courses, with search,
filters and profile links (FR-012–FR-016, FR-021).

**Independent Test**: As T1, S1 shows both courses (one Left, archived), S2 shows Left, and S3 (another teacher's
student) is absent. Search and filters narrow the list (spec US4, quickstart S3).

### Tests for User Story 4

- [X] T034 [P] [US4] Validator tests in tests/EducationPlatform.UnitTests/Application/Enrollments/GetTeacherStudentsQueryValidatorTests.cs, covering data-model.md `TeacherStudentFilter.Search` (≤ 100 chars), `TeacherStudentFilter.Status` (All, Enrolled or Left), `TeacherStudentFilter.Page` (≥ 1) and `TeacherStudentFilter.PageSize` (1–50)
- [X] T035 [P] [US4] Handler tests in tests/EducationPlatform.UnitTests/Application/Enrollments/GetTeacherStudentsQueryHandlerTests.cs:
  - A caller without the Teacher role, or not signed in, gets `Forbidden`.
  - The teacher ID comes from `ICurrentUser`.
  - The filter is passed through with a trimmed search.
  - The result carries the items, the course options and the totals.
- [X] T036 [P] [US4] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/GetMyStudentsEndpointTests.cs:
  - 200 shape per contracts/teacher-students-api.md: email, `avatarUrl` built with `AvatarUrls`, `isActive`, `courses` with `courseStatus` and `enrollmentStatus` names, `wasRemoved`, and paging fields.
  - `status` names are accepted case-insensitively; an unknown name → 400.
  - `Forbidden` → 403.

### Implementation for User Story 4

- [X] T037 [P] [US4] Add `TeacherStudent`, `TeacherStudentCourse` and `TeacherStudentFilter` (with `TeacherStudentStatusFilter { All, Enrolled, Left }`) in src/EducationPlatform.Application/Enrollments/DTO/, with the fields of data-model.md `TeacherStudent`, `TeacherStudentCourse` and `TeacherStudentFilter`. `TeacherStudentCourse.WasRemoved` is `RemovedBy != null`, and `TeacherStudent.FirstEnrolledAt` is the earliest `EnrolledAt`.
- [X] T038 [US4] Declare `GetTeacherStudentsPageAsync(teacherId, filter, ct)` returning `(Items, TotalCount, CourseOptions)` in src/EducationPlatform.Application/Enrollments/Interfaces/IEnrollmentRepository.cs (depends on T037)
- [X] T039 [US4] Implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/EnrollmentRepository.cs:
  - **Step 1**: page distinct students who have an enrollment in a course with `TeacherId == teacherId`. Each student appears once (data-model.md `TeacherStudent.StudentId`).
    - Search: `EF.Functions.ILike` on `DisplayName` or `Email`, with `%`, `_` and `\` escaped.
    - Course: data-model.md `TeacherStudentFilter.CourseId` applies only within the teacher's own courses: an enrollment counts only if its course is the given one AND that course's `TeacherId == teacherId`, so another teacher's course returns an empty list, not an error.
    - Status: Enrolled = any Active; Left = none Active.
    - Order by data-model.md `TeacherStudent.DisplayName`, then `Id`.
  - **Step 2**: load those students' enrollments in the teacher's courses, with course title and status, filling data-model.md `TeacherStudent.Courses` (at least one, ordered by course title) and `TeacherStudentCourse.EnrollmentStatus` (Active or Withdrawn).
  - **Course options**: the teacher's courses with at least one enrollment, ordered by title.
  - Use `AsNoTracking` (research R4–R6). Depends on T038.
- [X] T040 [P] [US4] Add `GetTeacherStudentsQuery`, `GetTeacherStudentsResult` and `GetTeacherStudentsError { Forbidden }` in src/EducationPlatform.Application/Enrollments/UseCases/Queries/GetTeacherStudents/
- [X] T041 [P] [US4] Add `GetTeacherStudentsQueryValidator` in src/EducationPlatform.Application/Enrollments/UseCases/Queries/GetTeacherStudents/GetTeacherStudentsQueryValidator.cs, enforcing data-model.md `TeacherStudentFilter.Search`, `TeacherStudentFilter.Status` (`IsInEnum`), `TeacherStudentFilter.Page` and `TeacherStudentFilter.PageSize`
- [X] T042 [US4] Implement `GetTeacherStudentsQueryHandler` in src/EducationPlatform.Application/Enrollments/UseCases/Queries/GetTeacherStudents/GetTeacherStudentsQueryHandler.cs. It requires the Teacher role (research R4) and depends on T038, T040.
- [X] T043 [P] [US4] Add `GetMyStudentsRequest` (search, courseId, status as text, page, pageSize) and `GetMyStudentsResponse` (items, courses, paging) in src/EducationPlatform.Api/Endpoints/Enrollments/DTO/
- [X] T044 [US4] Add `GetMyStudentsEndpoint` in src/EducationPlatform.Api/Endpoints/Enrollments/GetMyStudentsEndpoint.cs:
  - `GET /api/me/students`, `Policies("TeacherOrAdmin")`.
  - Parse `status` case-insensitively; an unknown name is a 400 validation error.
  - Map avatars with `AvatarUrls`.
  - `Forbidden` → 403.
  - Depends on T042, T043.
- [X] T045 [P] [US4] Add types and `studentsApi.list(params)` in frontend/education-platform-web/src/features/students/types.ts and frontend/education-platform-web/src/features/students/api/students-api.ts
- [X] T046 [US4] Add `studentsQueryKeys` and `useMyStudents(params)` with placeholder data kept between pages in frontend/education-platform-web/src/features/students/hooks/use-my-students.ts (depends on T045)
- [X] T047 [P] [US4] Create frontend/education-platform-web/src/features/students/components/StudentsFilters.tsx:
  - Search box debounced by 300 ms.
  - Course select from `courses`, with archived ones marked.
  - Status select.
  - Clear filters; any change resets to page 1.
- [X] T048 [P] [US4] Create frontend/education-platform-web/src/features/students/components/StudentRow.tsx:
  - Avatar or initials, and the name linking to `/users/{studentId}`.
  - Email, an "Inactive" badge, and "Since" with the first enrollment date.
  - Course chips showing Enrolled or Left and "Archived". A Left chip with `wasRemoved` adds the hint "removed by you" (FR-013).
  - No action buttons (FR-021).
- [X] T049 [US4] Create frontend/education-platform-web/src/pages/StudentsPage.tsx:
  - Toolbar, rows, and Previous/Next paging.
  - States: skeleton, "No students yet" with a My courses link, "No student matches" with Clear filters, and error + Retry.
  - Depends on T046–T048.
- [X] T050 [US4] Route `/students` to `StudentsPage` instead of `PlaceholderPage`, keeping its `RoleProtectedRoute` guard, in frontend/education-platform-web/src/App.tsx
- [X] T051 [P] [US4] Page test in frontend/education-platform-web/src/pages/StudentsPage.test.tsx:
  - Rows show courses and statuses.
  - Search, course and status filters send the right params and reset the page.
  - Empty, no-match and error states show.
  - The profile link points to `/users/{studentId}`.
- [X] T052 [P] [US4] Add the `students.*` keys (title, subtitle, search, filters, statuses, Inactive, Archived, Since, removed by you, empty states, paging) in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: The teacher's Students page lists exactly their current and former students (SC-005), and search is
usable on large lists (SC-006).

---

## Phase 7: Polish & Quality Gates

**Purpose**: Every constitution gate, translations, and the quickstart

- [X] T053 [P] Check that every new key exists in en, ro and ru, and that no key shows untranslated (SC-007), in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json
- [X] T054 `dotnet format EducationPlatform.slnx --verify-no-changes`, `dotnet build EducationPlatform.slnx`, and the unit and architecture tests
- [X] T055 [P] `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web
- [ ] T056 Run specs/018-teacher-live-now-students/quickstart.md S1–S4 against the running API and web app, and record the results in the Notes section of specs/018-teacher-live-now-students/tasks.md. Record each exclusion check one by one: cancelled, completed, more than 7 days away, another teacher's course, withdrawn course and another teacher's student (FR-007, FR-015). The database queries behind them have no automated tests (constitution VI gap).

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on Setup; blocks US1, US2 and US3.
- **US1 (Phase 3)** and **US2 (Phase 4)**: depend on Phase 2. They touch different components but share
  LiveNowPage.tsx and its test (T020 and T028 edit the same page; do them one after the other).
- **US3 (Phase 5)**: depends on US1 and US2, because it checks their components for students.
- **US4 (Phase 6)**: depends only on Setup. It can run alongside Phases 2–5 (different backend folders and
  frontend features).
- **Polish (Phase 7)**: after the stories you ship.

### Within Each Story

- Tests come first and should fail before the implementation.
- Backend order: read model → repository interface → repository → query/result/error → handler → DTOs → endpoint.
- Frontend order: types/API → hook → components → page → route → translations.

### Parallel Opportunities

- Phase 2: T003, T004, T005, T008, T010 and T012 are separate files; T016 and T017 too.
- US2: T022, T023, T024 and T025 can run together.
- US4: T034–T037, T040, T041 and T043 together on the backend; T045, T047, T048 and T052 on the frontend.
- US4 as a whole can run while someone else does US1–US3.

## Parallel Example: User Story 4

```text
Backend:  T034 validator tests | T035 handler tests | T036 endpoint tests | T037 DTOs | T040 query/result/error | T041 validator | T043 API DTOs
Frontend: T045 types + API | T047 StudentsFilters | T048 StudentRow | T052 translations
Then:     T038 → T039 → T042 → T044   and   T046 → T049 → T050 → T051
```

## Parallel Example: Foundational + User Story 2

```text
T003 handler tests | T004 endpoint tests | T005 read model | T008 query/result/error | T010 DTOs | T012 FE types + API
then T006 → T007 → T009 → T011 and T013 → T014 → T015
US2: T022 | T023 | T024 | T025, then T026 → T027 → T028
```

---

## Implementation Strategy

### MVP First (US1)

1. Phase 1, then Phase 2.
2. Phase 3 (US1): teachers get back into a running class from "Live Now".
3. Stop and check quickstart S1 steps 1–6 for the live section.

### Incremental Delivery

1. Add US2: upcoming sessions and Start (quickstart S1 complete).
2. Add US3: students and Teacher + Student users (quickstart S2).
3. Add US4: the Students page (quickstart S3); it can also be built in parallel from the start.
4. Phase 7 gates and quickstart S4.

---

## Notes

- Ownership (AGENTS.md):
  - Backend tasks: `src/`, `tests/`.
  - Frontend tasks: `frontend/education-platform-web/`.
  - The contracts in `specs/018-teacher-live-now-students/contracts/` are the hand-off. The backend lands
    T011 and T044 before the frontend relies on the real responses.
- Line endings: CRLF for `.cs`, spec docs and translation JSON; LF for frontend TS/TSX.
- `.specify/feature.json` stays at 002; pass `018` to later spec-kit commands.

### Implementation notes (2026-12-07)

- Baseline before 018: build OK, 2076 unit tests; frontend 406 tests.
- Results: `dotnet format --verify-no-changes` clean; build 0 warnings; unit tests 2116 passed; architecture tests
  26 passed. Frontend: `npm run lint` clean, `npm run build` OK, `vitest` 52 files and 431 tests passed.
- T053: every new `liveNow.*`, `students.*`, `navigation.liveNow` and `pages.liveNow.subtitle` key is in en, ro
  and ru. The only key differences between the locales are older ones (plural forms and `roles.*`).
- T056 not run: quickstart S1–S4 needs the running API, web app and seeded accounts. The exclusion checks
  (cancelled, completed, more than 7 days away, another teacher's course, withdrawn course, another teacher's
  student) remain to be checked by hand.
- Deviations:
  - **Email (FR-013, research R5)**: 014 FR-005 says teachers MUST NOT receive any user's email, and the course
    roster does hide it from teachers, so R5's premise was wrong. `GET /api/me/students` returns `email: null`
    to teachers and searches by display name only, so email cannot be probed. An Admin who also teaches gets
    emails and email search. The search placeholder reads "Search by name". Confirmed by the user on
    2026-12-07; spec, research, data-model, contracts and quickstart were updated to match.
  - Status filter with a course filter: "Enrolled"/"Left" are judged within the selected course; without a
    course filter, across all of the teacher's courses (as in the contract).
  - Live Now refreshes every 30 s (research said 60 s) so changes show "within a minute", as in 016. The page
    re-reads the clock every 15 s (`useNow(15_000)`) so Start appears soon after its window opens.
  - `LiveClassesRoute` no longer uses `PlaceholderPage`; `App.tsx` no longer needs `useTranslation`.
  - Course filter options are a separate `TeacherCourseOption` read model (data-model.md had no name for it).
  - `pages.students.subtitle` changed from "View and manage..." to match the view-only page (FR-021).
