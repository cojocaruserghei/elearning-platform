# Feature Specification: Schedule UI

**Feature Branch**: `010-schedule-ui` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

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

1. **Given** a Student, **When** they open `/schedule`, **Then** the month view shows the current month with sessions from courses where their enrollment is Active.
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
| `GET /api/me/course-sessions?from&to&status` (changed, 003 FR-013) | Authenticated | 200, sessions in range ordered by `startsAt` | 400 missing range or over 62 days |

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

- The calendar is built either with a library (e.g. FullCalendar) or a custom grid with `date-fns`; the plan decides.
- **Future item:** an iCal feed URL per user for Google or Outlook calendars.
