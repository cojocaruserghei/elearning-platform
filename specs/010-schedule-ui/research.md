# Research: Schedule UI

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-06

Each decision lists what was chosen, why, and what else was considered. Once these were settled, the
Technical Context had no open "NEEDS CLARIFICATION" items.

## What exists today

- `GET /api/me/course-sessions?from&to&status` (003 FR-013) is built:
  - `from` and `to` are required, `to > from`, and the span is at most 62 days. A bad range is 400.
  - It returns sessions whose `startsAt` is in `[from, to)`, ordered by `startsAt`, with
    `teacherDisplayName` and `liveClassroomId` (only when Live and the classroom is Open).
  - Scope by role, checked in order: Admin sees all sessions; else Teacher sees own courses; else
    Student sees courses with an Active enrollment.
- `status` takes **one** value.
- A user can hold several roles (005 lets an Admin set any role list). With the current order, a user
  who is both Teacher and Student only gets taught sessions.
- No item says whether the caller teaches it.
- The frontend has no client for this endpoint, no date library, and no classroom page (004 Gap 12).
- `/schedule` is a `PlaceholderPage`, and the sidebar already links to it for all three roles.
- `lib/date-time.ts` formats with `Intl.DateTimeFormat`, and `use-unread-count.ts` (011) already polls
  with `refetchInterval` and `refetchIntervalInBackground: false`.

## R1. Showing only Scheduled-and-not-ended and Live sessions (FR-001)

**Decision**:
- Let `status` repeat: `?status=Scheduled&status=Live`. One value keeps working exactly as before.
- The page always sends both values.
- The page then drops Scheduled sessions whose `endsAt` is already past. This is a display rule that
  depends on "now", so it stays on the client.

**Rationale**:
- Completed and Cancelled sessions never reach the browser. This matters for Admins, who can see
  every session for up to 62 days.
- A repeated parameter is backward compatible, so 003's contract and tests keep their meaning.
- "Not yet ended" changes minute by minute. The 60-second refetch, plus re-filtering on every render,
  keeps it right without a server-side "now".

**Alternatives considered**:
- Two requests, one per status: twice the calls on every refetch.
- No `status` filter, and filter everything on the client: Admins would download every Completed and
  Cancelled session in range.
- A server-side `upcoming=true` flag: a second way to say the same thing, and it ties a query to the
  caller's clock.

## R2. Users with more than one role, and the "Teaching" label (US3)

**Decision**:
- **Admin**: still sees all sessions.
- **Anyone else**: sees the union of courses they teach (when they have the Teacher role) and courses
  with their Active enrollment (when they have the Student role). This is one query with an `OR` scope,
  so the order by `startsAt` and the range check stay in one place.
- Each item gets `isTeaching`: `true` when the course's `TeacherId` is the caller. It is computed in
  the handler from a new `TeacherId` on `CourseSessionWithCourse`.
- A session that matches both scopes appears once.
- The repository's `GetByTeacherWithCoursesAsync` and `GetByStudentWithCoursesAsync` become one
  `GetForUserWithCoursesAsync(userId, includeTaught, includeEnrolled, range)`.

**Rationale**:
- US3 AC2 asks for both lists together. The handler already decides scope from roles (Principle III),
  so it is the right place to build the union and set the flag.
- `isTeaching` is a fact about the caller, so the frontend shouldn't guess it from the course list.
- An Admin who also teaches gets the label too, because the flag looks at ownership, not roles.

**Alternatives considered**:
- Two requests from the page, one per role: the API would need a role parameter, and the page would
  merge and de-duplicate two lists.
- Marking taught sessions on the client by loading "my courses": an extra call, and it would be wrong
  for an Admin viewing all sessions.

## R3. Calendar: custom grid, no new library

**Decision**: Build the month and week views as small components. Date math goes in a pure,
unit-tested module, `features/schedule/calendar.ts`. It uses the browser's `Date` and
`Intl.DateTimeFormat`, and the app adds no dependency.

**Rationale**:
- The views are read-only: no drag, resize or recurrence, and at most 62 days of data.
- `Intl` already gives month and weekday names in en, ro and ru (FR-007), as `lib/date-time.ts` does.
- FullCalendar adds about 100 kB gzip, its own CSS to fit to Tailwind 4, and its own i18n packages.
  Its theming would fight the app's design.
- `date-fns` would only save a few helpers. Local-date arithmetic with `new Date(y, m, d)` is enough
  and handles DST (R5).

