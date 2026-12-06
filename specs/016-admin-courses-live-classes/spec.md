# Feature Specification: Admin Navigation, Live Classes and One Courses View

**Feature Branch**: `016-admin-courses-live-classes`

**Created**: 2026-12-06

**Status**: Draft

**Input**: User description: "Admin should not see students page, live classes should show all current live sessions with actions like finish or join to view live session. Finish action should have warning message. There should not be difference between my courses and Browse courses - admin should see all of them, create a new one, view course details and actions like in "my courses" tab"

## Clarifications

### Session 2026-12-06

- Q: What should Teachers and Students see on the "Live classes" page? → A: Admins only. For Teachers and
  Students the page stays as it is today; the full classroom work (004 Gap 12) decides it later.
- Q: Should participants see that an Admin is watching? → A: No. The watching Admin is a hidden observer:
  not in the participant list or count, and no join or leave notice.
- Q: Should the Admin's Courses list get search and filters? → A: Yes: search by course title, plus
  filters for status and teacher.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Admin sees one Courses list with every course (Priority: P1)

An Admin opens the courses area and finds one list, "Courses", holding every course on the platform in
every status (Draft, Published, Archived), with a title search and status and teacher filters. From it the
Admin creates a course, opens any course's
details and uses the same management actions they have today under "My Courses" (edit, publish,
archive, delete, sessions, students, materials, invitations). The separate "Browse courses" entry, which
shows only Published courses without management actions, is no longer shown to Admins.

**Why this priority**: Admins manage the whole catalog. Two lists with different contents and different
actions make them look in two places and miss Draft courses in one and actions in the other.

**Independent Test**: Sign in as an Admin, check that the navigation has one "Courses" entry and no
"Browse courses" entry, that the list shows Draft, Published and Archived courses of several teachers,
that "New course" is offered, and that opening a Published course from the list gives the management
view with its actions.

**Acceptance Scenarios**:

1. **Given** an Admin is signed in, **When** they look at the navigation, **Then** they see one "Courses"
   entry and no "Browse courses" entry.
2. **Given** courses exist in Draft, Published and Archived by different teachers, **When** the Admin
   opens "Courses", **Then** every one of them is listed with its status, paged as today.
3. **Given** the Admin is on "Courses", **When** they choose "New course", **Then** the create form opens
   and, on success, the new course appears in the same list.
4. **Given** the Admin opens any course from the list, **When** the course page loads, **Then** it shows the
   management view with the actions an Admin has today, whatever the course's status.
5. **Given** the Admin types part of a course title and picks a status and a teacher, **When** the list
   updates, **Then** it shows only the courses that match all three, and clearing them shows every course.
