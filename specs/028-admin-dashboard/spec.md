# Feature Specification: Admin Dashboard

**Feature Branch**: `028-admin-dashboard`

**Created**: 2026-12-11

**Status**: Implemented

**Input**: User description: "I need a new dashboard for admins. It should show me chart by courses types (published, archived, drafts), Total recording time and number of records, to courses by enrolled students, total students enrolled and not enrolled at all, top 5 courses by enrolled students, the volume and nummber of documents attached to courses, a chart that will show enrolling students and students registrations."

**Depends on**:
- [001-course-management](../001-course-management/spec.md): courses and their Draft, Published and Archived statuses.
- [002-enrollments](../002-enrollments/spec.md): enrollments, their Active and Withdrawn statuses and the enrollment date.
- [005-identity-users](../005-identity-users/spec.md): user accounts, the Student role, active and deactivated
  accounts, and the date an account was created.
- [012-course-materials](../012-course-materials/spec.md): files attached to courses, their size and the virus scan
  result (infected files do not count toward the course quota).
- [013-session-recordings](../013-session-recordings/spec.md): session recordings, their status and duration.
- [024-landing-page](../024-landing-page/spec.md): the home address shows the dashboard to signed-in users.

## Clarifications

### Session 2026-12-11

- Q: What should "to courses by enrolled students" show, next to the top 5 list? → A: Courses grouped by size (0, 1–10, 11–50, 51+ enrolled students), not one bar per course; the top 5 list stays separate.
- Q: Where should Admins find the new dashboard? → A: On the home address in place of the generic dashboard, plus a "Dashboard" link in the Admin navigation; Teachers and Students keep today's dashboard.
- Q: Should a student whose enrollments were all withdrawn count as "not enrolled" or be shown separately? → A: Two groups only; "Not enrolled" means no Active enrollment now, including students who withdrew.
- Q: In the trend chart, what should the "enrolling students" line count per period? → A: Every enrollment by its enrollment date, even if later withdrawn; a student joining 3 courses counts 3 times.
- Q: Which new student accounts should the "Student registrations" line count? → A: Every account with the Student role, by its creation date, however it was created (sign-up, Google sign-in or by an Admin) and even if deactivated later.

## Current Behavior (context)

- Signed-in users, Admins included, see a generic dashboard on the home address. Its numbers are placeholders and
  say nothing about the platform.
- An Admin who wants to know how many courses are published, how many students are enrolled, or how much recorded
  or uploaded content exists has to open the course list, user list and each course one by one.

This feature gives Admins one read-only page that summarizes courses, students, enrollments, recordings and course
materials across the whole platform, with charts for the breakdowns and the trend over time.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The Admin sees the platform at a glance (Priority: P1)

An Admin opens the dashboard and sees the headline numbers: courses by status, students enrolled and not enrolled,
total recorded time with the number of recordings, and the number and total size of course documents.

**Why this priority**: This is the core of the request. One page answering "how big is the platform and how is it
used" is useful on its own even without the rankings and the trend chart.

**Independent Test**: Seed 3 Draft, 5 Published and 2 Archived courses, 10 active students of whom 6 have at least
one Active enrollment, 4 Ready recordings of 30 minutes each, and 7 clean documents of 2 MB each. As an Admin, open
the dashboard. It shows a course status chart with 3 / 5 / 2 (total 10), 6 enrolled and 4 not enrolled students,
"2 h 0 min" across 4 recordings, and 7 documents totalling 14 MB.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they open the dashboard, **Then** they see a chart of courses by status with one
   segment each for Published, Draft and Archived, the count and share of each, and the total number of courses.
2. **Given** the dashboard, **Then** it shows the number of students enrolled (at least one Active enrollment) and
   the number of students not enrolled in any course (no Active enrollment), and the two add up to the number of
   active student accounts.
3. **Given** the dashboard, **Then** it shows the total duration of all watchable recordings in hours and minutes,
   and the number of those recordings.
