# Feature Specification: Course Management UI

**Feature Branch**: `007-course-management-ui` (not created yet)

**Created**: 2026-12-04

**Status**: Implemented (2026-12-05)

**Input**: Flow modeling, 2026-12-04: "as teacher you can create a new course, this will be kept in draft
from start. When creating you can add title, description" and "as teacher can open it's course and edit
details, send invitations to specific students, view enrolled students, send invitations to emails".
This is the frontend feature that [001 Gap 8](../001-course-management/spec.md#known-gaps) set aside.

**Depends on**:
- [001-course-management](../001-course-management/spec.md): create, edit, publish, unpublish, archive, and the new Draft delete (001 FR-014a).
- [002-enrollments](../002-enrollments/spec.md): the roster, removal and lift-block (Students tab).
- [003-course-sessions](../003-course-sessions/spec.md): planning, rescheduling and cancelling sessions (Sessions tab).
- [008-course-invitations](../008-course-invitations/spec.md): Invitations tab.
- [012-course-materials](../012-course-materials/spec.md): Materials and FAQ tabs.
- [029-student-questions](../029-student-questions/spec.md): Questions tab, shown only to the course's teacher (hidden for Admins who don't teach it).

## Clarifications

### Session 2026-12-04

- Q: Where does the user go after creating a course? → A: Back to the course list, with a "Course created" toast. The new Draft is the first card.
- Q: Does a course need more fields now (cover, category, level)? → A: No. Title and description only.
- Q: Can a teacher delete a Draft created by mistake? → A: Yes, only while it is Draft and has no sessions, no enrollments and no materials. Otherwise 409 "archive it instead" (001 FR-014a).
- Q: Can the description be formatted? → A: Yes, Markdown, rendered safely everywhere it is shown. The 4000-character limit counts the Markdown source.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Create a course (Priority: P1)

A teacher presses "New course", fills in a title and a Markdown description, and saves. The course is
created as Draft and they return to the list.

**Why this priority**: Teachers can't create courses without calling the API by hand.

**Independent Test**: Log in as a teacher, create a course from `/courses/new`, and see it first in
`/courses` with a Draft badge and a toast.

**Acceptance Scenarios**:

1. **Given** a Teacher or Admin, **When** they open `/courses`, **Then** a "New course" button is shown. Students don't see it.
2. **Given** the form, **When** the title is empty or over 200 characters, or the description over 4000, **Then** the form shows the error before sending, with a character counter.
3. **Given** valid input from a Teacher, **When** saved, **Then** the course is created as Draft, the list is refreshed, and the user is back on `/courses` with a "Course created" toast.
4. **Given** an Admin, **Then** the form also has a required teacher picker listing active teachers (`GET /api/users/teachers`, see FR-010).
5. **Given** a server error with ProblemDetails (001 T039), **Then** the message is shown on the form and the input is kept.

---

### User Story 2 - Edit details and change status (Priority: P1)

The owner opens their course's management page, edits title and description, and publishes,
unpublishes or archives it.

**Why this priority**: A course can't reach students until it is published.

**Independent Test**: As the owner, edit a Draft's title, publish it, and see the status badge and the
available actions change.

**Acceptance Scenarios**:

1. **Given** the owner or an Admin, **When** they open `/courses/{id}`, **Then** they see the management page with tabs: Details, Sessions, Students, Invitations, Materials, FAQ.
2. **Given** the Details tab on a non-Archived course, **When** they save valid changes, **Then** a toast confirms and the page shows the new values.
3. **Given** a Draft, **Then** Publish is offered; given Published, Unpublish and Archive; given Draft, Archive. Each asks for confirmation.
4. **Given** Archive while a session is Live, **Then** the 409 from 001 FR-006a is shown as "End the live session first".
5. **Given** an Archived course, **Then** the page is read-only, and only Admins see "Restore to Draft" (001 FR-007a).
6. **Given** a Student with an Active enrollment, **When** they open `/courses/{id}`, **Then** they see the student view (description, sessions, materials, FAQ, recordings) without management tabs.

---

### User Story 3 - Delete a Draft (Priority: P2)

A teacher deletes a Draft they created by mistake.

**Why this priority**: Keeps teachers' lists clean; archiving a mistake leaves it there forever.

**Independent Test**: Create a Draft, delete it from its card, and confirm it is gone. Try again on a
Draft with a session and see the "archive it instead" message.

**Acceptance Scenarios**:

1. **Given** a Draft with no sessions, enrollments or materials, **When** the owner or an Admin deletes it and confirms, **Then** it is removed and the list refreshes.
2. **Given** a Draft that has any of those, **When** deleting, **Then** the 409 is shown as "This course has content. Archive it instead."
3. **Given** a Published or Archived course, **Then** Delete is not offered.

---

### User Story 4 - Manage sessions (Priority: P1)

The owner plans, edits, reschedules and cancels sessions from the Sessions tab.

**Why this priority**: Gives teachers their first session UI (003 Gap 11).

**Independent Test**: Plan a session in local time, see it in UTC in the API, reschedule it with a reason.

**Acceptance Scenarios**:

1. **Given** the Sessions tab, **When** the owner plans a session with title, Markdown description and local start and end, **Then** it is sent as UTC and listed. A note says enrolled students are notified (003 FR-015).
2. **Given** reschedule or cancel, **Then** a required reason field (1–500 characters) is shown (003 FR-014).
3. **Given** 400 (start in the past) or 409 (overlap, archived, outside the start window), **Then** the message is shown on the form.
4. **Given** a Scheduled session in its start window, **Then** "Start" is offered; given Live, "Open classroom" and "Complete".

