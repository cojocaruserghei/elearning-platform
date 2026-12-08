# Feature Specification: "Live Now" Page and Teacher "Students" Page

**Feature Branch**: `018-teacher-live-now-students`

**Created**: 2026-12-07

**Status**: Draft

**Input**: User description: "Polish teacher page, change "Live Classes" to "Live Now", show current live session with ability to join, if exists. In any case show list with next live sessions with details with dates and hours. In "Students" page show all students that where or are enrolled on teacher courses."

## Clarifications

### Session 2026-12-07

- Q: Should Students also get the "Live Now" page, or is it Teachers only? → A: Teachers and Students.
  Students see the live and upcoming sessions of the courses they are enrolled in, with Join and no Start.
- Q: How far ahead should the upcoming list go? → A: The next 7 days, with no paging; a link opens the
  Schedule (010) for later sessions.
- Q: Can the teacher start a session from the Live Now list? → A: Yes. Start appears from 15 minutes
  before the start time, using the existing start rules (003 FR-005a); see FR-008.
- Q: Can the teacher act on students from the Students page? → A: No, it is view only: list, search,
  filter and open the profile. Removing and inviting stay on the course page (FR-021).
- Q: Should teachers see students' emails on the Students page? → A: No. 014 FR-005 applies: teachers
  see no email and search by name only; an Admin who also teaches sees emails (FR-013, FR-014).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Teacher joins the session that is live now (Priority: P1)

A teacher opens "Live Now" from the menu (it was called "Live Classes"). If one of their sessions is live,
it is at the top of the page: course, session title, when it started, how long it has been running, and
a Join button that opens the classroom (017). If nothing is live, the page says so.

**Why this priority**: Getting back into a running class is the most urgent thing a teacher does here.
Today the page is a placeholder, so a teacher who left the classroom has to find the session again
through the course or the schedule.

**Independent Test**: Start a session on one of the teacher's courses, open "Live Now" and press Join:
the classroom for that session opens. End the session: the page shows "No session is live right now".

**Acceptance Scenarios**:

1. **Given** a teacher with a Live session on one of their courses, **When** they open "Live Now",
   **Then** they see that session with its course, title, start time, running time and a Join button.
2. **Given** that page, **When** the teacher presses Join, **Then** the session's classroom opens as the
   teacher (moderator), as it does from the course page today.
3. **Given** a teacher with no Live session, **When** they open "Live Now", **Then** they see
   "No session is live right now" and the upcoming list (User Story 2).
4. **Given** the page is open, **When** the session ends (finished in the classroom or by an Admin),
   **Then** it leaves the live section within one minute without a page reload.
5. **Given** a teacher who teaches two courses with sessions live at the same time, **When** they open
   "Live Now", **Then** both sessions are listed, the earliest started first, each with its own Join.

---

### User Story 2 - Teacher sees the next sessions with dates and hours (Priority: P1)

Below the live section, the teacher always sees their upcoming sessions for the next 7 days across all
their courses, the soonest first, with a link to the Schedule for later ones. Each one shows the course, session title, the date (with weekday), the start and end
hours, and the duration. Sessions are grouped by day ("Today", "Tomorrow", then the date). A session in
its start window (from 15 minutes before its start, 003 FR-005a) shows a Start button.

**Why this priority**: The request asks for this list "in any case". It tells the teacher what comes
next without opening each course or the calendar.

**Independent Test**: Schedule three sessions on two of the teacher's courses for later today, tomorrow and
in 3 days, add a fifth in 10 days, and cancel a fourth. Open "Live Now": the three appear in time order under "Today", "Tomorrow"
and the date, with correct hours. The cancelled one and the one in 10 days do not appear.

**Acceptance Scenarios**:

1. **Given** Scheduled sessions on the teacher's courses, **When** they open "Live Now", **Then** each
   session that has not ended appears once, the soonest first, with course, title, date, start and end
   hours and duration.
2. **Given** a Cancelled or Completed session, or a session on another teacher's course, **When** the
   page loads, **Then** that session is not listed.
3. **Given** a session whose start window is open, **When** the teacher presses Start, **Then** the
   session goes live, appears in the live section, and the teacher can join it.
4. **Given** a session whose start window is not open yet, **When** the page shows it, **Then** it has no
   Start button.
5. **Given** a session that starts more than 7 days from now, **When** the page loads, **Then** it is not
   listed, and the list ends with a link to the Schedule.
6. **Given** no session in the next 7 days, **When** the page loads, **Then** the list says "No sessions in
   the next 7 days" and links to the Schedule and to the teacher's courses.