4. **Given** the dashboard, **Then** it shows the number of documents attached to courses and their total size in
   a readable unit (KB, MB or GB).
5. **Given** a Teacher or a Student, **When** they open the home address, **Then** they see their own dashboard as
   today and never the Admin dashboard; **When** they open the Admin dashboard's address directly, **Then** they
   are refused like any other Admin-only page.
6. **Given** a platform with no courses, students, recordings or documents, **Then** each figure shows zero and
   each chart shows an empty state message instead of an empty drawing.

---

### User Story 2 - The Admin sees which courses attract students (Priority: P2)

An Admin sees how many courses have no, few, some or many enrolled students, and which five courses have the most
students.

**Why this priority**: It tells the Admin where demand is, but the totals of User Story 1 already work without it.

**Independent Test**: Seed 8 Published courses with 60, 12, 9, 9, 5, 3, 1 and 0 Active enrollments. As an Admin,
open the dashboard. The "Courses by enrolled students" chart shows 1 course with 0 students, 5 with 1–10, 1 with
11–50 and 1 with 51+. The "Top 5 courses" list shows 60, 12, 9, 9 and 5 in that order, the two courses with 9
ordered by title.

**Acceptance Scenarios**:

1. **Given** the dashboard, **Then** a "Courses by enrolled students" chart groups the Published and Archived
   courses by their number of Active enrollments into four groups, in this order: "0", "1–10", "11–50" and "51+",
   and shows the number of courses in each group, including groups with zero courses.
2. **Given** the groups, **Then** every Published or Archived course is in exactly one group, and the group counts
   add up to the number of Published and Archived courses.
3. **Given** the dashboard, **Then** a "Top 5 courses" list shows the five courses with the most Active
   enrollments, each with its rank, title, teacher's display name, status and number of enrolled students.
4. **Given** the Admin selects a course in the top 5 list, **Then** the course's management page opens. The groups
   in the chart are not links.
5. **Given** fewer than five courses with at least one enrolled student, **Then** the list shows only those, and
   says "No enrollments yet" when there are none.

---

### User Story 3 - The Admin follows growth over time (Priority: P2)

An Admin sees a chart comparing, period by period, how many students enrolled in courses and how many new student
accounts were registered.

**Why this priority**: It shows whether the platform is growing, but it depends on enough history to be useful.

**Independent Test**: Seed 3 student registrations and 5 enrollments today, and 2 registrations and 1 enrollment
10 days ago. As an Admin, open the dashboard with "Last 30 days". The trend chart shows two series by day; today
has 3 registrations and 5 enrollments, the day 10 days ago has 2 and 1, all other days 0.

**Acceptance Scenarios**:

1. **Given** the dashboard, **Then** a trend chart shows two series, "Enrollments" and "Student registrations",
   one point per period, with a legend and the totals for the selected range.
2. **Given** the range selector, **When** the Admin picks "Last 30 days", "Last 12 weeks" or "Last 12 months",
   **Then** the chart groups by day, week or month respectively; "Last 30 days" is the default.
3. **Given** a period with no enrollments or registrations, **Then** it is shown with zero, not skipped.
4. **Given** the Admin hovers or focuses a point, **Then** they see the period and both values.
5. **Given** periods are grouped, **Then** days, weeks and months follow the Admin's own time zone, and weeks
   start on Monday.

---

### Edge Cases

- **Withdrawn enrollments**: a withdrawn enrollment does not count as enrolled in the totals, the course size groups
  or the top 5. It still counts in the trend chart on the day the student enrolled.
- **Re-enrollment**: a student who withdraws and enrolls again counts once in the totals and the course size groups;
  in the trend chart the enrollment counts on its latest enrollment date.
- **Student enrolled in several courses**: counts once in "enrolled students" and once in each course's figures.
- **Deactivated student accounts**: are left out of "enrolled" and "not enrolled" totals; their enrollments still
  count in the course size groups, the top 5 and the trend chart, which describe course activity.
