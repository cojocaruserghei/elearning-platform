---

description: "Task list for 010 Schedule UI"
---

# Tasks: Schedule UI

**Input**: Design documents from `/specs/010-schedule-ui/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: Included. Constitution Principle VI expects them for changed handlers, validators and
endpoints. Research R10 adds repository integration tests and Vitest tests for the date math.

**Organization**: Tasks are grouped by user story. The changed endpoint is in Phase 2, because every
story reads it. US3's backend part (role union and `isTeaching`) is built there as well, so US3 only
adds the label.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1, US2, US3)

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Application | `src/EducationPlatform.Application/CourseSessions/{DTO,Interfaces,UseCases/Queries/GetMyCourseSessions}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/Repositories/` |
| Api | `src/EducationPlatform.Api/Endpoints/CourseSessions/` (+ `DTO/`) |
| Unit tests | `tests/EducationPlatform.UnitTests/{Application,Api/Endpoints}/CourseSessions/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/CourseSessions/` |
| Frontend | `frontend/education-platform-web/src/{features/schedule/{api,hooks,components},pages,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm run test
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the frontend types every later task imports.

- [X] T001 Confirm the baseline: run every command in the Commands section of specs/010-schedule-ui/tasks.md and fix nothing yet; record any failure before starting
- [X] T002 [P] Create frontend/education-platform-web/src/features/schedule/types.ts with `MySession` (data-model.md `MySession.id`, `MySession.courseId`, `MySession.courseTitle`, `MySession.teacherDisplayName`, `MySession.title`, `MySession.description`, `MySession.startsAt`, `MySession.endsAt`, `MySession.status` reusing `CourseSessionStatus` from features/course-sessions/types.ts, `MySession.liveClassroomId` and `MySession.isTeaching`), `GetMySessionsResponse` (data-model.md, `{ sessions: MySession[] }`) and `ScheduleView` (data-model.md `ScheduleState.view`)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The changed `GET /api/me/course-sessions` (contracts/my-course-sessions-api.md), the date
math, and the frontend client. Backend owns the contract and ships it first (AGENTS.md).

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests (write first, see them fail)

- [X] T003 [P] Write tests in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetMyCourseSessionsQueryValidatorTests.cs:
  - data-model.md `GetMyCourseSessionsQuery.Statuses`: null and empty are valid; an undefined enum value is invalid; repeated values are valid.
  - data-model.md `GetMyCourseSessionsQuery.From` and `GetMyCourseSessionsQuery.To`: the existing rules still hold (both required, order, 62 days exactly passes, 62 days plus one second fails).
- [X] T004 [P] Update tests in tests/EducationPlatform.UnitTests/Application/CourseSessions/GetMyCourseSessionsQueryHandlerTests.cs for the role scope table in data-model.md:
  - Admin calls `GetAllWithCoursesAsync`.
  - Teacher only: `GetForUserWithCoursesAsync(user, includeTaught: true, includeEnrolled: false)`.
  - Student only: `(false, true)`.
  - Teacher and Student: `(true, true)`.
  - No known role: `Forbidden`.
  - data-model.md `MyCourseSession.IsTeaching` is true exactly when `CourseSessionWithCourse.TeacherId` is the caller, Admin included.
  - `Statuses` reach data-model.md `CourseSessionRange.Statuses` with duplicates removed.
- [X] T005 [P] Update tests in tests/EducationPlatform.UnitTests/Api/Endpoints/CourseSessions/GetMyCourseSessionsEndpointTests.cs:
  - A request with two `Status` values sends both as `Statuses`, and one with none sends null.
  - Each response item carries `IsTeaching` from data-model.md `MyCourseSession.IsTeaching`, plus the existing fields.
  - `Forbidden` maps to 403.
- [X] T006 [P] Update tests in tests/EducationPlatform.IntegrationTests/CourseSessions/CourseSessionRepositoryTests.cs for `GetForUserWithCoursesAsync` (data-model.md, Scope), replacing the cases for the two removed methods:
  - Taught courses only; Active enrollments only (Withdrawn and Removed excluded); both, with a session in a course the user teaches and attends returned once.
  - Several statuses at once; empty statuses means every status.
  - Ordered by `StartsAt`, then `Id`; only `StartsAt` in `[From, To)`.
  - data-model.md `CourseSessionWithCourse.TeacherId` is filled.
  - Also check `GetAllWithCoursesAsync` with a status list.

### Backend implementation

- [X] T007 Change src/EducationPlatform.Application/CourseSessions/DTO/CourseSessionRange.cs (`Status` → data-model.md `CourseSessionRange.Statuses`; data-model.md `CourseSessionRange.From` and `CourseSessionRange.To` unchanged) and src/EducationPlatform.Application/CourseSessions/DTO/CourseSessionWithCourse.cs (add data-model.md `CourseSessionWithCourse.TeacherId`)
- [X] T008 Replace `GetByTeacherWithCoursesAsync` and `GetByStudentWithCoursesAsync` with `GetForUserWithCoursesAsync(userId, includeTaught, includeEnrolled, range)` in src/EducationPlatform.Application/CourseSessions/Interfaces/ICourseSessionRepository.cs (data-model.md, Scope)
- [X] T009 Implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs:
  - One query with an `OR` scope (`course.TeacherId == userId` when taught; an Active enrollment exists when enrolled), so each session comes back once.
  - Filter on `Statuses` with `Contains` when not empty.
  - Project `course.TeacherId`.
  - Keep the order and the Open-classroom lookup for data-model.md `CourseSessionWithCourse.LiveClassroomId` as they are.
- [X] T010 Change src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/GetMyCourseSessionsQuery.cs to data-model.md `GetMyCourseSessionsQuery.Statuses`, and src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/GetMyCourseSessionsQueryValidator.cs to check each value with `IsInEnum` (`RuleForEach`), keeping the rules for data-model.md `GetMyCourseSessionsQuery.From` and `GetMyCourseSessionsQuery.To`
- [X] T011 [P] Create src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/MyCourseSession.cs (data-model.md `MyCourseSession.Item`, `MyCourseSession.IsTeaching`) and change src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/GetMyCourseSessionsResult.cs to `IReadOnlyList<MyCourseSession>`
- [X] T012 Rewrite the scope in src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetMyCourseSessions/GetMyCourseSessionsQueryHandler.cs:
  - Admin → all.
  - Otherwise, use the Teacher and Student roles as `includeTaught` and `includeEnrolled`; neither → `Forbidden`.
  - Build a `CourseSessionRange` with distinct statuses.
  - Set `IsTeaching` from `TeacherId` (research R2).
- [X] T013 Change src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/GetMyCourseSessionsRequest.cs (`Status` becomes `List<CourseSessionStatus>?`, bound from repeated `status` query values), src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/GetMyCourseSessionsResponse.cs (add `IsTeaching`) and src/EducationPlatform.Api/Endpoints/CourseSessions/GetMyCourseSessionsEndpoint.cs, per contracts/my-course-sessions-api.md
- [X] T014 Run the Phase 2 backend tests (T003–T006) until they pass. Then start the API and call `GET /api/me/course-sessions?from=…&to=…&status=Scheduled&status=Live` as a test Student. Confirm both values bind and `?status=Nope` is 400 (quickstart.md §3). If FastEndpoints doesn't bind the repeated value, fix the request binding in T013's files before going on

### Frontend foundation

- [X] T015 [P] Write tests in frontend/education-platform-web/src/features/schedule/calendar.test.ts:
  - Week start from `Intl.Locale` week info, with a Monday fallback.
  - data-model.md `VisibleRange.days`: 42 days for month, 7 for week, 1 for narrow week.
  - data-model.md `VisibleRange.requestFrom` and `VisibleRange.requestTo`: one day before, local midnights, never over 62 days.
  - DST: run with `process.env.TZ = 'Europe/Chisinau'` around the last Sunday of March and of October.
  - data-model.md `DaySegment.startMinute`, `DaySegment.endMinute`, `DaySegment.continuesBefore` and `DaySegment.continuesAfter` for a session crossing midnight; the 30-minute minimum height.
  - data-model.md `DaySegment.column` and `DaySegment.columns` for 2 and 3 overlapping sessions.
  - The data-model.md display rule `isShown` (Live; Scheduled before and after `endsAt`; Completed; Cancelled).
  - Parsing data-model.md `ScheduleState.view` and `ScheduleState.anchor` from the URL, with fallbacks for bad values.
- [X] T016 Create frontend/education-platform-web/src/features/schedule/calendar.ts with pure functions for everything T015 tests:
  - `weekStartDay`, `visibleRange(view, anchor, narrow, language)` returning data-model.md `VisibleRange.days`, `VisibleRange.requestFrom` and `VisibleRange.requestTo`, and `shiftAnchor`.
  - `daySegments` and `layoutOverlaps`, returning data-model.md `DaySegment.session`, `DaySegment.day`, `DaySegment.startMinute`, `DaySegment.endMinute`, `DaySegment.continuesBefore`, `DaySegment.continuesAfter`, `DaySegment.column` and `DaySegment.columns`.
  - `isShown(session, now)`, the data-model.md display rule `isShown`.
  - `parseScheduleParams` for data-model.md `ScheduleState.view` and `ScheduleState.anchor`.
  - Use `new Date(y, m, d)` for every day, and never add 24 hours in milliseconds (research R4–R6)
- [X] T017 [P] Create frontend/education-platform-web/src/features/schedule/api/schedule-api.ts:
  - `scheduleKeys` (`all`, and `range(from, to)` = `['me', 'course-sessions', from, to]`).
  - `scheduleApi.getMySessions(from, to)`, which sends `status=Scheduled&status=Live` through `apiClient.get` and builds the query with `URLSearchParams`.
- [X] T018 Create frontend/education-platform-web/src/features/schedule/hooks/use-my-sessions.ts:
  - `useQuery` on `scheduleKeys.range(requestFrom, requestTo)` with `placeholderData: keepPreviousData`.
  - Return the sessions filtered with `isShown(session, now)`, plus the query state.
  - Polling is added in US2 (T029).

**Checkpoint**: The API returns the new shape, and the frontend can load and lay out any range.

---

## Phase 3: User Story 1 - See my month and week (Priority: P1) 🎯 MVP

**Goal**: A Student opens `/schedule` and sees their courses' upcoming sessions in month and week
views, in local time.

**Independent Test**: As a student enrolled in two courses, open `/schedule`, see both courses'
upcoming sessions in the month view, and switch to week (quickstart.md §4).

- [X] T019 [P] [US1] Create frontend/education-platform-web/src/features/schedule/hooks/use-narrow-screen.ts: `matchMedia('(max-width: 767px)')` with a change listener, for data-model.md `ScheduleState.narrow`
- [X] T020 [P] [US1] Create frontend/education-platform-web/src/features/schedule/components/ScheduleSkeleton.tsx: a placeholder grid in the shape of the current view (contracts/schedule-page.md, States)
- [X] T021 [P] [US1] Create frontend/education-platform-web/src/features/schedule/components/SessionEntry.tsx:
  - A `button` showing course title, session title, local start–end (`formatTimeOfDay` from lib/date-time.ts) and teacher name (US1 AC2).
  - Its accessible name is `schedule.sessionLabel`.
  - Click or Enter navigates to `/courses/{courseId}` (FR-006).
  - It takes a `compact` prop for month cells.
- [X] T022 [P] [US1] Create frontend/education-platform-web/src/features/schedule/components/ScheduleToolbar.tsx:
  - Previous and Next, labelled for what they move by.
  - Today, and the Month/Week switch.
  - The title formatted with `Intl.DateTimeFormat(language)`.
  - The time zone label from `Intl.DateTimeFormat().resolvedOptions().timeZone` plus the short name (FR-003, research R5).
- [X] T023 [US1] Create frontend/education-platform-web/src/features/schedule/components/MonthView.tsx:
  - A 6×7 grid from data-model.md `VisibleRange.days`, with weekday headers from `Intl` and days outside the month dimmed.
  - Sessions on their local start day; at most 3 per cell, then `schedule.more`, which opens week view on that day.
- [X] T024 [US1] Create frontend/education-platform-web/src/features/schedule/components/WeekView.tsx:
  - A 24-hour grid with one column per day in data-model.md `VisibleRange.days` (1 when narrow).
  - Blocks placed from `daySegments` and `layoutOverlaps`, with `schedule.continues` markers.
  - Scrolled to the earlier of 07:00 and the first session.
  - A "now" line on today's column.
- [X] T025 [US1] Create frontend/education-platform-web/src/pages/SchedulePage.tsx:
  - Reads and writes data-model.md `ScheduleState.view` and `ScheduleState.anchor` in the URL through `parseScheduleParams`.
  - Uses `useNarrowScreen`, `visibleRange` and `useMySessions`.
  - Shows the skeleton on the first load; on error, `schedule.loadError` with Retry (`common.retry`) while keeping any data; and the empty state (`schedule.empty.title` with a link to `/courses`) when nothing in the visible days is shown (contracts/schedule-page.md, States).
- [X] T026 [US1] Replace the `/schedule` `PlaceholderPage` with `SchedulePage` inside the existing `ProtectedRoute` in frontend/education-platform-web/src/App.tsx
- [X] T027 [US1] Add the US1 keys from contracts/schedule-page.md (title, views, nav, timeZone, more, continues, sessionLabel, empty, loadError) in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json, with the plural forms per language

**Checkpoint**: US1 works for a Student: month, week, narrow day, navigation, languages and states.

---

## Phase 4: User Story 2 - Join a live session (Priority: P1)

**Goal**: Live sessions stand out, the page refreshes every 60 seconds while visible, and Join
appears once 004's classroom page exists.

**Independent Test**: Start a session as the teacher. As the student, see "Live" on the calendar
within 60 seconds without reloading, and see no Join button while the classroom page doesn't exist
(quickstart.md §5).

- [X] T028 [P] [US2] Create frontend/education-platform-web/src/features/schedule/classroom-link.ts with `classroomPath(liveClassroomId): string | null`, which returns `null` until 004's classroom route exists (research R8). Add a case to frontend/education-platform-web/src/features/schedule/calendar.test.ts (or its own `classroom-link.test.ts`) that pins the `null` result, so the change is deliberate when 004 lands
- [X] T029 [US2] Add polling to frontend/education-platform-web/src/features/schedule/hooks/use-my-sessions.ts:
  - `refetchInterval: 60_000`, `refetchIntervalInBackground: false`, `refetchOnWindowFocus: true` (FR-005, research R7).
  - Take `now` from the query's `dataUpdatedAt`, so `isShown` and the now line move with each refetch.
- [X] T030 [US2] Extend frontend/education-platform-web/src/features/schedule/components/SessionEntry.tsx:
  - A "Live" badge and highlighted border when Live.
  - A Join link when the session is Live, `liveClassroomId` is set and `classroomPath` returns a path. It stops propagation so the entry's own navigation doesn't run (FR-004, US2 AC1 and AC3).
- [X] T031 [US2] Add `schedule.live` and `schedule.join` in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: US1 and US2 work together. A session going Live shows up on an open page.

---

## Phase 5: User Story 3 - Teacher's schedule (Priority: P2)

**Goal**: Teachers see their own courses' sessions, Admins see all, and users with both roles see
taught sessions labelled "Teaching". The data comes from Phase 2 (T012).

**Independent Test**: As a user with both the Teacher and Student roles, see sessions you teach
labelled "Teaching" next to sessions you attend. As an Admin, see every course's sessions
(quickstart.md §6).

- [X] T032 [US3] Show the "Teaching" label in frontend/education-platform-web/src/features/schedule/components/SessionEntry.tsx when data-model.md `MySession.isTeaching` is true and the caller has the Student or Admin role. A Teacher-only user teaches every entry, so no label is shown (contracts/schedule-page.md, Session entry)
- [X] T033 [US3] Add `schedule.teaching` in en, ro and ru in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: All three stories work.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T034 [P] Update the FR-013 note in specs/003-course-sessions/spec.md (`status` may repeat; items carry `isTeaching`; users with both roles get both lists, per 010), and set Status and an Implementation Notes section in specs/010-schedule-ui/spec.md. Don't touch reviewer-owned checklist markers in specs/010-schedule-ui/checklists/
- [X] T035 [P] Check that every new `schedule.*` key exists in en, ro and ru with the right plural forms, and that no user-facing text in features/schedule/ or pages/SchedulePage.tsx is hard-coded
- [X] T036 Run every command in the Commands section and fix what fails
- [X] T037 Run quickstart.md §3–§7 against the local stack, and record the results in specs/010-schedule-ui/spec.md *(done 2026-12-06; results and the parts not checked are in spec.md Implementation Notes)*

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: needs Phase 1. Blocks every story. The backend tasks (T003–T014) and the frontend tasks (T015–T018) can run side by side; T017 only needs the contract.
- **US1 (Phase 3)**: needs Phase 2.
- **US2 (Phase 4)**: needs T018 (hook) and T021 (SessionEntry) from US1, because it extends them. T028 needs nothing.
- **US3 (Phase 5)**: needs T012 (backend) and T021 (SessionEntry).
- **Polish (Phase 6)**: needs the stories in scope.

### Within each phase

- Tests are written first and fail before their implementation task.
- On the backend: DTOs → interface → repository → query and validator → handler → endpoint.
- The endpoint and its binding check (T014) come before the frontend relies on the new fields (contract first, AGENTS.md).
- Translation tasks come last in each story.
- T021, T030 and T032 touch the same file, so they run in story order.

### Parallel opportunities

- T002 beside T001.
- Phase 2: T003, T004, T005 and T006 together; T011 beside T010; T015 and T017 beside the whole backend track.
- US1: T019, T020, T021 and T022 together, then T023 and T024, then T025 → T026 → T027.
- US2: T028 beside T029.

## Parallel Example: Phase 2

```text
Together: T003 (validator tests), T004 (handler tests), T005 (endpoint tests), T006 (repository tests)
Backend: T007 → T008 → T009, T010 + T011 → T012 → T013 → T014
Frontend at the same time: T015 → T016, T017 → T018
```

## Parallel Example: User Story 1

```text
Together: T019, T020, T021, T022
Then: T023 and T024 (different files)
Then: T025 → T026 → T027
```

---

## Implementation Strategy

### MVP first (US1 + US2)

1. Phase 1 and Phase 2. **Validate**: the backend tests pass and the repeated `status` binds (T014).
2. Phase 3 (US1). **Validate**: quickstart.md §4 as a Student.
3. Phase 4 (US2). Both stories are P1, and polling is what keeps the page current. **Validate**:
   quickstart.md §5.

### Incremental delivery

1. Add US3 (Phase 5), a small frontend change on top of Phase 2's backend. **Validate**:
   quickstart.md §6.
2. Polish, then quickstart.md §7 (SC-001 timing).

---

## Notes

- 010 has no schema change and no new dependency (plan.md).
- Join stays hidden until 004's frontend changes `classroomPath` (research R8).
- Work stays on `develop` unless a branch is asked for. Commit only when asked.
- Avoid: role logic or `isTeaching` in the endpoint; adding 24 hours in milliseconds; reading the clock in the backend handler (it doesn't need it).