7. **Given** the teacher selects a session's course, **When** they click it, **Then** the course page opens.

---

### User Story 3 - Student joins a live class and sees what comes next (Priority: P1)

A student opens "Live Now" (it was a "Live Classes" placeholder). It shows the live sessions of the
courses they are enrolled in, with Join, and below them their upcoming sessions with the same day groups,
dates and hours as the teacher's list. Students have no Start button.

**Why this priority**: Students need the same quick way into a running class and the same overview of
what comes next. Today they only find a live session through the course page or the schedule.

**Independent Test**: Enroll a student in two courses, start a session on one and schedule sessions on
both. Open "Live Now" as the student: the live session has Join, which opens the classroom as a
participant, and the scheduled sessions are listed with dates and hours. Withdraw from one course: its
sessions disappear.

**Acceptance Scenarios**:

1. **Given** a student with an Active enrollment in a course with a Live session, **When** they open
   "Live Now", **Then** they see that session with course, title, start time, running time and Join.
2. **Given** that page, **When** the student presses Join, **Then** the classroom opens as a participant,
   as it does from the course page today (017).
3. **Given** Scheduled sessions on the student's courses, **When** the page loads, **Then** they are
   listed soonest first, grouped by day, with date, start and end hours and duration, and no Start button.
4. **Given** a course the student withdrew from or was removed from, **When** the page loads, **Then**
   none of its sessions are listed.
5. **Given** a student with no live and no upcoming session, **When** the page loads, **Then** they see
   "No session is live right now" and "No sessions in the next 7 days" with a link to the Schedule.

---

### User Story 4 - Teacher sees every student who was or is in their courses (Priority: P2)

The "Students" page (a placeholder today) lists every student who is or was enrolled in any of the
teacher's courses, once per student. Each row shows the student's name, avatar, the teacher's
courses they are or were in, the status in each course (Enrolled or Left), and when they first enrolled.
The teacher can search by name, filter by course and by status, and open a student's profile.

**Why this priority**: It turns a placeholder into a working page, but teachers can already see each
course's roster from the course page, so the live pages come first.

**Independent Test**: With one student enrolled in two of the teacher's courses, one who withdrew, and
one who is only in another teacher's course: the page lists the first two, the first with both
courses, the second marked Left. The third is not listed.

**Acceptance Scenarios**:

1. **Given** students enrolled now or before in the teacher's courses, **When** the teacher opens
   "Students", **Then** each such student is listed once, sorted by name.
2. **Given** a student enrolled in several of the teacher's courses, **When** the list shows them,
   **Then** the row lists each of those courses with its own status.
3. **Given** a student who withdrew or was removed from every one of the teacher's courses, **When** the
   list loads, **Then** they are listed with every course marked Left.
4. **Given** a student enrolled only in another teacher's courses, **When** the list loads, **Then**
   they are not listed.
5. **Given** the search box, **When** the teacher types part of a name, **Then** only matching
   students remain; the course and status filters narrow the list the same way, and "Clear filters"
   restores it.
6. **Given** a course that is archived, **When** the list loads, **Then** its students are still listed
   and the course is marked archived.
7. **Given** a teacher with no students yet, **When** they open "Students", **Then** they see
   "No students yet" with a link to their courses.

---

### Edge Cases

- A session that is Scheduled but whose end time has passed without being started is not "upcoming": it
  is left out of the list.
- A session that started late is still shown in the live section with its real start time.
- Sessions are shown in the viewer's own time zone; a session that crosses midnight shows both dates.
- A session rescheduled or cancelled while the page is open moves or disappears at the next refresh
  (within one minute).
- Start is pressed after the window closed or after another device started the session: the teacher
  sees the reason (outside the window / already live) and the page refreshes.
- Join on a session that ended a moment ago: the classroom shows its "Session has ended" state (017), and
  the page refreshes.
- A user who is both Admin and Teacher keeps the Admin pages (016 BR-003): the Admin "Live Classes" page
  and no "Students" page.
- A user who is both Teacher and Student sees the sessions they teach and those of the courses they are
  enrolled in on one "Live Now" page, each session once. Start appears only on sessions they teach, and
  Join opens the classroom with the matching role.
- A student whose enrollment is withdrawn while a session is live sees it leave the page at the next
  refresh; Join from a stale page is refused by the classroom (017).
- A student whose account was deactivated still appears on "Students" (they were enrolled), marked
  inactive.
- A student who enrolled, withdrew and enrolled again in the same course appears with that course
  once, using the current status.