- **Accounts that are not students** (Admins, Teachers): never counted as students or as registrations.
- **Deactivated student accounts in the trend chart**: still count as registrations on the date they were created.
- **An account whose role changes**: the trend chart uses the account's role at the time the dashboard is loaded,
  because past roles are not kept.
- **Draft courses**: appear in the status chart only. A course that went back to Draft (unpublished or restored)
  keeps its enrollments: its students still count as enrolled, but it is in neither the course size groups nor the
  top 5.
- **Archived courses**: appear in the status chart, and keep their enrollments, recordings and documents in the
  other figures.
- **Recordings that are not watchable** (still recording, processing, failed or deleted): are not counted in the
  recording time or count. A Ready recording without a known duration counts in the number but adds no time.
- **Documents still being scanned**: count. **Infected documents**: do not count, as for the course quota (012).
- **Deleted documents and recordings**: are no longer counted once deleted.
- **A Draft course is deleted**: it disappears from all figures.
- **Very large totals**: recording time over 1,000 hours and storage over 1 GB are shown with thousand separators
  and the right unit, without overflowing their card.
- **One section fails to load**: that section shows an error with "Try again"; the other sections still show.
- **The Admin's role is removed while the page is open**: the next refresh is refused and they are sent to their
  own home page.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST provide an Admin dashboard page that only users with the Admin role can open; all
  its data MUST be refused to anyone else.
- **FR-002**: Admins MUST see the Admin dashboard, in place of the generic dashboard, when they open the home
  address; Teachers and Students MUST keep seeing their current dashboard there. The Admin navigation MUST have a
  "Dashboard" link that opens the Admin dashboard.
- **FR-003**: The dashboard MUST show a chart of all courses by status (Published, Draft, Archived) with each
  status's count and share and the total number of courses.
- **FR-004**: The dashboard MUST show the number of active student accounts with at least one Active enrollment
  ("Enrolled students") and the number with none ("Not enrolled students"), whether they never enrolled or withdrew
  from every course; the two numbers MUST add up to the number of active student accounts.
- **FR-005**: The dashboard MUST show the total duration of all Ready recordings across all courses, in hours and
  minutes, and the number of Ready recordings.
- **FR-006**: The dashboard MUST show the number of documents attached to courses and their total size, counting
  every stored document except those found infected.
- **FR-007**: The dashboard MUST show a "Courses by enrolled students" chart that puts every Published and
  Archived course into exactly one of four groups by its number of Active enrollments: "0", "1–10", "11–50" and
  "51+", in that order, with the number of courses in each group; groups with no courses MUST show zero.
- **FR-008**: The dashboard MUST show a "Top 5 courses" list of the five courses with the most Active enrollments,
  with rank, title, teacher display name, status and number of enrolled students, ties by title; courses with no
  enrolled students MUST NOT appear in it.
- **FR-009**: Selecting a course in the top 5 list MUST open that course's management page.
- **FR-010**: The dashboard MUST show a trend chart with two series per period: enrollments (every enrollment by
  its enrollment date, whatever its current status, so a student joining 3 courses counts 3 times) and student
  registrations (every account with the Student role by its creation date, however it was created and even if it
  was deactivated later), with a range selector for the last 30 days by day (default), the last 12 weeks by week, and the last 12 months by month; periods MUST follow
  the Admin's time zone, weeks MUST start on Monday, the current period MUST be included, and empty periods MUST
  show zero.
- **FR-011**: All figures MUST reflect the data at the moment the page or section is loaded; the page MUST offer a
  "Refresh" action and MUST show the time the data was loaded.
- **FR-012**: Each section MUST show its own loading state, empty state and error state with "Try again", so one
  failed section does not hide the others.
- **FR-013**: Every chart MUST have a text alternative: the values MUST be readable without the chart (labels on
  the chart or a table view), colors MUST NOT be the only way to tell series apart, and points MUST be reachable
  by keyboard.
- **FR-014**: Numbers, durations, sizes and dates MUST be formatted for the Admin's language, and all text MUST be
  available in en, ro and ru.
