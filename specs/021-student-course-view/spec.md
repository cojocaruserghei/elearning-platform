# Feature Specification: Enrolled Student Course View

**Feature Branch**: `021-student-course-view`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Redesign the view that student see when he access the enrolled course. It is intended only for Student not for teacher or admin. Design is placed in specs/design/student_enrolledcourse_view.html."

Today a Student with an Active enrollment who opens a course (`/courses/:id`) sees one long column: the cover
banner, the title and status, the description, the list of sessions, and then the Materials, FAQ and
Recordings sections one below the other (007 US2, 012 US2 and US4, 013 US2, 017 FR-016, 019 FR-009). To find
the next session or the latest recording they scroll.

The design in [`specs/design/student_enrolledcourse_view.html`](../design/student_enrolledcourse_view.html)
turns this page into a workspace:

- a header with the title, the course status and counts of sessions, materials and recordings;
- a main column with an "About this course" card and one card of tabs: Overview (the sessions), Materials,
  Recordings and FAQ, each tab with its count;
- a side column with the course cover, an "Up next" card for the next session, and a "Quick access" card for
  the latest recording and the latest material.

This feature applies that design to the enrolled Student's view only. Teachers, Admins and everyone without an
Active enrollment keep the page they see today.

## Clarifications

### Session 2026-12-08

- Q: Should the page use the app's existing look (colors, fonts, icons) with the design's layout, or adopt the
  design's own indigo palette and fonts? → A: The app's existing look; only the layout comes from the design
  (FR-018).
- Q: Who else should get the new layout besides Students with an Active enrollment? → A: No one. Students who
  are not enrolled or withdrew, and Teachers who do not own the course, keep today's page (FR-001, FR-002).
- Q: Where should "Up next" go on narrow screens? → A: As designed: the main column first, then the side column
  (cover, Up next, Quick access) below it (FR-015).
- Q: Which material should Quick access offer? → A: Only the most recently added material, chosen
  automatically; teachers do not pick a featured one (FR-014).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See the course at a glance and join the next session (Priority: P1)

An enrolled Student opens their course and sees, without scrolling, the course title and status, how many
sessions, materials and recordings it has, what the course is about, and which session comes next. When the
teacher has started that session, the Student joins it from the "Up next" card.

**Why this priority**: Joining the next live class is the most frequent reason a Student opens a course. Today
the session list is below the description, and the Join button is mixed in with every other session.

**Independent Test**: As a Student with an Active enrollment, open a course with past, scheduled and live
sessions, and check the header, the "About this course" card and the "Up next" card. Start the session as the
teacher and check that the Student can join from "Up next".

**Acceptance Scenarios**:

1. **Given** an enrolled Student, **When** they open the course, **Then** they see the title, the course
   status, an "Enrolled" marker, and the number of sessions, materials and recordings.
2. **Given** a course with a description, **When** the page loads, **Then** "About this course" shows the
   description with its formatting, as today.
3. **Given** a course whose next session is Scheduled, **When** the page loads, **Then** "Up next" shows that
   session's title, its date and time, and its status, and says it can be joined once the teacher starts it.
4. **Given** a session that is Live, **When** the page loads, or the Student returns to the page after the
   session went live, **Then** "Up next" shows it with a Join session button that opens the live classroom.
5. **Given** a course with no Live or upcoming session, **When** the page loads, **Then** "Up next" says no
   session is planned.
6. **Given** a Teacher who owns the course, or an Admin, **When** they open the same course, **Then** they see
   the management view as today, not this design.

---

### User Story 2 - Browse sessions, materials, recordings and FAQ in tabs (Priority: P1)

An enrolled Student switches between Overview (all sessions), Materials, Recordings and FAQ in one card,
instead of scrolling past each section. Every tab shows how many items it holds. Links that point to a part of
the course (for example from a notification) open the right tab.

**Why this priority**: The tabs replace today's long column; without them the redesign has no structure. The
existing links from notifications and the recording page must keep landing on the right content.

**Independent Test**: Open the course, switch through the four tabs with the mouse and with the keyboard, and
open `/courses/:id?tab=materials`, `?tab=recordings` and `?tab=faq` directly.

**Acceptance Scenarios**:

1. **Given** the course page, **When** it opens without a tab in the address, **Then** the Overview tab is
   selected and lists every session with its title, date and time, and status.
2. **Given** a Completed session that has a chat, **When** the Student looks at it in Overview, **Then** it has
   a View chat action, as today.
3. **Given** the Materials, Recordings and FAQ tabs, **When** the Student opens each, **Then** it shows the same
   items and actions as today's sections (download, watch, expand an answer).
4. **Given** a link with `?tab=materials`, `?tab=recordings` or `?tab=faq`, **When** the Student opens it,
   **Then** that tab is selected and in view.