- A teacher with hundreds of students: the list is paged and search stays usable.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: For users without the Admin role, the menu item "Live Classes" MUST be labelled "Live Now"
  in en, ro and ru, and open the "Live Now" page. Admins keep "Live Classes" (016).
- **FR-002**: The "Live Now" page MUST list every Live session on a course the teacher owns, earliest
  started first, with course title, session title, start time and running time.
- **FR-003**: Each live item MUST offer Join, which opens the session's classroom (017) for the teacher.
- **FR-004**: When the teacher has no Live session, the page MUST say so and still show the upcoming list.
- **FR-005**: The "Live Now" page MUST always list the teacher's upcoming sessions: Scheduled sessions on
  the teacher's own courses whose end time is in the future and whose start is within the next 7 days
  (now plus 7 × 24 hours), soonest first.
- **FR-006**: Each upcoming item MUST show course title, session title, date with weekday, start and end
  hours, and duration, in the viewer's time zone and language. Items MUST be grouped by day, with
  "Today" and "Tomorrow" named.
- **FR-007**: Cancelled and Completed sessions, and sessions on courses the teacher does not own, MUST NOT
  appear on the page.
- **FR-008**: An upcoming item whose start window is open (003 FR-005a) MUST offer Start; pressing it
  MUST start the session as the course page does, then show it in the live section. A refused start
  MUST show its reason.
- **FR-009**: The upcoming list MUST show every session in that 7-day range on one page, without paging,
  and end with a link to the Schedule (010) for later sessions.
- **FR-010**: The page MUST refresh its live and upcoming sections at least once a minute while open, and
  right after Start.
- **FR-011**: Each item MUST link to its course page.
- **FR-012**: For users with the Teacher role and not the Admin role, the "Students" page MUST list every
  student who has or had an enrollment in any course the teacher owns, in any course status, once per
  student.
- **FR-013**: Each student row MUST show name, avatar, account status (active or inactive), and
  each of the teacher's courses the student is or was in, with the status in that course (Enrolled or
  Left) and the course's archived mark. A Left course where the teacher removed the student MAY add the
  hint "removed by you". The row MUST show the earliest enrollment date across those courses. Teachers
  MUST NOT see a student's email (014 FR-005); an Admin who also teaches sees it.
- **FR-014**: The Students list MUST support search by name (case-insensitive, partial match; Admins also
  by email),
  a course filter (the teacher's courses), a status filter (Enrolled in at least one course / Left
  every course / All), and "Clear filters". It MUST be sorted by name and paged, 20 per page.
- **FR-015**: A teacher MUST NOT see students, enrollments or sessions of courses they do not own on
  these pages.
- **FR-016**: Each student row MUST link to the student's profile page (014). The teacher sees the
  limited profile, which 014 already allows for any student with an enrollment in their courses.
- **FR-017**: Both pages MUST have loading, empty, and error-with-Retry states.
- **FR-018**: All new text MUST be translated into en, ro and ru.
- **FR-019**: For a Student, the "Live Now" page MUST list the Live and upcoming sessions (as defined in
  FR-002, FR-005 and FR-006) of the courses where their enrollment is Active, with Join on live items and
  no Start. Sessions of courses they withdrew from or were removed from MUST NOT appear.
- **FR-020**: For a user with both Teacher and Student roles, the page MUST combine both sets, list each
  session once, and offer Start only on sessions of courses they teach.
- **FR-021**: The Students page MUST be read only: it MUST NOT offer removing, inviting or messaging
  students. Those stay on the course page.

### Key Entities

- **Course Session** (existing, 003): title, start, end, status (Scheduled, Live, Completed, Cancelled),
  course. Read only; no change.
- **Enrollment** (existing, 002): student, course, status (Active, Withdrawn), enrolled and withdrawn
  dates. Read only; "Left" means Withdrawn, whether the student left or the teacher removed them.
- **Course** (existing, 001): owner teacher, title, status (Draft, Published, Archived).
- **Student** (existing ApplicationUser with the Student role, 005/014): name, email, avatar, active flag.
- **Teacher's student** (new read model, not stored): one student plus their enrollments in the
  teacher's courses.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| See "Live Now" in navigation | ❌ (keeps "Live Classes") | ✅ | ✅ | Admin rule wins for Admin+Teacher (016 BR-003) |
