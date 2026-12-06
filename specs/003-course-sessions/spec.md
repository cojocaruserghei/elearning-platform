# Feature Specification: Course Sessions

**Feature Branch**: `feature/course_sessions` (historical; merged into `main`)

**Created**: 2026-12-04

**Status**: migrated

**Input**: Reverse-engineered from existing code. Sources:
- `src/EducationPlatform.Domain/Entities/CourseSession.cs`
- `src/EducationPlatform.Application/CourseSessions/`
- `src/EducationPlatform.Api/Endpoints/CourseSessions/`
- `CourseSessionRepository`
- the unit tests in `tests/EducationPlatform.UnitTests/**/CourseSessions/`

**Depends on**:
- [001-course-management](../001-course-management/spec.md): sessions belong to a course, and the course's teacher manages them.
- [002-enrollments](../002-enrollments/spec.md): students see the sessions of courses they're actively enrolled in.

**Used by**: LiveClassrooms (not yet migrated). Starting a session opens its live classroom, and
completing it closes the classroom.

> This spec describes what the system **does today**. Behavior that looks unintended or undefined is
> listed under [Known Gaps](#known-gaps) rather than corrected here.

## Clarifications

### Session 2026-12-04

- Q: Can a session be created or rescheduled with a start time in the past? → A: No. Create and reschedule fail with 400 when `startsAt` is earlier than the current server time.
- Q: When can a teacher start a scheduled session? → A: From 15 minutes before `startsAt` until `endsAt`. Outside that window, Start returns 409 with a message.
- Q: What happens to a session still Live after its end time? → A: Nothing automatic. It stays Live until the teacher or an admin completes it. This is intended.
- Q: Should a session that overlaps another session be refused? → A: Yes, per teacher. Create and reschedule return 409 when the new time range overlaps another Scheduled or Live session of any course taught by the same teacher.
- Q: Can sessions of an archived course still be changed? → A: No. Every session command (create, edit, reschedule, start, complete, cancel) returns 409 "Course is archived."
- Q: What does the calendar (010) need from "my sessions"? → A: A required date range (at most 62 days), an optional status filter, ordering by `startsAt`, and `teacherDisplayName` and `liveClassroomId` on each item. *(Flow modeling 2026-12-04.)*
- Q: Must the teacher explain a reschedule or cancellation? → A: Yes. A required reason of 1–500 characters, stored on the session and sent to students. *(Flow modeling 2026-12-04.)*
- Q: Are students notified about session changes? → A: Always, on create, reschedule and cancel, in the app and by email (email opt-out applies). No "notify" checkbox. *(Flow modeling 2026-12-04.)*
- Q: Is a session recorded? → A: Always. Starting a session starts the recording (013); a recording failure never blocks the start. *(Flow modeling 2026-12-04.)*
- Q: What happens to invitations when the course starts? → A: The first time any session of a course starts, all Pending invitations (008) expire in the same save. *(Flow modeling 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Schedule a session (Priority: P1)

A course's teacher, or an admin, adds a scheduled lesson to a course: a title, optional description,
and start and end times.

**Why this priority**: Sessions are the lessons of a course. Live classes can't happen without them.

**Independent Test**: As the course's teacher, call `POST /api/courses/{courseId}/sessions` with a
title and a valid time range. The response is 201 with a Scheduled session.

**Acceptance Scenarios**:

1. **Given** the owning Teacher or an Admin and a Draft or Published course, **When** they create a session with a title and `endsAt > startsAt`, **Then** a Scheduled session is created (201).
2. **Given** an Archived course, **When** a session is created, **Then** 409 "Course is archived."
3. **Given** `startsAt` earlier than the current server time, **When** a session is created or rescheduled, **Then** 400. *(Clarified 2026-12-04; done 2026-12-05, T040.)*
4. **Given** a time range that overlaps another Scheduled or Live session of any course taught by the same teacher, **When** a session is created, **Then** 409 ProblemDetails "Session overlaps another session." The course's teacher is checked, also when an admin schedules. *(Clarified 2026-12-04; done 2026-12-05, T041.)*
5. **Given** `endsAt <= startsAt`, an empty title, a title over 200 characters, or a description over 4000 characters, **When** submitted, **Then** validation fails (400).
6. **Given** another teacher's course or a Student, **When** they create a session, **Then** 403.
7. **Given** a course ID that doesn't exist, **When** a session is created, **Then** 404.

---

### User Story 2 - Edit or reschedule a session (Priority: P2)

The teacher or an admin changes a scheduled session's title and description, or moves it to a new
time.

**Why this priority**: Schedules change. A session that can't be moved has to be cancelled and
created again.

**Independent Test**: Reschedule a Scheduled session (`PUT .../sessions/{id}/schedule`, with a reason) or edit
its details (`PUT .../sessions/{id}`). Both return 204, and the list shows the new values.

**Acceptance Scenarios**:

1. **Given** a Scheduled session, **When** the owning Teacher or an Admin updates its title and description, **Then** they are saved trimmed (204).
2. **Given** a Scheduled session, **When** they reschedule it with `endsAt > startsAt`, a start time that isn't in the past, a reason of 1–500 characters, and no overlap with the teacher's other Scheduled or Live sessions (the session itself is ignored), **Then** the new times and the trimmed reason are saved (204). A past start or a missing reason returns 400 and an overlap returns 409.
3. **Given** a session that is Live, Completed or Cancelled, **When** someone edits or reschedules it, **Then** 409 ProblemDetails ("Session cannot be edited." or "Session cannot be rescheduled.").
4. **Given** a session ID that belongs to a different course than the one in the URL, **When** someone acts on it, **Then** 404.
5. **Given** a session of an Archived course, **When** someone edits or reschedules it, **Then** 409 "Course is archived." *(Clarified 2026-12-04; done 2026-12-05, T042.)*

---

### User Story 3 - Run a session: start, complete, cancel (Priority: P1)

The teacher or an admin starts a scheduled session, which opens its live classroom. Afterwards they
complete it, which closes the classroom. A session that won't take place can be cancelled while it is
still Scheduled.

**Why this priority**: Starting a session is how a live class begins.

**Independent Test**: Start a Scheduled session: 204, the session is Live, and a LiveClassroom exists.
Complete it: 204, the session is Completed, the classroom is closed, and connected clients receive
`ClassroomClosed`.

**Acceptance Scenarios**:

1. **Given** a Scheduled session, **When** the owning Teacher or an Admin starts it, **Then** it becomes Live and a new LiveClassroom is created for it (204).
2. **Given** a Live session, **When** they complete it, **Then** it becomes Completed, its classroom is closed, the classroom's raised hands are cleared from Redis, and a SignalR `ClassroomClosed` message is sent to the `classroom-{id}` group (204).
3. **Given** a Scheduled session, **When** they cancel it (`DELETE .../sessions/{id}` with a JSON body `{ "reason": "..." }`, 1–500 characters), **Then** it becomes Cancelled with the reason stored (204). The record is kept. A missing reason returns 400.
4. **Given** a Scheduled session, **When** someone starts it earlier than 15 minutes before `startsAt` or after `endsAt`, **Then** 409 ProblemDetails "Session is outside its start window." *(Clarified 2026-12-04; done 2026-12-05, T040.)*
5. **Given** a session that isn't Scheduled, **When** someone starts or cancels it, **Then** 409 ProblemDetails. **Given** a session that isn't Live, **When** someone completes it, **Then** 409 ProblemDetails.
6. **Given** a session of an Archived course, **When** someone starts, completes or cancels it, **Then** 409 "Course is archived." *(Clarified 2026-12-04; done 2026-12-05, T042.)*
7. **Given** another teacher's course or a Student, **When** they try any of these, **Then** 403.

---

### User Story 4 - See a course's sessions (Priority: P1)

Anyone involved in a course sees all of its sessions in time order: the teacher, an admin, or an
actively enrolled student.

**Why this priority**: This is how students find out when lessons take place.

**Independent Test**: As an enrolled student, call `GET /api/courses/{courseId}/sessions`. The response
is 200 with the sessions ordered by `startsAt`.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they request any course's sessions, including an archived course, **Then** all sessions are returned, earliest `startsAt` first.
2. **Given** the owning Teacher, **When** they request the sessions, **Then** all sessions are returned. **Given** another teacher, **Then** 403.
3. **Given** a Student with an **Active** enrollment, **When** they request the sessions, **Then** all sessions are returned, in every status.
4. **Given** a Student who is not enrolled or has withdrawn, **When** they request the sessions, **Then** 403.
5. **Given** a course ID that doesn't exist, **Then** 404. **Given** a course with no sessions, **Then** an empty list.

---

### User Story 5 - My schedule across courses (Priority: P2)

Each user sees one combined list of sessions from all the courses they're part of, with each
course's title.

**Why this priority**: This is the data behind a "Schedule" page. The page itself isn't built yet.

**Independent Test**: Call `GET /api/me/course-sessions?from=...&to=...` as each role and check the set returned.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they request their schedule, **Then** every session in the system is returned.
2. **Given** a Teacher, **When** they request their schedule, **Then** sessions of all courses they own are returned.
3. **Given** a Student, **When** they request their schedule, **Then** sessions of courses they're **actively** enrolled in are returned.
4. **Given** any role, **Then** only sessions whose `startsAt` is in `[from, to)` are returned, ordered by `startsAt`, with every status unless `status` is given, not paged, and each with the course title, `teacherDisplayName` and `liveClassroomId` (set only while Live).
5. **Given** a missing `from` or `to`, `to <= from`, or a range over 62 days, **Then** 400.
6. **Given** a user with no recognized role, **Then** 403.

---

### Edge Cases

- A session can't be created or rescheduled with a start time in the past (FR-003a). A start of exactly now is allowed.
- A session can only be started from 15 minutes before `startsAt` until `endsAt`, both ends included (FR-005a).
- A Scheduled session whose `endsAt` has passed can no longer be started. It can still be cancelled.
- A Live session that is never completed stays Live, with its classroom open, until the teacher or an admin completes it. Nothing completes it automatically, and this is intended (clarified 2026-12-04).
- A Live session can't be cancelled. It can only be completed.
- Sessions can't overlap other Scheduled or Live sessions of the same teacher, across all of their courses (FR-003b). Back-to-back sessions (one ends exactly when the next starts) don't overlap. Completed and Cancelled sessions are ignored. Two requests at the same moment can still both pass the check; there is no database constraint.
- If an admin changes a course's teacher (001), the new teacher's sessions may already overlap. The rule is checked only when sessions are created or rescheduled.
- No session of an Archived course can be changed (FR-002). Every session command checks this before the session status, so the answer is 409 "Course is archived." even for a Cancelled or Completed session.
- A course can't be archived while one of its sessions is Live (001 FR-006a), so a Live session never ends up on an Archived course.
- If a session is started or changed at the same moment its course is archived, the later of the two saves fails and changes nothing (001 FR-006a). When the session command is the later one, it answers 409 "Session was changed by another request." (T049).
- Students with an active enrollment still see sessions after the course is unpublished.
- "Cancel" uses HTTP `DELETE` with a JSON body carrying the reason, but nothing is deleted; the session becomes Cancelled.
- Archiving a course (001) cancels its Scheduled sessions without a reason, so their `LastChangeReason` is null.
- After completion, clearing raised hands (Redis) and sending `ClassroomClosed` (SignalR) are best effort. If either fails, the failure is logged and the request still answers 204.
- Each session can have only one live classroom (unique `CourseSessionId` in `LiveClassrooms`). Because only a Scheduled session can be started, a second classroom is never created.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only the owning Teacher of a course or an Admin MUST be able to create, edit, reschedule, start, complete or cancel its sessions.
- **FR-002**: Every session command (create, edit, reschedule, start, complete, cancel) MUST be refused with 409 "Course is archived." for Archived courses. Draft and Published courses are allowed. Reading sessions is still allowed. *(Clarified 2026-12-04; done 2026-12-05, T042.)*
- **FR-003**: A session MUST have a title (1–200 characters after trimming), an optional description (up to 4000 characters), and `endsAt` strictly after `startsAt`.
- **FR-003a**: Creating or rescheduling a session MUST be refused (400) when `startsAt` is earlier than the current server time (`TimeProvider`). *(Clarified 2026-12-04; done 2026-12-05, T040.)*
- **FR-003b**: Creating or rescheduling a session MUST be refused (409 ProblemDetails) when `[startsAt, endsAt)` overlaps another Scheduled or Live session of any course taught by the same teacher. *(Clarified 2026-12-04; done 2026-12-05, T041.)*
- **FR-004**: New sessions MUST start as Scheduled.
- **FR-005**: Editing, rescheduling, starting and cancelling MUST be allowed only while Scheduled. Completing MUST be allowed only while Live.
- **FR-005a**: Starting MUST be allowed only from 15 minutes before `startsAt` until `endsAt`, using server time. Outside that window it MUST return 409 ProblemDetails. *(Clarified 2026-12-04; done 2026-12-05, T040.)*
- **FR-006**: Starting a session MUST create its LiveClassroom in the same save.
- **FR-007**: Completing a session MUST close its LiveClassroom (if any), clear the classroom's raised hands, and tell connected clients `ClassroomClosed`. The use case does all three; the last two run after the save and are best effort.
- **FR-008**: Every action on a session MUST check that the session belongs to the course in the URL, and answer 404 if it doesn't.
- **FR-009**: The course session list MUST be visible to Admins, the owning Teacher, and students with an Active enrollment, ordered by `startsAt`.
- **FR-010**: "My sessions" MUST return all sessions for Admin, sessions of own courses for Teacher, and sessions of actively enrolled courses for Student, with each course's title.
- **FR-011**: Sessions MUST NOT be hard-deleted. Cancelling replaces deletion.
- **FR-012**: All times MUST come from server UTC time (`TimeProvider`).
- **FR-013**: `GET /api/me/course-sessions` MUST require `from` and `to` (span at most 62 days, else 400), accept an optional `status` filter, order by `startsAt`, and include `teacherDisplayName` and `liveClassroomId` (when Live) on each item. *(Flow modeling 2026-12-04; done 2026-12-05, T043.)* *(010, 2026-12-06: `status` may repeat; each item carries `isTeaching`; a user with the Teacher and Student roles gets both lists, each session once.)*
- **FR-014**: Reschedule and cancel MUST require a `reason` of 1–500 characters, stored as the session's `LastChangeReason`. *(Flow modeling 2026-12-04; done 2026-12-05, T046.)*
- **FR-015**: Create, reschedule and cancel MUST notify the course's Active-enrollment students through an Application `ISessionChangeNotifier` called by the use case, stored in the same save ([011](../011-notifications/spec.md)). The notification carries the description (create) or the reason. *(Flow modeling 2026-12-04; implemented by 011 on 2026-12-05.)*
- **FR-016**: Start MUST start the session recording through `ISessionRecorder` ([013](../013-session-recordings/spec.md)) after the session and classroom are saved. A recording failure MUST NOT fail the start. *(Flow modeling 2026-12-04; not implemented yet, see Gap 15.)*
- **FR-017**: The first start of any session of a course MUST expire the course's Pending invitations ([008](../008-course-invitations/spec.md)) in the same save. *(Flow modeling 2026-12-04; implemented by 008 on 2026-12-06.)*

### Key Entities

- **CourseSession** (`Domain/Entities/CourseSession.cs`): ID, CourseId, Title, optional Description,
  StartsAt, EndsAt, Status, optional LastChangeReason (up to 500), CreatedAt, UpdatedAt. Methods: `Create`,
  `UpdateDetails`, `Reschedule`, `IsInStartWindow`, `Start`, `Complete`, `Cancel`. It belongs to **Course** (`Course.Sessions`).
- **CourseSessionStatus** (enum): `Scheduled = 1`, `Live = 2`, `Completed = 3`, `Cancelled = 4`.
- **CourseSessionWithCourse** (Application read model): a session plus its course title, the teacher's
  display name and the open classroom's ID while Live.
- **CourseSessionRange** (Application): the `[from, to)` range and optional status of "my sessions".
- **LiveClassroom** (owned by the LiveClassrooms feature): created when a session starts and closed
  when it completes.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Create / edit / reschedule | ✅ | ✅ own course | ❌ (403) | `course.TeacherId == current user` |
| Start / complete / cancel | ✅ | ✅ own course | ❌ (403) | same |
| List a course's sessions | ✅ any course | ✅ own course | ✅ if Active enrollment | otherwise 403 |
| My sessions | ✅ all | ✅ own courses | ✅ enrolled courses | — |

All endpoints use the `AuthenticatedUser` policy. Role and ownership checks happen in the handlers.

## Business Rules & State Transitions

```text
   create
     │
     ▼
 Scheduled ── start ──► Live ── complete ──► Completed
     │         (opens         (closes classroom,
     │       LiveClassroom)    clears hands, notifies)
   cancel
     ▼
 Cancelled

 Scheduled only: edit details, reschedule
```

- **BR-001**: Start, cancel, edit and reschedule need Scheduled, or 409.
- **BR-001a**: Start also needs the current time to be inside the start window (`startsAt` − 15 minutes to `endsAt`), or 409.
- **BR-002**: Complete needs Live, or 409.
- **BR-003**: Completed and Cancelled are final.
- **BR-003a**: Every command also needs the course not to be Archived, or 409 "Course is archived."
- **BR-003b**: Create and reschedule need a start time that isn't in the past (400), and no overlap with the same teacher's other Scheduled or Live sessions (409).
- **BR-004**: The handlers return a typed error for each of these. The entity also throws
  `InvalidOperationException` (state) or `ArgumentException` (time range or title) as a backstop.

## API Surface

| Operation | Route | Success | Failures |
|-----------|-------|---------|----------|
| Create | `POST /api/courses/{courseId}/sessions` | 201 + session + `Location` | 400 (incl. past start), 403, 404, 409 archived or overlap (ProblemDetails) |
| List course sessions | `GET /api/courses/{courseId}/sessions` | 200 `{ sessions: [...] }` | 403, 404 |
| Edit details | `PUT /api/courses/{courseId}/sessions/{sessionId}` | 204 | 400, 403, 404, 409 (status, archived, concurrent change) |
| Reschedule | `PUT /api/courses/{courseId}/sessions/{sessionId}/schedule` + `{ startsAt, endsAt, reason }` | 204 | 400 (incl. past start, missing reason), 403, 404, 409 (status, overlap, archived, concurrent change) |
| Start | `POST /api/courses/{courseId}/sessions/{sessionId}/start` | 204 | 403, 404, 409 (status, outside start window, archived, concurrent change) |
| Complete | `POST /api/courses/{courseId}/sessions/{sessionId}/complete` | 204 + SignalR `ClassroomClosed` | 403, 404, 409 (status, archived, concurrent change) |
| Cancel | `DELETE /api/courses/{courseId}/sessions/{sessionId}` + `{ reason }` | 204 | 400 (missing reason), 403, 404, 409 (status, archived, concurrent change) |
| My sessions | `GET /api/me/course-sessions?from=&to=&status=` | 200 `{ sessions: [...] }` | 400 (range), 403 |

All endpoints use the `AuthenticatedUser` policy. "Course not found", "session not found" and
"session belongs to another course" all return 404. Every 409 is ProblemDetails with a title and detail.

## Data & Migrations

- **Table**: `CourseSessions`, created by `20261201134614_AddCourseSessions`. `LastChangeReason` was added
  by `20261205030612_AddCourseSessionLastChangeReason`.
- **Columns**: `Title` (required, max 200), `Description` (max 4000), `Status` (stored as an integer),
  and the time columns.
- **Foreign key**: `CourseId` → `Courses`, delete restricted (configured from `Course.Sessions`).
- **Indexes**: `CourseId`, `StartsAt`.
- **Database checks**: there is no check constraint for `EndsAt > StartsAt`. Only the validator and
  the entity enforce it.
- **Retention**: rows are never deleted.

## Realtime Behavior

- **Live updates**: completing a session sends `ClassroomClosed(classroomId)` to the SignalR group
  `classroom-{classroomId:N}`. The Complete handler calls the Application interface `IClassroomNotifier`,
  implemented with `IHubContext<ClassroomHub>` by `SignalRClassroomNotifier` in Api.
- **Video**: starting a session creates the `LiveClassroom` record. Creating the LiveKit room and
  issuing tokens belong to the LiveClassrooms feature.

## Frontend Experience

**Not implemented.** The `/schedule` route renders a `PlaceholderPage`. No code calls the session
endpoints, and the course details page doesn't list sessions.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every allowed status change in the diagram succeeds and every forbidden one returns 409. The domain tests and every command handler's tests cover this (since 2026-12-05).
- **SC-002**: Starting a session always creates exactly one LiveClassroom, and completing it always closes the classroom.
- **SC-003**: Students see sessions only for courses they're actively enrolled in. Covered by `GetCourseSessionsQueryHandlerTests`, `GetMyCourseSessionsQueryHandlerTests` and `CourseSessionRepositoryTests` (PostgreSQL).
- **SC-004**: An action never succeeds on a session through a different course's URL.

## Assumptions

- Teachers start and complete sessions by hand. Nothing does it automatically based on time, and no background job is planned (clarified 2026-12-04).
- Sessions are for planning lessons, not recording old ones, so scheduling in the past is not
  allowed (clarified 2026-12-04).
- Admins see every session in "my sessions", limited by the required range of at most 62 days.

## Known Gaps

### Open

4. **Cancelling a Live session is undecided.** The time rules (FR-003a, FR-005a) are done, but whether a
   Live session can be cancelled is still open. Today it can't; it can only be completed. Live sessions
   whose `endsAt` has passed stay Live until completed by hand, which is intended.
11. **No frontend.** `/schedule` is a placeholder, and the course details page doesn't list sessions.
15. **Start has no side effects beyond the classroom.** FR-016 (recording, 013) is missing. FR-017 (invitation
    expiry) was built by 008 on 2026-12-06.
16. **The overlap check can race.** Two create or reschedule requests for the same teacher at the same
    moment can both pass the check (FR-003b), because no database constraint backs it.
17. **No single-session GET.** The `Location` header of a created session points to
    `/api/courses/{courseId}/sessions/{sessionId}`, which only answers `PUT` and `DELETE`.

### Resolved

| # | Gap | Resolution |
|---|-----|------------|
| 1 | Most handlers had no tests | Handler tests for every command and for "my sessions" (T031–T034, 2026-12-05) |
| 2 | Most endpoints had no tests | `CourseSessionCommandEndpointTests`, `GetMyCourseSessionsEndpointTests` (T036) |
| 3 | Five 409s had no message | Every 409 is ProblemDetails with a title and detail (T035) |
| 4 (part) | No time rules | Past start refused with 400; Start only inside its window, else 409 (T040) |
| 5 | No overlap check | `HasOverlappingSessionAsync` on the course's teacher; 409 (T041) |
| 6 | The archived-course check only covered creating | Every command refuses an Archived course; a lost race with archiving answers 409 (T042, T049) |
| 7 | "My sessions" had no limits | Required `from`/`to` (at most 62 days), optional `status`, teacher name and live classroom (T043) |
| 8 | Inconsistent result naming | `Succeeded`, no explicit `= 1` (T037) |
| 9 | Completion side effects were split up | `IClassroomNotifier` called by the handler; clearing hands and notifying are best effort with logging (T038) |
| 10 | The create response had no `Location` | 201 with `Location` (T039); see open Gap 17 |
| 12 | No integration tests | `CourseSessionRepositoryTests` against PostgreSQL (T045) |
| 13 | No change reason | Required `reason` on reschedule and cancel, stored as `LastChangeReason` (T046) |
| 14 | Nobody was notified | 011 added `ISessionChangeNotifier`; create, reschedule and cancel notify Active students in the same save, with an optional email (FR-015) |

> The teacher's session management (Gap 11) was built in [007-course-management-ui](../007-course-management-ui/spec.md):
> plan, edit, reschedule, cancel, start and complete. Still missing: the calendar
> ([010-schedule-ui](../010-schedule-ui/spec.md)) and "Open classroom" (see 007 Known Gaps).