6. **Given** an Admin follows an old bookmark to the public catalog list or to a catalog course page,
   **When** the page opens, **Then** they are taken to the matching place in "Courses" (the list, or that
   course's page).
7. **Given** a Teacher or a Student is signed in, **When** they look at the navigation, **Then** "My
   Courses" and "Browse courses" are unchanged for them.

---

### User Story 2 - Admin sees and finishes every live session (Priority: P1)

The "Live classes" page, a placeholder today, lists every session that is live right now: course title,
session title, teacher, start time and how long it has been running. For each one the Admin can
**Finish** it. Finish first shows a warning that says what will happen: the session ends for everyone in
it, participants are disconnected, any recording stops, and this cannot be undone. Only after the Admin
confirms is the session finished; it then leaves the list.

**Why this priority**: Admins need to see what is running and stop a session that was left open or
misused. Finishing is disruptive and final, so it must never happen by a single misclick.

**Independent Test**: Start two sessions in courses of different teachers, sign in as an Admin, open
"Live classes", check both are listed, choose Finish on one, cancel the warning (nothing changes), then
choose Finish again and confirm: that session is no longer listed and shows as Completed on its course,
and the other is still live.

**Acceptance Scenarios**:

1. **Given** sessions are live in several courses, **When** an Admin opens "Live classes", **Then** every
   live session on the platform is listed, and no Scheduled, Completed or Cancelled session is.
2. **Given** no session is live, **When** the Admin opens "Live classes", **Then** an empty state says that
   no session is live right now.
3. **Given** a live session is listed, **When** the Admin chooses Finish, **Then** a warning names the
   session and course and says that everyone will be disconnected, any recording will stop and that this
   cannot be undone, with "Finish session" and "Cancel" choices.
4. **Given** the warning is open, **When** the Admin cancels, **Then** the session stays live and listed.
5. **Given** the warning is open, **When** the Admin confirms, **Then** the session becomes Completed, leaves
   the list, and a confirmation message is shown.
6. **Given** a session was finished elsewhere after the page loaded, **When** the Admin confirms Finish on it,
   **Then** a message says that the session has already ended and the list refreshes.
7. **Given** the page is open, **When** a session starts or ends, **Then** the list reflects it within one
   minute without a manual reload.

---

### User Story 3 - Admin joins a live session to watch it (Priority: P2)

From "Live classes" the Admin chooses **Join** on a live session to look in on it. Join opens a
view-only classroom screen, built in this feature because the full classroom screen doesn't exist yet
(004 Gap 12). On it the Admin sees and hears the participants' video, audio and shared screens, and reads
the session chat as it arrives, with the earlier messages. The Admin never publishes camera, microphone
or screen and cannot send chat messages. The screen shows the course and session titles and how long the
session has been running, and offers **Leave** and **Finish** (with the same warning as on the list).

**Why this priority**: Watching a session supports oversight but is less urgent than seeing and stopping
sessions.

**Independent Test**: With a session live and a teacher publishing video and sending chat, sign in as
an Admin, choose Join on it in "Live classes", and check that the Admin sees the teacher's video, hears
the audio, reads the chat, and has no way to turn on a camera or microphone, share a screen or send a
message; then choose Leave and check that the Admin is back on "Live classes" and the session is still live.

**Acceptance Scenarios**:

1. **Given** a session is live, **When** the Admin chooses Join, **Then** the view-only screen opens and shows
   the participants' video and shared screens and plays their audio.
2. **Given** the Admin is on the view-only screen, **When** they look for camera, microphone, screen-share or
   chat input controls, **Then** there are none, and the Admin publishes no media.
3. **Given** participants send chat messages, **When** the Admin is on the view-only screen, **Then** the
   earlier messages and each new one appear without a reload.
4. **Given** the Admin is on the view-only screen, **When** they choose Leave, **Then** they return to "Live
   classes" and the session continues for everyone else.
5. **Given** the Admin is on the view-only screen, **When** they choose Finish and confirm the warning,
   **Then** the session ends for everyone and the Admin returns to "Live classes" with a confirmation message.
6. **Given** the teacher finishes the session while the Admin watches, **When** the room closes, **Then** the
   screen says the session has ended and offers a way back to "Live classes".
7. **Given** the session ended after the list loaded, **When** the Admin chooses Join, **Then** a message says
   the session has ended and the list refreshes.
8. **Given** the connection to the room drops, **When** it cannot be restored, **Then** the screen says the
   connection was lost and offers Retry and a way back to "Live classes".

---

### User Story 4 - Admin no longer sees the Students page (Priority: P2)

The "Students" entry disappears from an Admin's navigation, and an Admin who opens its address directly is
sent to the dashboard. Admins reach every account through "Users" (014). Teachers keep "Students".

**Why this priority**: A small clean-up; "Users" already covers what an Admin needs.

**Independent Test**: Sign in as an Admin and check that "Students" isn't in the navigation and that
opening its address lands on the dashboard; sign in as a Teacher and check that "Students" is still there.

**Acceptance Scenarios**:

1. **Given** an Admin is signed in, **When** they look at the navigation, **Then** there is no "Students" entry.
2. **Given** an Admin opens the Students address directly, **When** the page loads, **Then** they are sent to
   the dashboard.
3. **Given** a Teacher who is not an Admin is signed in, **When** they look at the navigation, **Then**
   "Students" is still there.
4. **Given** a user who is both Admin and Teacher is signed in, **When** they look at the navigation, **Then**
   "Students" is not shown (the Admin rule wins).

---

### Edge Cases

- The Admin is on the view-only screen when another Admin finishes the session: the screen says the
  session has ended.
- The session's teacher checks who is in the room while an Admin watches: the Admin is not listed and the
  count does not include them.
- Nobody is publishing video yet: the view-only screen says so instead of showing an empty area.
- The browser blocks audio until the page is interacted with: the screen offers a control to turn sound on.
- An Admin who is also a Teacher sees the Admin experience everywhere in this feature: one "Courses" list
  of every course, no "Browse courses", no "Students".
- Finish is confirmed twice quickly (double click): the session is finished once and no error is shown for
  the second request.
- The session was cancelled or finished by its teacher while the warning was open: the Admin gets the
  "already ended" message, not a generic error.
- The Admin loses the Admin role while "Live classes" is open: the next action is refused and they see the
  usual permission message.
- Many sessions are live at once (more than one page): the list is paged or scrolls without losing entries.
- A live session whose teacher was deactivated is still listed and can still be finished. (A course can't
  be archived while one of its sessions is live, so a live session never belongs to an archived course.)
- Finishing a session that was being recorded stops the recording as finishing does today; the recording
  appears on the course as it already does.
- The Courses list for an Admin with thousands of courses keeps today's paging, applied after search and
  filters.
- Search and filters match no course: the list says so and offers to clear them.
- The teacher picked in the filter is later deactivated: their courses can still be filtered by them.

## Requirements *(mandatory)*

### Functional Requirements

**Navigation**

- **FR-001**: The navigation MUST NOT show "Students" to a user who has the Admin role, and opening the
  Students address as such a user MUST lead to the dashboard.
- **FR-002**: The navigation MUST show Admins a single courses entry, labelled "Courses", and MUST NOT show
  them "Browse courses".
- **FR-003**: Teachers and Students who are not Admins MUST keep today's navigation, including "My
  Courses", "Browse courses" and (for Teachers) "Students".

**Courses for Admins**

- **FR-004**: An Admin's "Courses" list MUST include every course on the platform in every status, with
  each course's status, teacher and the paging used today.
- **FR-004a**: An Admin's "Courses" list MUST offer a search by course title (case-insensitive, matching any
  part of the title), a status filter (All, Draft, Published, Archived) and a teacher filter (All or one
  teacher). Search and filters MUST combine, MUST reset the list to its first page when changed, and MUST
  be kept in the page address so a reload or a shared link shows the same results.
