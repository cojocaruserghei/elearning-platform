# Feature Specification: Admin Assigns the Teacher of an Existing Course

**Feature Branch**: `027-admin-assign-teacher`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Admin should be able to assign teacher to a course."

**Depends on**:
- [001-course-management](../001-course-management/spec.md): the reassign rule (FR-006b, BR-003d) and its
  operation, which already exist in the backend.
- [007-course-management-ui](../007-course-management-ui/spec.md): the course management page, its Details tab,
  the Admin teacher picker used on `/courses/new` (FR-010), and the "You no longer own this course" edge case.
- [011-notifications](../011-notifications/spec.md) and [022-realtime-notifications](../022-realtime-notifications/spec.md):
  the notification list, email copies with the email preference, live delivery, toast and sound.
- [025-enrollment-notifications](../025-enrollment-notifications/spec.md): new enrollments notify the course's
  teacher at the time of enrollment.
- [008-course-invitations](../008-course-invitations/spec.md): invitations sent by the course's teacher.

## Clarifications

### Session 2026-12-09

- Q: Should enrolled students be notified that their course has a new teacher, or only the two teachers? → A: Only the two teachers; students see the new teacher the next time they open the course.
- Q: Should the reassignment be refused until a live session ends, or allowed with the former teacher removed from the live class? → A: Refused with "End the live session first" (conflict), as for archiving during a live session (001 FR-006a). This changes the current backend, which allows it today.
- Q: When an Admin changes a course's teacher, should the app keep a record of who changed it, when, and from which teacher to which? → A: Yes; keep a teacher-change history on the course (Admin, time, former teacher, new teacher), shown to Admins on the Details tab.
- Q: If the new teacher already has their own sessions at the same times as this course's upcoming sessions, what should the "Change teacher" dialog do? → A: Warn the Admin before they confirm, listing the clashing upcoming sessions; the Admin can still confirm.
- Q: If a course's current teacher has been deactivated, should the Admin's course list point that out so the Admin knows to reassign the course? → A: Yes; show an "Inactive teacher" label next to the name on the course list and the Details tab, and add an Admin filter for courses with an inactive teacher.

## Current Behavior (context)

- Admins pick the teacher when they create a course (007 FR-010). After that, nothing in the app lets an Admin
  change the teacher: the course management page has no teacher control and does not show who the teacher is.
- The backend already lets an Admin reassign a Draft or Published course to another active Teacher (001 FR-006b).
  Teachers cannot (403), Archived courses cannot be reassigned (409), and a user who isn't an active Teacher is
  refused (400). The former teacher then gets "not found" for the course; sessions and enrollments stay with it.
- No one is notified when a course changes teacher.

This feature adds the Admin screen for that operation, notifies the people affected, and defines what happens
to the former teacher's access, including during live classes.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The Admin changes a course's teacher (Priority: P1)

An Admin opens a course, sees who teaches it, picks another active teacher from the same searchable list used
when creating a course, confirms, and the course now belongs to that teacher.

**Why this priority**: This is the request. Today an Admin who picked the wrong teacher, or whose teacher left,
has no way to fix it in the app.

**Independent Test**: As an Admin, open a Published course owned by Teacher A, change the teacher to Teacher B
and confirm. The page shows Teacher B as the teacher; Teacher B sees the course in their course list; Teacher A
no longer does.

**Acceptance Scenarios**:

1. **Given** an Admin on the management page of a Draft or Published course, **Then** the Details tab shows the
   current teacher's display name and a "Change teacher" action.
2. **Given** the Admin chooses "Change teacher", **Then** a dialog shows the searchable list of active teachers
   (the same list as on `/courses/new`), with the current teacher marked and not selectable.
3. **Given** the Admin selects another teacher, **When** they confirm, **Then** the course gets the new teacher,
   keeps its status, sessions, enrollments, materials, FAQ and recordings, and the page shows the new teacher
   with a success message.
4. **Given** the Admin cancels the dialog, **Then** nothing changes.
5. **Given** the selected user stopped being an active Teacher before the Admin confirmed, **Then** the change
   is refused with a message saying that teacher is no longer available, and the dialog stays open.
6. **Given** an Archived course, **Then** the teacher is shown but "Change teacher" is not offered; the course must
   be restored first (001 FR-007a).
