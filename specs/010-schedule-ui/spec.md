# Feature Specification: Schedule UI

**Feature Branch**: `010-schedule-ui` (not created yet)

**Created**: 2026-12-04

**Status**: Implemented (2026-12-06)

**Input**: Flow modeling, 2026-12-04: "As student, I can see the calendar of live sessions of all courses
I'm enrolled now". `/schedule` is a placeholder page today.

**Depends on**:
- [003-course-sessions](../003-course-sessions/spec.md): `GET /api/me/course-sessions` with a date range, status filter, `teacherDisplayName` and `liveClassroomId` (003 FR-013).
- [004-live-classrooms](../004-live-classrooms/spec.md): the classroom page opened by Join.

## Clarifications

### Session 2026-12-04

- Q: Which views? → A: Month and week.
- Q: Which sessions are shown? → A: Only upcoming (Scheduled, not yet ended) and Live ones. Completed and Cancelled sessions never show.
- Q: Can a Live session be joined from the calendar? → A: Yes, with a Join button.
- Q: Reminders? → A: A morning digest by email and in the app; specified in [011-notifications](../011-notifications/spec.md).
- Q: Calendar export (iCal)? → A: Not now. Recorded as a future item.
- Q: Which time zone? → A: The browser's local time, labelled.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See my month and week (Priority: P1)

A student opens Schedule and sees the sessions of all courses they're actively enrolled in.

**Why this priority**: Students need to know when their classes are.

**Independent Test**: As a student enrolled in two courses, open `/schedule` and see both courses'
upcoming sessions in the month view, and switch to week.

**Acceptance Scenarios**:

1. **Given** a Student, **When** they open `/schedule`, **Then** the month view shows the current month (below 768 px, the week view shows today) with sessions from courses where their enrollment is Active.
2. **Given** a session entry, **Then** it shows the course title, session title, local start and end time, and teacher display name.
3. **Given** the week view, **Then** sessions are placed by local time; on narrow screens it shows one day at a time.
4. **Given** previous and next buttons and "Today", **Then** the view moves and loads that range (at most 62 days per request).
5. **Given** a withdrawn or removed enrollment, **Then** that course's sessions disappear.
6. **Given** Completed or Cancelled sessions, **Then** they are not shown.

---

### User Story 2 - Join a live session (Priority: P1)

A Live session shows a Join button that opens its classroom.

**Independent Test**: Start a session as the teacher; as the student, see "Live" on the calendar and
press Join.

**Acceptance Scenarios**:

1. **Given** a Live session, **Then** it is highlighted with a "Live" label and a Join button that opens the classroom using `liveClassroomId`.
2. **Given** the page is open, **Then** the data refreshes every 60 seconds while the tab is visible, so a session going Live appears without reloading.
3. **Given** the classroom page doesn't exist yet (004 Gap 12), **Then** the Join button is hidden.

---

### User Story 3 - Teacher's schedule (Priority: P2)

A teacher sees the sessions of the courses they own on the same page, and Admins see all sessions.

**Acceptance Scenarios**:

1. **Given** a Teacher, **Then** the calendar shows their own courses' upcoming and Live sessions, with Join (as moderator) on Live ones.
2. **Given** a user with both roles, **Then** taught and attended sessions are shown together, with a "Teaching" label on taught ones.
3. **Given** an Admin, **Then** the calendar shows all sessions (the 62-day limit keeps it bounded).

### Edge Cases

- A session crossing midnight local time: shown on its start day in the month view, spanning both days in the week view.
- Daylight saving changes: times come from UTC values and are converted by the browser.
- No sessions in range: "No sessions planned" with a link to the student's courses.
- A past month or week stays reachable with the arrows. Its empty state says that past sessions aren't shown.
- A session is rescheduled while the page is open: the next refresh shows the new time.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: `/schedule` MUST show month and week views of sessions from 003 FR-013, filtered to Scheduled (not yet ended) and Live.
- **FR-002**: Each request MUST cover only the visible range plus overflow days, never more than 62 days.
- **FR-003**: Times MUST be shown in browser local time with the time zone labelled; the API sends UTC.
- **FR-004**: Live sessions MUST show Join, which opens the 004 classroom by `liveClassroomId`.
- **FR-005**: The page MUST refetch every 60 seconds while visible (TanStack Query `refetchInterval`).
- **FR-006**: Clicking a session MUST open its course page.
- **FR-007**: All text MUST be translated in en, ro and ru, and dates formatted with the active UI language.

### Key Entities