5. **Given** the tab list has keyboard focus, **When** the Student presses the arrow keys, Home or End, **Then**
   the selected tab moves accordingly.
6. **Given** a Student who switches tabs, **When** they reload the page or go back, **Then** the same tab is
   selected.

---

### User Story 3 - Reach the latest recording and material in one click (Priority: P2)

From the "Quick access" card the Student opens the most recent ready recording, or downloads the most recently
added material, without opening a tab first.

**Why this priority**: It saves a step for the two things Students most often return for after a class, but the
same items are already reachable from the tabs.

**Independent Test**: With a course that has two ready recordings and two materials, check that "Quick access"
offers the newest of each and that both actions work. With none of either, check that the card is hidden.

**Acceptance Scenarios**:

1. **Given** a course with at least one ready recording, **When** the page loads, **Then** "Quick access"
   offers "Watch latest recording" with that recording's length, and opens it when chosen.
2. **Given** a course with at least one material, **When** the page loads, **Then** "Quick access" offers to
   download the most recently added material, showing its name, type and size.
3. **Given** a course with no ready recording and no material, **When** the page loads, **Then** the "Quick
   access" card is not shown.

---

### Edge Cases

- **No cover image**: the side column shows the same placeholder the app shows today for a course without a
  cover (019), so the column keeps its shape.
- **No description**: "About this course" says the course has no description, as today.
- **Several sessions Live at once**: "Up next" shows the one that started first; the others are in Overview.
- **A session goes live while the page is open**: the page does not watch for it, as today. "Up next" and
  Overview show the Live status and Join session when the Student returns to the browser tab or opens the page
  again; the "Session started" notification links to the classroom directly.
- **Long titles and file names**: they wrap or are shortened with the full text available, and never push the
  side column off the screen.
- **Empty tabs**: each tab shows the empty message its section shows today ("No materials yet", and so on), and
  its count shows 0.
- **Recordings still processing or failed**: they appear in the Recordings tab as today, but "Watch latest
  recording" only ever points to a ready one.
- **One part fails to load**: for example the recordings. Only that tab and its Quick access entry show the
  existing error message; the rest of the page still works.
- **Enrollment withdrawn while the page is open**: on the next load, the Student sees the non-enrolled view, as
  today.
- **Unknown tab in the address** (`?tab=bogus`): Overview is selected.
- **Narrow screens**: the side column moves below the main column, and the tab list scrolls sideways instead of
  wrapping.

## Requirements *(mandatory)*

### Functional Requirements

**Who sees the new design**

- **FR-001**: The new design MUST be shown only to a signed-in Student with an Active enrollment in the course.
- **FR-002**: Teachers who own the course and Admins MUST keep today's management view. Everyone else without an
  Active enrollment (not enrolled, withdrawn, or invited but not yet enrolled) MUST keep today's view.
- **FR-003**: The redesign MUST NOT show the Student any course, session, material, recording or answer they
  cannot see today, and MUST NOT add any action they cannot take today.

**Header**

- **FR-004**: The page MUST show a "Back to courses" link, an "Enrolled" marker, the course title, the course
  status, and the number of sessions, materials and ready recordings, each with its correct singular or plural
  form in the user's language.

**Main column**

- **FR-005**: An "About this course" card MUST show the course description with the formatting it has today.
- **FR-006**: A tab card MUST offer four tabs in this order: Overview, Materials, Recordings and FAQ. Materials,
  Recordings and FAQ MUST show their item count. A fifth tab, Questions, is added by
  [029-student-questions](../029-student-questions/spec.md).
- **FR-007**: Overview MUST list every session of the course with its title, date and time range, and status,
  with Join session on a Live session and View chat on a Completed session that has a chat, as today (017).
- **FR-008**: Materials, Recordings and FAQ MUST show the same content, states and actions as today's sections
  (012, 013).
- **FR-009**: The selected tab MUST be kept in the page address (`?tab=materials`, `?tab=recordings`,
  `?tab=faq`; Overview when absent), so existing links from notifications and from the recording page open the
  right tab, and reloading the page or returning to it keeps it. Switching tabs does not add history entries,
  so the browser's Back button leaves the page, as on the management view.
- **FR-010**: The tabs MUST be usable with the keyboard alone (arrow keys, Home, End) and MUST be announced as
  tabs by screen readers.

**Side column**

- **FR-011**: The side column MUST show the course cover, or the no-cover placeholder, with the Student's
  enrollment status ("Active enrollment").
- **FR-012**: An "Up next" card MUST show the Live session, or, when none is Live, the next Scheduled session,
  with its title, date and time range, and status.
- **FR-013**: "Up next" MUST offer Join session only while that session is Live. Before that it MUST say the
  session can be joined once the teacher starts it. With no Live or Scheduled session it MUST say no session is
  planned.