7. **Given** a Teacher (even the owner) or a Student, **Then** they never see "Change teacher".
8. **Given** the Admin selects a teacher who already has Scheduled or Live sessions overlapping this course's
   upcoming sessions, **Then** before confirming the dialog warns about the clashes and lists each one (this
   course's session, the clashing session, its course and times); the Admin can still confirm or pick someone else.
   With no clashes, no warning is shown.
9. **Given** the Admin's course list, **Then** each course shows its teacher's display name, so the Admin can
   find the courses of a given teacher.
10. **Given** a course whose teacher's account is deactivated, **Then** the Admin sees an "Inactive teacher" label
   next to the name on the course list and the Details tab, and can filter the course list to only those courses.

---

### User Story 2 - The teachers involved are told (Priority: P2)

The new teacher learns that a course was assigned to them, and the former teacher learns it was taken from them,
through the existing notification channels.

**Why this priority**: Without it, the new teacher may not notice a course appeared and the former teacher may
think the course was deleted. The reassignment itself still works without it.

**Independent Test**: Reassign a course from Teacher A to Teacher B. Teacher B gets a notification naming the
course that opens its management page. Teacher A gets a notification naming the course and saying it was moved
to another teacher; it does not link to the course.

**Acceptance Scenarios**:

1. **Given** a course is reassigned, **Then** the new teacher gets a "course assigned to you" notification naming
   the course, delivered live with the toast and sound of 022, and opening it shows the course management page.
2. **Given** a course is reassigned, **Then** the former teacher gets a "course reassigned" notification naming
   the course. It does not link to the course, because they can no longer open it.
3. **Given** a teacher's email notifications are on (011 FR-005), **Then** they also get the notification by email
   in their preferred language with an unsubscribe link; when off, only the in-app notification is created.
4. **Given** the reassignment fails (not found, archived, invalid teacher, forbidden), **Then** no notification
   or email is created.
5. **Given** students enrolled in the course, **Then** they are not notified; they see the new teacher the next
   time they open the course.

---

### User Story 3 - The former teacher's access ends cleanly (Priority: P2)

Once a course is moved, the former teacher can no longer manage it, and anything they had open reacts
predictably instead of failing silently.

**Why this priority**: Access control is the risky part of the change; the existing backend rule covers the
data, but open pages and live classes need defined behavior.

**Independent Test**: With Teacher A's management page open, an Admin reassigns the course to Teacher B. Teacher
A's next action shows "You no longer own this course" and returns them to their course list. Teacher B can
schedule, start and run sessions of the course.

**Acceptance Scenarios**:

1. **Given** the former teacher has the management page open, **When** they try any action, **Then** they see
   "You no longer own this course" and are returned to their course list (007 edge case).
2. **Given** the former teacher opens the course link later, **Then** they see the existing "not available" page.
3. **Given** the new teacher, **Then** they can do everything an owning teacher can: edit, publish, schedule and
   start sessions, manage students, materials, FAQ, recordings and invitations.
4. **Given** a session of the course is Live when the Admin tries to reassign, **Then** the change is refused
   with "End the live session first", nothing changes and no one is notified, as for archiving (001 FR-006a).
5. **Given** new enrollments after the change, **Then** they notify the new teacher (025 FR-008).

---

### Edge Cases

- **Same teacher selected**: the current teacher cannot be selected, so no change and no notifications happen.
- **Two Admins change the same course at once**: the last confirmed change wins; each teacher who gained or lost
  the course is notified once per change.
- **Pending invitations sent by the former teacher**: they stay usable; the invitation still names the teacher
  who sent it, and students who accept join the course as normal.
- **Already scheduled sessions**: they stay on the course and move to the new teacher's schedule. If they clash
  with the new teacher's sessions, the Admin is warned before confirming (FR-016) but the change is not refused;
  the 003 overlap rule is still enforced only when sessions are created or rescheduled.
- **The new teacher's schedule changes between the warning and the confirmation**: the change goes through; the
  warning is advice, not a check at save time.
- **Notifications sent before the change** (for example enrollments, 025): they stay with the teacher who got
  them; opening one as the former teacher shows the "not available" page.
- **The former teacher's account is deactivated**: no notification or email is created for them; the
  reassignment still succeeds.
- **No other active teacher exists**: the dialog says there are no other teachers to choose and cannot be
  confirmed.
- **A session goes Live while the dialog is open**: confirming fails with "End the live session first"; the Admin
  can try again after the session ends.
- **The course is archived by another Admin while the dialog is open**: confirming fails with "Archived courses
  cannot be modified", and the page reloads the course.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The course management page MUST show the course's current teacher (display name) on the Details tab
  to Admins and to the owning teacher.
- **FR-002**: Admins MUST be able to change the teacher of a Draft or Published course from the Details tab,
  choosing from active teachers with the same search behavior as the create form (007 FR-010), and confirming
  before the change is saved.
- **FR-003**: The change MUST follow the existing rule (001 FR-006b, BR-003d): Admin only; not for Archived
  courses; the new teacher must be an active user in the Teacher role; the status does not change; sessions,
  enrollments and all other course content stay with the course.
- **FR-004**: Teachers and Students MUST NOT see the change action, and any attempt by them MUST be refused.
- **FR-005**: Each refusal (not found, forbidden, archived, session is Live, invalid teacher) MUST be shown to the Admin as a clear,
  translated message, keeping the dialog open when the Admin can pick again.
- **FR-006**: After a successful change, the new teacher MUST have full owner access and the former teacher MUST
  lose all owner access immediately, including open pages (their next action is refused and explained).
- **FR-007**: On a successful change, the system MUST notify the new teacher ("course assigned to you", opening the
  course management page) and the former teacher ("course reassigned", naming the course, without a link), in the
  same save as the change.
- **FR-008**: These notifications MUST appear in the bell and the Notifications page (011), arrive live with the
  toast and sound rules of 022, and be emailed when the recipient's email notifications are on, in their preferred
  language with an unsubscribe link (011 FR-005, FR-006).
- **FR-009**: Failed changes MUST NOT create notifications or emails. Deactivated recipients MUST NOT receive them.
- **FR-010**: The Admin's course list MUST show each course's teacher display name.
- **FR-011**: All new text (labels, dialog, messages, notifications and emails) MUST be available in en, ro and ru.
- **FR-012**: The notifications MUST follow the existing retention: deleted 180 days after creation (011 FR-009).
- **FR-013**: The change MUST be refused with a conflict ("End the live session first") while any session of the
  course is Live, and MUST NOT notify anyone in that case.
- **FR-014**: Enrolled students MUST NOT be notified of the change.
- **FR-015**: Each successful change MUST add an entry to the course's teacher-change history, in the same save as
  the change, recording the Admin who made it, when, the former teacher and the new teacher. Failed changes MUST NOT
  add an entry. Admins MUST be able to see the history, newest first, on the course's Details tab; teachers and
  students MUST NOT.
- **FR-016**: After the Admin selects a new teacher and before they confirm, the dialog MUST warn about every
  upcoming Scheduled session of this course whose time range overlaps a Scheduled or Live session of a course the
  new teacher already owns, using the 003 overlap definition (back-to-back sessions don't overlap; Completed and
  Cancelled sessions are ignored). Each clash MUST show both sessions' titles and times and the other course's
  title. The warning MUST NOT block the change.
- **FR-017**: For Admins, the course list and the Details tab MUST label a course's teacher "Inactive teacher" when
  that teacher's account is deactivated, and the Admin course list MUST offer a filter that shows only courses whose
  teacher is deactivated. The filter combines with the existing search, status filter and sort (020). Teachers and
  students MUST NOT see the label or the filter.

### Key Entities *(include if feature involves data)*

- **Course** (existing): its teacher changes; nothing else about it changes.
- **Course teacher change** (NEW): one entry per successful change of a course's teacher, belonging to the
  course: the Admin who made it, the time, the former teacher and the new teacher. Entries are never edited.
- **Notification** (existing, 011): two new types, "course assigned to you" (for the new teacher) and "course
  reassigned" (for the former teacher), each holding the course and its title at the time of the change.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| See the course's teacher on the management page | ✅ | own only | ❌ | Teacher: course.TeacherId == current user |
| Change the course's teacher | ✅ | ❌ | ❌ | Course not Archived; new teacher is an active Teacher |
| See the teacher on the course list | ✅ | ❌ | ❌ | — |
| See the "Inactive teacher" label and filter | ✅ | ❌ | ❌ | — |
| See the course's teacher-change history | ✅ | ❌ | ❌ | — |
| Receive "course assigned to you" | ❌ | ✅ | ❌ | The new teacher only |
| Receive "course reassigned" | ❌ | ✅ | ❌ | The former teacher only |

## Business Rules & State Transitions *(include if the feature changes entity status)*

- **BR-001**: The course's status does not change. A Draft or Published course can change teacher; an Archived
  course cannot (conflict, "Archived courses cannot be modified").
- **BR-002**: The new teacher must exist, be active and have the Teacher role; otherwise the change is refused as
  invalid input.
- **BR-003**: Only Admins may change the teacher; others are refused as forbidden.
- **BR-004**: Notifications are created by the change use case through the existing notification publisher, never
  by an endpoint (011 FR-004).
- **BR-005**: A course with a Live session cannot change teacher; the request is refused as a conflict until the
  session ends. This adds a refusal to the existing 001 rule.

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Change a course's teacher (exists, 001) | Admin | Course with the new teacher; both teachers notified | Not found, Forbidden, Archived, Session is Live, Invalid teacher |
| Read a course / list courses (existing, changed) | As today | Also returns the teacher's display name and, for Admins, whether the teacher is inactive; the list accepts an "inactive teacher only" filter (Admins) | As today |
| List active teachers (exists, 007 FR-010) | Admin | Searchable active teachers | As today |
| Check a course's schedule against a teacher (new) | Admin | The clashing session pairs, possibly none | Not found, Forbidden, Invalid teacher |

## Data & Migrations *(include if the feature stores new data)*

- **New or changed data**: two new notification types, whose display data holds the course and its title; and the
  new teacher-change history (FR-015).
- **Existing data**: unchanged; no notifications or history entries are created for changes made before this
  feature, so existing courses start with an empty history.
- **Retention / deletion**: notifications follow 011 FR-009. History entries are kept as long as the course and
  are deleted with it (a Draft delete, 001 FR-014a). Entries keep pointing at the users involved; a user who can't
  be found is shown as "Unknown user".

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: the course management page's Details tab (teacher shown, "Change teacher"
  dialog, and for Admins the teacher-change history, with "No changes yet" when empty), the Admin course list (teacher column or label), the bell, the Notifications page and the toast.