- **FR-004b**: When search and filters match no course, the list MUST say so and offer a way to clear them.
- **FR-005**: An Admin MUST be able to create a course from the "Courses" list.
- **FR-006**: Opening any course from an Admin's "Courses" list MUST show the course management view with
  every action an Admin has today, whatever the course's status.
- **FR-007**: When an Admin opens the public catalog list or a public catalog course page while signed in,
  the system MUST take them to "Courses" or to that course's management page.
- **FR-008**: Signed-out visitors, Teachers and Students MUST see the public catalog exactly as today.

**Live classes**

- **FR-009**: The "Live classes" page MUST list, for an Admin, every session on the platform that is live
  right now, with course title, session title, teacher name, the time it started and how long it has been
  running.
- **FR-010**: The list MUST refresh on its own at least once a minute while open, and right after the
  Admin finishes a session.
- **FR-011**: Each listed session MUST offer an Admin a Finish action.
- **FR-012**: Finish MUST first show a warning naming the session and course and stating that everyone in
  it will be disconnected, any recording will stop and this cannot be undone; the session MUST be
  finished only when the Admin confirms, and nothing MUST change when they cancel.
- **FR-013**: Finishing MUST have the same effects as when a teacher completes a session today (session
  becomes Completed, the classroom closes, participants are disconnected, the recording stops, the usual
  notifications go out).
- **FR-014**: Finishing a session that is no longer live MUST tell the Admin it has already ended and
  refresh the list, without any other change.
- **FR-015**: Each listed session MUST offer an Admin a Join action that opens a view-only classroom screen
  for that session.
- **FR-015a**: The view-only screen MUST show the participants' video and shared screens, play their audio,
  and show the session chat (earlier messages and new ones as they arrive).
- **FR-015b**: On the view-only screen the Admin MUST NOT publish camera, microphone or screen, and MUST NOT
  be able to send chat messages; the screen MUST NOT offer those controls.
- **FR-015c**: The view-only screen MUST show the course title, session title and running time, and offer
  Leave (back to "Live classes", the session continues) and Finish (same warning and effects as FR-012
  and FR-013).
- **FR-015d**: When the session ends or the Admin's access is lost while watching, the screen MUST say so and
  offer a way back to "Live classes"; when the connection drops, it MUST offer Retry.