---

### User Story 5 - Students and Invitations tabs (Priority: P2)

The owner sees the roster, removes students or lifts a block, and manages invitations.

**Independent Test**: Remove a student from the Students tab and see their status change to Removed.

**Acceptance Scenarios**:

1. **Given** the Students tab, **Then** it lists Active, Withdrawn and Removed students per 002 FR-009c (display name and avatar for teachers; email also for Admins), each linking to the student profile (014).
2. **Given** an Active student, **When** the owner removes them and confirms, **Then** the roster refreshes.
3. **Given** a removed student, **When** "Lift block" is pressed, **Then** they can enroll again.
4. **Given** the Invitations tab, **Then** it follows 008's rules: owner only (hidden for Admins), Published only, closed after the first session started.

### Edge Cases

- Two teachers' tabs open on the same course: the second save after a status change gets 409 and the page reloads the course.
- The owner is changed by an Admin (001 FR-006b) while the former owner has the page open: the next action gets 403 and the page shows "You no longer own this course".
- The user loses the Teacher role: route guards send them to the student view.
- Unsaved edits when switching tabs: the user is asked to confirm leaving.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The frontend MUST offer create, edit, publish, unpublish, archive and (Admin) restore, using the 001 endpoints through `src/lib/api-client.ts` and TanStack Query mutations that refresh `coursesQueryKeys`.
- **FR-002**: Create MUST return the user to `/courses` with a toast.
- **FR-003**: Course descriptions MUST be edited as Markdown with a preview, and rendered with a sanitizing Markdown renderer (no raw HTML) on every page that shows them.
- **FR-004**: Client-side validation MUST match the API limits (title 1–200 after trimming, description ≤ 4000).
- **FR-005**: The management page MUST be shown only to the owning teacher and Admins. Tabs not allowed for the viewer MUST be hidden (Invitations and, since [029](../029-student-questions/spec.md), Questions for Admins who don't teach the course).
- **FR-006**: Every destructive or status-changing action MUST ask for confirmation.
- **FR-007**: Delete MUST be offered only for Draft courses and MUST handle the 409 from 001 FR-014a.
- **FR-008**: Session times MUST be entered and shown in browser local time and sent as UTC.
- **FR-009**: All text MUST be translated in en, ro and ru, including the 13 `courses.*` keys still missing in ro and ru (001 T071).
- **FR-010**: Admins creating a course MUST pick the teacher from active teachers. The backend MUST provide `GET /api/users/teachers?search=` (AdminOnly, Active users in the Teacher role, display name and ID, paged).

### Key Entities

- None new. Uses Course (001), CourseSession (003), Enrollment (002), CourseInvitation (008), CourseMaterial and CourseFaqItem (012).

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| New course button and form | ✅ (picks teacher) | ✅ | ❌ | — |
| Management page | ✅ | own only | ❌ | course.TeacherId == current user |
| Delete Draft | ✅ | own only | ❌ | Draft with no content |
| Restore to Draft | ✅ | ❌ | ❌ | — |
| Invitations tab | ❌ | own only | ❌ | 008 |

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `DELETE /api/courses/{id}` (001 FR-014a) | Owner, Admin | 204 | 403, 404, 409 not Draft or has content |
| `GET /api/users/teachers?search&page&pageSize` | Admin | 200, active teachers | 400 |

Every other call already exists or is defined in 001, 002, 003, 008 and 012.

## Data & Migrations

- None. Markdown is stored in the existing description columns.

## Frontend Experience

- **Screens / routes affected**: `/courses` (New course button, Draft badges, Delete on Draft cards), `/courses/new`, `/courses/:id` (management page with tabs, or student view).
- **Who sees it**: Teacher and Admin via `RoleProtectedRoute` for `/courses/new`; the management tabs by ownership.
- **Empty / loading / error states**: empty tabs ("No sessions planned yet", "No students yet"); skeletons; ProblemDetails messages inline.
- **Localization**: en, ro, ru for every label, toast, confirmation and error.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher can create a course and plan its first session in under 2 minutes without using the API directly.
- **SC-002**: Every API failure on these screens shows a translated message; none shows a raw status code.
- **SC-003**: Markdown with `<script>` or inline event handlers renders as text, never as executable HTML (tested).

## Assumptions

- Markdown rendering uses a library with HTML disabled; the plan picks it.
- Course cover images and categories are out of scope.
- The admin teacher picker is part of this feature because no other feature needs it yet.

## Known Gaps

| # | Gap | Notes |
|---|-----|-------|
| 1 | No Invitations, Materials or FAQ tabs | 008 and 012 have no backend yet; the tab table in `CourseManagementView` takes one line per new tab (research R1) |
| 2 | No "Open classroom" action on a Live session | Waits for 004's frontend and a classroom ID in `GET /api/courses/{id}/sessions` (research R13) |
| 3 | In-app navigation away from a dirty form isn't guarded | Tab switches ask first and `beforeunload` covers reload and close; links in the app need a data router for `useBlocker` (research R8) |
| 4 | The roster doesn't link to student profiles | Waits for 014 |
| 5 | No avatar images | The roster shows initials; no endpoint returns avatar images yet |
| 6 | Error messages are mapped from the server's English text | Unknown texts fall back by status, so nothing untranslated shows; stable ProblemDetails codes would remove the text matching (research R3) |
| 7 | The quickstart run against the live stack (T067) is not recorded | The automated checks pass; §4–§12 still need a manual pass, including the ro and ru check and the SC-001 timing |