- **Who sees it**: the change action only for Admins; the teacher name for Admins and the owning teacher.
- **Empty / loading / error states**: while clashes are being checked the confirm button waits; if the check fails,
  the dialog says clashes could not be checked and still lets the Admin confirm. The teacher list shows loading,
  "no other teachers" and a load error as on
  the create form; refusals are shown in the dialog.
- **Localization**: en, ro and ru for the label, dialog, confirmation, messages, both notifications and both
  emails. Wording examples: "Algebra 101 was assigned to you", "Algebra 101 was moved to another teacher".

## Realtime Behavior *(include if the feature touches live classrooms)*

- **Live updates**: both notifications arrive live (022). Open management pages of the former teacher learn of the
  change on their next action.
- **Audio/video**: none. A course cannot change teacher while a session is Live (FR-013), so no one is moved in
  or out of a live class.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An Admin can change a course's teacher in under 1 minute from opening the course, without using the
  API directly.
- **SC-002**: 100% of successful changes give the new teacher owner access and remove the former teacher's owner
  access at once; 0 failed changes alter the course.
- **SC-003**: 100% of successful changes produce exactly one notification for the new teacher and one for the former
  teacher (when active); 0 failed changes produce any.
- **SC-004**: A teacher with the app open sees the notification within 5 seconds of the change in at least 95% of
  changes.
- **SC-005**: An Admin can tell who teaches each course from the course list without opening the course.
- **SC-006**: 100% of successful changes, and 0 failed ones, appear in the course's teacher-change history.
- **SC-007**: An Admin can list every course whose teacher is deactivated in one step from the course list.

## Assumptions

- The backend change rule (001 FR-006b) is kept, plus the live-session refusal (FR-013); this feature also adds the Admin UI, the teacher's name in
  course responses, and the notifications.
- The dialog reuses the create form's teacher search (active teachers, 300 ms search delay, up to 20 matches).
- The former teacher is identified as the teacher just before the change; there is no history of past teachers
  beyond the notifications.
- The Admin who made the change is not notified; the success message is enough.
- Only teacher changes get a history (FR-015). A platform-wide audit log for other course changes stays a known
  gap (001 security checklist CHK008).
- Pending invitations from the former teacher stay usable (008 is unchanged).
- Bulk reassignment (moving all of a teacher's courses at once) is out of scope.