- **FR-015e**: The view-only screen is for Admins only in this feature; Teachers and Students keep today's
  Join behaviour (hidden until 004's full classroom screen exists).
- **FR-015f**: A watching Admin MUST be hidden from the session's participants: they MUST NOT appear in the
  participant list, participant count or presence of the room or chat, and no join or leave notice MUST
  be shown. Other Admins watching the same session are hidden from each other the same way.
- **FR-016**: The live-session list, Finish and Join on the "Live classes" page MUST be available to
  Admins only. For Teachers and Students who are not Admins, the "Live classes" page and its navigation
  entry MUST stay as they are today. Teachers keep completing their own sessions from the course's
  sessions tab, as today.
- **FR-017**: The page MUST show loading, empty ("No session is live right now") and error-with-retry states.
- **FR-018**: All new user-facing text MUST be available in English, Romanian and Russian.

### Key Entities

- **Course** (existing, unchanged): listed for Admins in every status.
- **CourseSession** (existing, unchanged): a session in status Live is what "Live classes" lists; Finish
  moves it to Completed through the existing transition.
- **LiveClassroom** (existing, unchanged): the room an Admin joins to watch, and that closes on Finish.

No new entity, field or status.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| See "Students" in navigation | ❌ | ✅ | ❌ | Admin rule wins for Admin+Teacher |
| See "Browse courses" in navigation | ❌ | ✅ | ✅ | Admin rule wins for Admin+Teacher |
| List every course, any status | ✅ | ❌ (own courses) | ❌ (Published + enrolled) | Unchanged for non-Admins |
| Create a course | ✅ | ✅ | ❌ | Unchanged |
| Manage any course from its page | ✅ | own only | ❌ | course.TeacherId == current user |
| List live sessions on "Live classes" | ✅ all | ❌ (page unchanged) | ❌ (page unchanged) | Admins only in this feature |
| Finish a live session from "Live classes" | ✅ any | ❌ (page unchanged) | ❌ | Admins only in this feature |
| Complete a session from the course's sessions tab | ✅ | own only | ❌ | Unchanged; course.TeacherId == current user |
| Join a live session (view-only screen) | ✅ any | ❌ (waits for 004's classroom screen) | ❌ (same) | Admins only in this feature |
| Publish media or send chat while watching | ❌ | n/a | n/a | View-only screen has no such controls |
| See that an Admin is watching | ❌ | ❌ | ❌ | Watching Admins are hidden observers |

## Business Rules & State Transitions

- **BR-001**: Only a Live session can be finished; finishing it moves it to Completed. A session in any
  other status is refused as already ended (conflict), with no change.
- **BR-002**: Finishing is final; a Completed session cannot be restarted.
- **BR-003**: An Admin is treated as an Admin in every navigation and courses rule of this feature even
  when they also hold the Teacher role.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| List live sessions | Admin (this feature's only caller) | Live sessions the user can see, with course, teacher and start time | Unauthenticated |
| Finish a live session | Admin, course's teacher | Session Completed, classroom closed, recording stopped | Not found, Forbidden, Not live (conflict) |
| List courses | Authenticated user | Admin: every course in every status, narrowed by title search, status and teacher | Unauthenticated, Invalid filter |
| Join a live classroom to watch | Admin | Access to the room without permission to publish media, and to its chat history | Not found, Forbidden, Not live |

These operations already exist (003, 004, 007, 010). This feature adds title search and status and
teacher filters to the course list for Admins, and may add the teacher name or start
time to the live-session listing if it lacks them, and must make sure an Admin who joins to watch is
given no permission to publish media.

## Frontend Experience

- **Screens / routes affected**: navigation; Courses list (Admin); public catalog list and course page
  (Admin redirect); Live classes (replaces the placeholder); new view-only classroom screen (Admin);
  Students route (Admin redirect).
- **Who sees it**: the new Live classes content and the view-only screen: Admins only; Teachers and
  Students see today's Live classes page. Navigation changes apply to users with the Admin role.
- **Empty / loading / error states**: Live classes: loading skeleton, "No session is live right now",
  error with Retry. View-only screen: "Connecting", "No one is sharing video yet", "Session has ended",
  "Connection lost" with Retry. Courses: today's states, plus "No course matches" with Clear filters.
- **Localization**: navigation label "Courses" for Admins, search and filter labels, "No course matches", Live classes page texts, Finish warning,
  success and "already ended" messages, Join, the view-only screen's labels and states, in en / ro / ru.

## Realtime Behavior

- **Live updates**: the Live classes list refreshes at least once a minute and after each Finish; no new
  push channel is required.
- **Audio/video**: finishing closes the room and disconnects everyone, as completing does today. An
  Admin who joins to watch subscribes to everyone's audio, video and shared screens and publishes nothing;
  the room does not grant them permission to publish, and hides them from the other participants.
- **Chat**: the view-only screen receives new chat messages live and loads the earlier ones; the Admin
  cannot send.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An Admin finds any course, in any status, from a single list in under 30 seconds, without
  visiting a second courses page.
- **SC-002**: An Admin finishes a live session from "Live classes" in at most 3 actions (Finish, confirm,
  done), and in 100% of tests cancelling the warning leaves the session live.
- **SC-003**: A session that starts or ends appears or disappears on "Live classes" within 60 seconds
  without a manual reload.
- **SC-004**: In a navigation check of all three roles plus Admin+Teacher, 100% of entries match the
  Roles & Access table.
- **SC-005**: Every new text is present in all three languages, with no untranslated key shown.
- **SC-006**: An Admin goes from "Live classes" to seeing a live session's video in under 10 seconds on a
  normal connection, and in 100% of tests publishes no audio, video or chat while watching.

## Assumptions

- "Students" for Admins is fully covered by "Users" (014); nothing on the Students page is lost to Admins.
- The single Admin list builds on the existing "My Courses" list for Admins (it already returns every
  course); the changes are the label, search and filters, the removed "Browse courses" entry and the
  catalog redirect.
- "Finish" is the existing "complete session" action, with the same effects and notifications.
- Teachers and Students keep today's Live classes page and navigation; a working page for them is left to
  the full classroom work (004 Gap 12).
- Refreshing once a minute is enough; no realtime push for the list is needed.
- An Admin watching a session uses the access Admins already have in classrooms (004 FR-002), limited to
  receiving: no media publishing and no chat sending.
- The watching Admin is a hidden observer (FR-015f); participants are not told they are being watched.
  Any notice about Admin oversight belongs in the platform's terms, outside this feature.
- The view-only screen is not the full classroom screen of 004 Gap 12; moderation tools (mute, remove,
  recording controls) stay out of scope.
- Dependencies: 003 (sessions), 004 (live classrooms, Gap 12), 007 (course management UI), 010 (schedule,
  Join link rule), 013 (recording stop on complete), 014 (Users page).

## Implementation Notes

Implemented 2026-12-06 (tasks T001-T066). Nothing is committed yet.

### Quality gates

- `dotnet format --verify-no-changes` and `dotnet build`: pass, 0 warnings.
- Unit tests 2,014, architecture tests 26, integration tests (course and session repositories) 12: all pass.
- Frontend `npm run lint`, `npm run build` and `vitest run` (43 files, 365 tests): all pass.

### Quickstart results (signed in as the Admin)

| Scenario | Result |
|----------|--------|
| S1 steps 1-2 | Pass: menu shows Dashboard, Courses, Live Classes, Schedule, Users, Settings; `/students` lands on the dashboard. |
| S1 steps 3-4 | Not run in the browser (needs teacher and Admin+Teacher sign-ins); covered by `visible-navigation.test.ts` and `RoleProtectedRoute.test.tsx`. |
| S2 steps 1-4, 6-7, 9 | Pass: 31 courses of several teachers with status and teacher name; lowercase search, status and teacher combine and survive a reload; `%` gives the no-match state and Clear filters restores all; `/catalog` and `/catalog/<id>` redirect; `status=Bogus` and `status=1` return 400. |
| S2 steps 5, 8 | Not run (would add a course; needs a signed-out tab). |
| S3 steps 2-3 | Pass: five live sessions listed with course, session, teacher, start and running time; Finish then Cancel keeps the session (focus starts on Cancel). |
| S3 steps 4-8 | Not run: the only live sessions were existing dev data and Finish cannot be undone. Covered by `LiveClassesPage.test.tsx`, `finish-errors.test.ts` and the endpoint and handler tests. |
| S4 steps 2, 5, 9 | Pass: Join opens the view-only screen with titles, running time, "Watching (hidden)", Finish and Leave, the empty stage and chat, and no input controls; chat polls every 3 s; Leave returns to Live classes with the session still live; the API log has only "Admin {id} started watching classroom {id}" and no token or URL. Unknown classroom returns 404. |
| S4 steps 1, 3-4, 6-8 | Not run: need a teacher publishing video and chat, a LiveKit restart and a role change during the session. Covered by `use-classroom-chat.test.ts`, `WatchClassroomPage.test.tsx` and the token, handler and endpoint tests. |
| S5 | Pass: Live classes, the Finish dialog, the courses no-match state and the view-only screen show no raw keys in Romanian or Russian. |

### Fixes and deviations

- Romanian watch-screen texts were changed from the informal "tu" form to the formal or neutral wording
  the other Romanian messages use.
- In development React StrictMode mounts the view-only screen twice, so the watch endpoint is called
  twice and logs two lines; production builds call it once.
- The chat hook retries its opening request every 3 s after a passing failure (not 403/404/409), which
  the plan did not spell out.
- The observer token carries no `role` attribute; the recording layout never sees hidden participants.
- New and edited `.cs` files had LF line endings; they were converted to CRLF as `.editorconfig`
  requires (no change to the stored files, since `core.autocrlf` is on).