**Alternatives considered**: FullCalendar (named in the spec's Assumptions); `date-fns` with a custom
grid; `react-big-calendar` (needs a date adapter and its own CSS).

## R4. Visible range and request range (FR-002)

**Decision**:
- **First day of the week**: from `Intl.Locale(language).getWeekInfo()` (or the `weekInfo` property)
  when the browser supports it; otherwise Monday.
- **Month view**: always 6 full weeks (42 days) that include the 1st of the month, so the grid
  doesn't change height.
- **Week view**: 7 days from the first day of the week. On narrow screens it shows one day, and the
  arrows move by one day.
- **Request range**:
  - `from` is local midnight one day **before** the first visible day, so a session that starts the
    evening before and crosses midnight still appears.
  - `to` is local midnight after the last visible day.
  - Both are sent as UTC ISO strings. The month view asks for 43 days and the week view for 8, both
    under 62.
- **Query key**: `['me', 'course-sessions', fromIso, toIso]`. `placeholderData` keeps the previous range
  on screen while the next one loads, so the arrows don't flash an empty grid.

**Rationale**: The ranges are fixed by the view, so they can never exceed 62 days, even across DST.
One extra day covers sessions that cross midnight (Edge Cases) without a second rule.

**Alternatives considered**:
- Asking for exactly the visible days: the second part of a session that crosses midnight would be
  missing from the week view.
- Asking for several months at once: breaks FR-002.

## R5. Time zone, DST and sessions that cross midnight (FR-003, Edge Cases)

**Decision**:
- Parse every `startsAt` and `endsAt` with `new Date(iso)`, and use local getters only.
- Grid days come from `new Date(y, m, d)`; the code never adds 24 hours in milliseconds.
- The toolbar shows the zone with `Intl.DateTimeFormat().resolvedOptions().timeZone` and the short
  name (for example "Europe/Chisinau (EET)"), formatted in the active language.
- **Month view**: a session appears on its local start day only.
- **Week view**: a session is cut into one block per local day it touches. Each block is placed by
  minutes from that day's local midnight. The block that continues past midnight is marked as
  continuing ("→"), and the next day's block as continued.

**Rationale**: The API sends UTC (003). Doing all math in local `Date` terms makes 23-hour and 25-hour
days come out right without special cases. The unit tests pin a time zone to check this.

## R6. Week view layout and overlaps

**Decision**:
- The week view is a time grid with 24 rows of one hour, scrolled to 07:00 or to the first session
  of the week, whichever is earlier.
- Blocks that overlap on the same day are placed side by side. Each block is assigned a column within
  its group of overlapping blocks, and every block in the group gets width `1/columns`.
- A block is at least 30 minutes tall so its text stays readable.
- A red line marks "now" on today's column, and moves on each refetch.

**Rationale**: A student enrolled in two courses can have overlapping sessions. A teacher can't (003
overlap check), but a Teacher who is also a Student can. Side-by-side columns are the usual pattern
and need no library.

## R7. Refresh and "goes Live" (FR-005, SC-002)

**Decision**:
- **Polling**: `refetchInterval: 60_000`, `refetchIntervalInBackground: false` and
  `refetchOnWindowFocus: true`, the same pattern as 011's unread count.
- **Live sessions**: a Live session gets the "Live" badge, a highlighted border and, when allowed, the
  Join button (R8).
- **Session details**: none on the schedule. Clicking a session opens its course page (R9), so no
  popover has to stay in step with the data.

**Rationale**: The spec fixes the 60-second interval. Pausing in the background avoids needless calls
while the tab is hidden, and refetching on focus updates the page as soon as the user comes back.

**Alternatives considered**: SignalR push of status changes. The classroom hub is per classroom, and a
user-level hub doesn't exist (004 VIII), so this would be a new feature.

## R8. Join while the classroom page doesn't exist (FR-004, US2 AC3)

**Decision**:
- Add `classroomPath(liveClassroomId): string | null` in `features/schedule/classroom-link.ts`. Today
  it returns `null`, so Join is hidden.
- When 004's frontend adds its route, that feature changes this one function to return
  `/classrooms/{id}`, and Join appears.
- Join shows only when the session is Live, `liveClassroomId` is set, and `classroomPath` returns a
  path.
- 004's `POST /api/classrooms/{id}/join` decides who may join and who is moderator. The schedule only
  lists sessions the caller may see.

**Rationale**: The spec says to hide Join until the page exists. One function is the single hand-off
point, so Join never links to a page that would 404.

## R9. Clicking a session, empty, loading and error states (FR-006, Frontend Experience)

**Decision**:
- **Click or Enter on a session**: navigates to `/courses/{courseId}`. That page shows the management
  view to the owner or an Admin, and the student view to others (007).
- **Join**: a separate button that stops the click from bubbling to the session.
- **Loading**: a skeleton of the current grid shape.
- **Error**: an inline message with Retry (`refetch`), and the grid stays visible.
- **Empty** (no sessions in the visible range after filtering): "No sessions planned", with a link to
  `/courses`, which lists the caller's own courses for every role.
- **Accessibility**: each session is a `button` whose label holds the course, session, local time
  range and status. The toolbar buttons have labels, and arrow buttons say what they move by.

**Rationale**: Each state is listed in the spec's Frontend Experience. Navigating to the course keeps
one detail screen per course instead of a second session-detail page.

## R10. Tests

**Decision**:
- **Backend unit tests**:
  - Handler: Admin; Teacher only; Student only; Teacher and Student union with `isTeaching`; no role
    (403); repeated statuses passed through.
  - Validator: each status must be a known value; the 62-day and order rules stay.
  - Endpoint: `isTeaching` and the other fields mapped.
- **Backend integration tests**:
  - `GetForUserWithCoursesAsync` on PostgreSQL: the union, no duplicates, Active enrollments only, and
    several statuses.
  - `CourseSessionRepositoryTests` gets these instead of the two removed methods.
- **Binding check**: an endpoint-level check that `?status=Scheduled&status=Live` binds to two values.
  This runs in quickstart §3 against the running API, because FastEndpoints binding isn't covered by
  the unit tests (008 found a binding bug only in a live run).
- **Frontend Vitest tests**:
  - `calendar.ts`: week start; the 42-day month grid; the request range; DST days in a pinned zone;
    cutting at midnight; overlap columns.
  - The upcoming filter.

**Rationale**: The date math is where bugs hide, and it is pure, so it is cheap to test. Constitution
VI notes "no frontend test framework" as a gap, but 007 added Vitest since, so this uses it.