- None new.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| View schedule | all sessions | own courses | Active enrollments | 003 US5 |
| Join from schedule | ✅ | own courses | Active enrollments | 004 |

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/me/course-sessions?from&to&status` (changed, 003 FR-013; `status` may repeat) | Authenticated | 200, sessions in range ordered by `startsAt`, each with `isTeaching`; users with the Teacher and Student roles get both lists, each session once | 400 missing range, over 62 days, or an unknown `status` |

## Frontend Experience

- **Screens / routes affected**: `/schedule` (replaces the placeholder).
- **Who sees it**: all authenticated users.
- **Empty / loading / error states**: as in Edge Cases; skeleton grid while loading; retry on error.
- **Localization**: en, ro, ru; month and weekday names from the active language.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A student sees all of this week's sessions within 2 seconds of opening `/schedule`.
- **SC-002**: A session that goes Live appears as Live on an open schedule page within 60 seconds.

## Assumptions

- The calendar is a custom grid built on `Intl` and native `Date`, with no new library (research R3). The first day of the week comes from the language (`Intl.Locale` week info: Sunday for en, Monday for ro and ru), with Monday as the fallback.
- **Future item:** an iCal feed URL per user for Google or Outlook calendars.

## Implementation Notes

- **Backend** (2026-12-06):
  - `GET /api/me/course-sessions` accepts repeated `status` values and returns `isTeaching` on each item.
  - Admins see every session. Other users get the sessions of the courses they teach (Teacher role) and of the courses where their enrollment is Active (Student role), from one query with `OR`, so each session comes back once (`ICourseSessionRepository.GetForUserWithCoursesAsync`).
  - FastEndpoints can't bind a repeated enum query value into a list: it builds the unquoted array `[Scheduled,Live]`, which isn't valid JSON. So `status` binds as `List<string>`, and the endpoint parses the names, ignoring case. A number, an empty value or an unknown name gives 400 with `errors.status`, and the query isn't sent.
- **Frontend**:
  - `/schedule` is `SchedulePage`, with `features/schedule/` holding `calendar.ts` (date math), the API, the hooks (60-second polling while the tab is visible), `MonthView`, `WeekView`, `SessionEntry`, `ScheduleToolbar` and `ScheduleSkeleton`.
  - The view and date are in the URL (`?view=week&date=2026-12-07`).
  - Join stays hidden because `classroomPath()` returns null until 004's classroom page exists (US2 AC3).
- **Verification**: see [quickstart.md](./quickstart.md).
  - Backend: unit (1356), architecture (26) and integration (138) tests.
  - Frontend: 163 tests, including the DST and midnight cases in `calendar.test.ts` and the rendered page in `SchedulePage.test.tsx`.
  - §3 was checked against the local API on 2026-12-06 with throwaway accounts:
    - Repeated `status` binds; a single value still works; `status=Nope` is 400; a 63-day range is 400.
    - A user with both roles gets their taught course (`isTeaching: true`) and their enrolled course (`isTeaching: false`), each session once. A Teacher-only user sees `isTeaching: true` on every session.
  - §4–§7 were checked in the browser on 2026-12-06, signed in as a test user with the Teacher and Student roles:
    - **Month view**: the current month, entries with course, session, time and teacher, "Live" and "Teaching" labels, "+1 more" opening that day in the week view, and the time zone label.
    - **Week view**: blocks at local times, two overlapping sessions side by side, a session crossing midnight split over both days with "continues" markers, and the now line.
    - **Navigation**: requests spanned 43 days (month) and 8 days (week). Reloading kept `?view` and `?date`.
    - **Narrow screen (375 px)**: defaults to week view with one day, and the arrows move by a day.
    - **Languages**: ro and ru change every label, the date formats and the first day of the week (Monday).
    - **Other checks**:
      - Clicking a session opens `/courses/{courseId}`.
      - An empty month shows "No sessions planned".
      - With the API stopped, the error and "Try again" appear, and "Try again" loads the data once the API is back.
    - **Going Live**: a session set to Live in the database showed as Live without a reload, on the next 60-second refresh. Join stayed hidden.
    - **SC-001**: the first entry showed about 0.65 s after navigation, with the API response at 0.4 s. That run had 9 sessions, not 20.
    - **Fixes from this check**: month entries now give the course title its own line, because the badges squeezed it to one letter. The toolbar title upper-cases only its first letter; CSS `capitalize` had given "7–13 Дек. 2026 Г.".
    - **Not checked**: refetches pausing in a background tab, rescheduling, Withdrawn and Admin accounts in the browser. The API and integration tests cover the last two.