- **FR-015**: The dashboard MUST be read-only: it MUST NOT change any data, and opening it MUST NOT send
  notifications or emails.

### Key Entities *(include if feature involves data)*

- **Course** (existing): its status and title; its teacher's display name for the top 5.
- **Enrollment** (existing): course, student, status (Active or Withdrawn) and enrollment date.
- **User account** (existing): role, whether active, and creation date (used as the registration date for
  students).
- **Session recording** (existing): course, status and duration.
- **Course material** (existing): course, size and scan result.
- **Dashboard summary** (NEW, computed, not stored): the figures above, computed from existing data each time
  they are requested.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Open the Admin dashboard | ✅ | ❌ | ❌ | — |
| Read any dashboard figure or chart | ✅ | ❌ | ❌ | Platform-wide, all courses |
| Open a course from the dashboard | ✅ | ❌ | ❌ | As on the course list (Admins see every course) |

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Read the dashboard summary (new) | Admin | Course counts by status, enrolled and not enrolled students, recording time and count, document count and size | Unauthorized, Forbidden |
| Read courses by enrolled students (new) | Admin | The number of courses in each size group (0, 1–10, 11–50, 51+) and the top 5 courses with teacher, status and enrollment count | Unauthorized, Forbidden |
| Read the enrollment and registration trend (new) | Admin | One entry per period with both counts, for the chosen range and time zone | Unauthorized, Forbidden, Invalid range or time zone |

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: the home address for Admins (the Admin dashboard replaces the generic dashboard
  for them), and the Admin navigation.
- **Layout**: a row of figure cards (enrolled students, not enrolled students, recording time and count, documents
  and size), then the course status chart, the courses by enrolled students chart with the top 5 list, and the
  trend chart with its range selector. On narrow screens the sections stack in that order.
- **Who sees it**: Admins only.
- **Empty / loading / error states**: each card and chart shows a placeholder while loading, an empty message
  ("No courses yet", "No enrollments yet", "No recordings yet", "No documents yet") when there is nothing to show,
  and an error with "Try again" when it fails.
- **Localization**: en, ro and ru for titles, labels, legends, range names, units, empty and error messages.
  Wording examples: "Enrolled students", "Not enrolled", "Total recording time", "12 h 30 min across 25
  recordings", "48 documents, 1.2 GB".

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An Admin can answer each of the questions in the request (courses per status, recording time and
  count, enrolled and not enrolled students, top 5 courses, document count and size, enrollment and registration
  trend) from the dashboard in under 30 seconds, without opening another page.
- **SC-002**: On a platform with 1,000 courses, 10,000 students and 100,000 enrollments, every section of the
  dashboard shows its data within 3 seconds of opening the page in at least 95% of loads.
- **SC-003**: 100% of the figures match a manual count of the same data at the time of loading.
- **SC-004**: 0 Teachers or Students can see any dashboard figure, through the page or directly.
- **SC-005**: Every chart can be read with a screen reader or keyboard alone.

## Assumptions

- The size groups (0, 1–10, 11–50, 51+) are fixed; Admins cannot change them in this feature.
- In the enrolled and not enrolled totals, "students" are active accounts in the Student role; registrations in
  the trend chart also include deactivated ones (FR-010). Teachers and Admins are never counted.
- "Documents attached to courses" are course materials (012); course cover images and recordings are not
  documents. "Volume" means total file size.
- "Recording time" counts only Ready recordings, the ones students can watch.
- The trend chart counts enrollments by their current enrollment date; because a re-enrollment replaces that date,
  earlier enrollments of the same student in the same course are not counted separately.
- Figures are computed when requested; no live updates and no stored snapshots. Figures up to 1 minute old are
  acceptable if needed to meet SC-002; the "loaded at" time (FR-011) then shows when they were computed.
- No filters (by teacher, date range for totals, or course) and no export in this feature.
- The generic dashboard for Teachers and Students, with its placeholder numbers, is out of scope and unchanged.
