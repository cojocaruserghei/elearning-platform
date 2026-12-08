# Research: "Live Now" Page and Teacher "Students" Page (018)

The spec has no NEEDS CLARIFICATION items. These decisions settle how 018 fits the code that already exists.

## R1. One new endpoint for "Live Now"

**Decision**: Add `GET /api/me/live-now` (policy `AuthenticatedUser`), backed by a new query
`GetMyLiveNowQuery` in `Application/CourseSessions`. One response carries both sections:

- `live`: sessions with status Live whose classroom is Open, on courses the caller teaches or is actively
  enrolled in. Ordered by when the classroom opened (`startedAt`).
- `upcoming`: sessions with status Scheduled, `EndsAt > now` and `StartsAt < now + 7 days`, on the same
  courses. Ordered by `StartsAt`, then ID.

`now` is the server's `TimeProvider` time (spec BR-002).

**Rationale**:

- `GET /api/me/course-sessions` (010) filters by start time inside a range of at most 62 days. A session
  can stay Live after its scheduled end (until someone completes it), so no fixed `from` reliably catches
  every live session.
- That endpoint also has no `startedAt` (the running time needs it) and lets the client choose "now".
- The 016 live list (`GET /api/course-sessions/live`) is Admins only and covers every course.
- One request also means one loading state and one refresh for the page.

**Alternatives considered**:

- Call `/api/me/course-sessions` twice (Live in a wide range, then Scheduled for 7 days). It still misses
  long-running sessions and has no `startedAt`.
- Open the 016 list to Teachers and Students with an ownership filter. It mixes the Admin's paged,
  all-courses contract with a per-user one, and still needs a second call for upcoming sessions.

## R2. Who the caller is

**Decision**: The handler uses the caller's Teacher and Student roles exactly as
`GetMyCourseSessionsQueryHandler` does: taught courses for Teacher, Active enrollments for Student,
combined with one OR filter so each session comes back once, with `isTeaching`. A caller with neither role
gets `Forbidden` (403). The Admin role adds nothing here: Admins use the 016 page, and the menu never
sends them to this one (016 BR-003).

**Rationale**: It matches spec FR-019 and FR-020, and reuses the filter from
`CourseSessionRepository.GetForUserWithCoursesAsync`.

**Alternatives considered**: Return every session for Admins, as 010 does. Rejected: no Admin screen
reads it, and it would make the response unbounded.

## R3. When Start shows

**Decision**: Each upcoming item carries `isTeaching` and `startWindowOpensAt`
(`StartsAt − CourseSession.StartWindowLead`, 15 minutes). The page shows Start on items the caller
teaches once the browser's clock passes `startWindowOpensAt`. The button sends the existing
`POST /api/courses/{courseId}/sessions/{sessionId}/start` (003). The server still decides with
`CourseSession.IsInStartWindow`. Refusals (409 outside window, 409 not Scheduled) are shown with the
existing session-action messages, and the page refetches.

**Rationale**: The window opens while the page is open. With the time in the response, the button appears
on time without waiting for the next refetch. The domain constant stays the only source of the 15 minutes.

**Alternatives considered**: A server-computed `canStart` flag. It would be stale for up to a minute
(the refresh interval).

## R4. Students of a teacher

**Decision**: Add `GET /api/me/students` (policy `TeacherOrAdmin`) with
`GetTeacherStudentsQuery` in `Application/Enrollments`. The handler requires the Teacher role (otherwise
`Forbidden`) and uses `ICurrentUser.UserId` as the teacher. A new repository method,
`IEnrollmentRepository.GetTeacherStudentsPageAsync`, does this in two steps:

1. Pages over distinct students who have an enrollment, in any status, in a course with
   `TeacherId == teacher`. It applies the search, course and status filters, and sorts by `DisplayName`,
   then ID.
2. Loads those students' enrollments in the teacher's courses, with course title and status.

**Rationale**: It is the same link that 014's limited profile uses (`IsStudentLinkedToTeacherAsync`:
"is or was enrolled"), so every listed student's profile link works. Paging over students, not
enrollments, keeps "once per student" (FR-012) correct across pages.

**Alternatives considered**: Merge the per-course rosters (`GET /api/courses/{id}/enrollments`) in the
browser. That means N requests, and no correct paging or search across courses.

## R5. Search, filters and email

**Decision**:

- `search`: case-insensitive partial match on display name (and on email for an Admin who teaches). It uses `EF.Functions.ILike` in
  Infrastructure, with `%`, `_` and `\` escaped; the term is trimmed and at most 100 characters.
- `courseId`: optional. A course the teacher doesn't own matches nothing, so the list is empty and no
  error is returned (nothing leaks).
- `status`: `all` (default), `enrolled` (at least one Active enrollment in the teacher's courses) or `left`
  (none Active).
- `page` and `pageSize`: 1-based; default 20, at most 50.

Email is not returned to teachers, and teachers cannot search by it. 014 FR-005 says teachers MUST NOT
receive any user's email, and the course roster (`GetCourseRosterQueryHandler`) hides it from them. An
Admin who also teaches gets emails and email search, as on the roster. (Revised 2026-12-07: the first draft
assumed the roster showed emails to teachers; it does not.)

**Rationale**: It uses the same query style as the Admin user list (014). Hiding the email keeps 014
FR-005; searching by it would let a teacher confirm a guessed address.

## R6. Course filter options

**Decision**: The students response includes `courses`: every course the teacher owns that has at least one
enrollment (ID, title, status), ordered by title. The course filter is built from it.

**Rationale**: One request fills the dropdown with only the useful courses, including archived ones, which
the default "My courses" list may hide.

## R7. Frontend placement

**Decision**:

- **Routes**: `/live-classes` stays the route. `LiveClassesRoute` renders the 016 page for Admins and the
  new `LiveNowPage` for everyone else. `/students` renders the new `StudentsPage` instead of the
  placeholder, with the same guard as today.
- **Navigation**: the item's `labelKey` becomes `navigation.liveNow`, and
  `labelKeyByRole: { Admin: 'navigation.liveClasses' }` keeps the Admin label (016 BR-003). The header
  title for `/live-classes` follows the same rule.
- **New folders**: `features/live-now/{api,hooks,components}` and `features/students/{api,hooks,components}`,
  with `types.ts`. Start reuses `courseSessionsApi.startSession` and the existing problem messages.
  Join links use `classroomPath` from `features/schedule/classroom-link.ts`.
- **Refresh**: TanStack Query `refetchInterval: 60_000` and refetch on window focus. Start invalidates
  the live-now query.
- **Running time**: `useNow` and `runningTimeLabel` from `features/live-classes`.
- **Dates and hours**: `Intl.DateTimeFormat` in the browser's time zone and the i18n language, as the
  Schedule (010) does. Day groups are by local date of `startsAt`, with "Today" and "Tomorrow" named. A
  session ending on a later local date shows both dates.
- **Students search**: debounced by 300 ms. Changing a filter goes back to page 1.

**Rationale**: Keeping the route avoids breaking links and bookmarks. Reusing the live-classes and
schedule helpers keeps one formatting and one running-time rule.

## R8. Testing

**Decision**:

- **Backend**: unit tests for both handlers (roles, filters, Forbidden), both validators, both endpoints
  (success and every error), and the response mapping (`startWindowOpensAt`, `isTeaching`, email,
  course statuses).
- **Repositories**: no integration tests exist (constitution VI gap). The new queries are checked through
  the quickstart.
- **Frontend**: Vitest tests for day grouping and the Start-visibility rule, plus page tests for both pages'
  states (live, empty, error, Start, filters).