| List live and upcoming sessions | n/a | ✅ own courses | ✅ enrolled only | course.TeacherId == current user, or an Active enrollment |
| Join a live session from "Live Now" | n/a | own only | enrolled only | As today (017) |
| Start a session from "Live Now" | n/a | own only | ❌ | course.TeacherId == current user (as today) |
| See the "Students" page | ❌ (016 US4) | ✅ | ❌ | Admin rule wins for Admin+Teacher |
| List students of own courses | ❌ | own only | ❌ | enrollment.Course.TeacherId == current user |

## Business Rules & State Transitions

- **BR-001**: No status changes are introduced. Start keeps its window and rules (003 FR-005a); Join
  keeps 017's rules.
- **BR-002**: "Upcoming" means Scheduled with an end time after now (server time); "Live" means status Live.
- **BR-003**: A student is "Enrolled" in a course while their enrollment is Active and "Left" once it is
  Withdrawn. They are "Enrolled" on the Students page if Enrolled in at least one of the teacher's
  courses.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| List my live sessions | Teacher, Student | Live sessions of the courses the user teaches or is actively enrolled in, with course, start time and whether the user teaches it | Unauthenticated |
| List my upcoming sessions | Teacher, Student | Those courses' sessions in the next 7 days, soonest first, with course, start, end and whether the user teaches it | Unauthenticated |
| Start a session | Teacher (owner) | Session Live (existing, 003) | Not found, Forbidden, Outside window, Not Scheduled |
| List my students | Teacher | One page of the teacher's students with their enrollments in the teacher's courses | Unauthenticated, Forbidden, Invalid filter or page |

The existing "my course sessions" list (010) and the live-session list (016, Admins only) may already
cover the first two operations. The plan decides whether to extend them or add new ones. Listing the
teacher's students is new.

## Frontend Experience

- **Screens / routes affected**: navigation label; Live Classes route (Teachers and Students get the new
  "Live Now" page instead of the placeholder); Students route (Teacher gets the new page instead of the
  placeholder).
- **Who sees it**: "Live Now": Teachers and Students who are not Admins. "Students": Teachers who are not
  Admins. Admins see today's pages.
- **Empty / loading / error states**: Live Now: skeletons; "No session is live right now"; "No sessions in
  the next 7 days" with links to the Schedule and My courses; error with Retry per section. Students: skeleton rows;
  "No students yet" with a link to My courses; "No student matches" with Clear filters; error with Retry.
- **Localization**: "Live Now" label and page title, section titles, Today/Tomorrow, date and hour
  formats, duration, Start/Join, start-refusal messages, Students page texts, filters, statuses
  (Enrolled, Left, Inactive, Archived), in en / ro / ru.

## Realtime Behavior

- **Live updates**: "Live Now" refreshes at least once a minute and after Start; no new push channel.
- **Audio/video**: unchanged; Join opens the 017 classroom.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher with a live session can get back into its classroom from any page in at most 2
  clicks ("Live Now", then Join).
- **SC-002**: A teacher or student can read the date and start and end hours of every session in their next 7 days
  from one screen, without opening a course or the calendar.
- **SC-003**: Live Now shows the right sessions in 100% of the checks in the quickstart, for a teacher
  and for a student: no cancelled or completed sessions, none from courses the user doesn't teach or
  isn't actively enrolled in, and no missing ones.
- **SC-004**: A session that ends or goes live while the page is open is shown correctly within 1
  minute.
- **SC-005**: The Students page lists every student who is or was enrolled in the teacher's courses,
  and nobody else, in 100% of the checks in the quickstart.
- **SC-006**: A teacher finds a given student by name in under 10 seconds on a list of 500.
- **SC-007**: Every new text is shown translated in en, ro and ru; no key appears untranslated.

## Assumptions

- "Live Now" is for Teachers and Students who are not Admins; "Students" is for Teachers who are not
  Admins. Admins keep the 016 pages.
- "Next live sessions" means Scheduled sessions on the teacher's own courses that have not ended, with
  starting within the next 7 days. Sessions on Draft or Archived courses follow today's scheduling rules;
  if they exist and are Scheduled, they are listed.
- Starting from the list reuses the existing start rules and window (003). It adds a shortcut, not a new
  rule.
- "Were or are enrolled" covers Active and Withdrawn enrollments, whether the student withdrew or was
  removed. Invitations that were never accepted do not count.
- Teachers do not see students' emails (014 FR-005), as on the course roster, and cannot search by email,
  so emails cannot be guessed through the search. Decided on 2026-12-07 during implementation.
- Times are shown in the browser's time zone with the user's language format, as on the schedule (010).
- No new data is stored; there is no migration.
- `.specify/feature.json` is left pointing at 002, as this project does; later spec-kit commands are
  given the feature number (018).