- **FR-014**: A "Quick access" card MUST offer the newest ready recording (with its length) and the most
  recently added material (with its name, type and size), each opening or downloading the item. Only one
  material is offered, chosen by the date it was added; teachers do not choose it. An entry with
  nothing to point to MUST be left out, and the card MUST be hidden when both are.

**General**

- **FR-015**: On wide screens the page MUST use the design's two columns, with the side column staying in view
  while the main column scrolls. On narrow screens the columns MUST stack in the design's order: the main column
  first, then the side column (cover, Up next, Quick access). No card is moved ahead of the main column.
- **FR-016**: Loading, empty and error states MUST be shown per card or tab, so one failing part does not hide
  the others.
- **FR-017**: All new text (Enrolled, About this course, Overview, the counts, Up next, Quick access, Watch
  latest recording, Active enrollment, the "Up next" messages) MUST be available in English, Romanian and
  Russian. Dates and times MUST use the user's language and time zone, as elsewhere in the app.
- **FR-018**: The page MUST follow the design's layout, grouping, order of content and labels, and MUST use the
  app's existing colors, fonts, icons and status badges, so it looks like the rest of the app. The design's own
  palette and fonts are not adopted.

### Key Entities

No entity is new or changed. The page reads existing data only:

- **Course**: title, description, status, cover.
- **Enrollment**: whether the Student's enrollment is Active.
- **Course session**: title, start and end, status, live classroom, whether it has a chat.
- **Course material**: name, type, size, date added.
- **Recording**: session, start, length, status (only ready ones can be watched).
- **FAQ item**: question and answer.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| See the redesigned course view | ❌ (management view, unchanged) | ❌ (management view if owner; today's view otherwise) | ✅ enrolled only | The Student's enrollment in this course is Active |
| See today's view of a course they may read | ❌ | ✅ when not the owner | ✅ when not enrolled or withdrawn | Unchanged from 007 |
| Join a live session, watch recordings, download materials, read the FAQ | Unchanged | Unchanged | ✅ enrolled only, as today | Unchanged from 012, 013, 017 |

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: Course page (`/courses/:id`), the enrolled Student's view only.
- **Who sees it**: a Student with an Active enrollment. The decision between the management view, today's view
  and the new view stays where it is made today, and the backend keeps deciding what each user may read.
- **Layout**: as in the design. Header, then a main column (About this course; the tab card) and a side column
  (cover with enrollment status; Up next; Quick access). The cover moves from the top of the page into the side
  column for this view only.
- **Empty / loading / error states**: placeholders while each part loads; the existing empty messages in each
  tab; "No session planned" in Up next; Quick access hidden when empty; the existing error messages with Retry
  per part.
- **Localization**: the new labels and messages listed in FR-017, in en, ro and ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An enrolled Student can join a live session in one click from the moment the course page has
  loaded, without scrolling, on a 1280 × 800 screen.
- **SC-002**: An enrolled Student reaches the latest ready recording or the latest material in at most one click
  from the loaded page.
- **SC-003**: The title, the counts, "About this course" and "Up next" are all visible without scrolling on a
  1280 × 800 screen for a course with a description of up to 600 characters.
- **SC-004**: Every link that opens a course part today (`?tab=materials`, `?tab=recordings`, `?tab=faq`) opens
  the matching tab in 100% of checks.
- **SC-005**: In checks with each role, only Students with an Active enrollment see the new design; Teachers,
  Admins and other users see exactly what they see today (0 differences).
- **SC-006**: All new text is shown in the user's language in en, ro and ru, with no untranslated text.
- **SC-007**: The page can be used with the keyboard alone, and the browser's built-in accessibility audit
  (Lighthouse) reports no failed accessibility checks on it.

## Assumptions

- **Only the enrolled Student's view changes** (confirmed in Clarifications). The view for Students who are not
  enrolled or withdrew, and for Teachers who do not own the course, stays as it is today.
- **The design's sample content is not new data.** Its course, session and file names are examples. The large
  tagline in the side column ("Is it production-ready?") stands for the course cover image (019). No tagline is
  stored.
- **"Up next" follows today's join rule**: a session can be joined only while it is Live (017). The design's
  Join button on a Scheduled session is read as "Join once it starts", not as earlier access.
- **Counts**: the recordings count and "Watch latest recording" use ready recordings only; the Recordings tab
  still lists recordings that are processing, as today.
- **The time zone label** in the design's "About this course" header ("GMT+2") is dropped; times already show
  the user's time zone.
- **No backend change is expected.** Everything the page shows is already available to an enrolled Student.
- Recording playback, material download, the FAQ, the live classroom and the chat history keep their current
  pages and rules.
