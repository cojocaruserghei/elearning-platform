# Feature Specification: Enrollment Notifications for Teachers

**Feature Branch**: `025-enrollment-notifications`

**Created**: 2026-12-09

**Status**: Draft

**Input**: User description: "Teacher should be notified when a student enrolled in course"

**Depends on**:
- [002-enrollments](../002-enrollments/spec.md): how a student enrolls, leaves and enrolls again.
- [008-course-invitations](../008-course-invitations/spec.md): enrolling by accepting an invitation.
- [011-notifications](../011-notifications/spec.md): the notification list, the bell, email copies, the email
  preference and the unsubscribe link.
- [022-realtime-notifications](../022-realtime-notifications/spec.md): live delivery, the toast and the sound.
- [014-user-profiles](../014-user-profiles/spec.md): the student's display name and the teacher's language.

## Clarifications

### Session 2026-12-09

- Q: Should teachers also get an email when a student enrolls, or only the in-app notification? → A: In-app and email; the email follows the existing single email notifications switch (011 FR-005), and a combined notification sends at most one email.
- Q: Should the teacher also be notified when a student withdraws from a course? → A: No; only enrollments notify. Leaving can be a later feature.
- Q: When several students enroll in the same course close together, how should the notifications be grouped? → A: Combine enrollments in the same course within 5 minutes into one notification and one email, as for "material added" (011 FR-008).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - The teacher learns about a new student (Priority: P1)

A student enrolls in a course. The teacher who owns the course gets a notification that names the student and
the course, and can open the course's student list from it.

**Why this priority**: This is the whole request. Today a teacher only finds new students by opening each
course's student list.

**Independent Test**: As a Student, enroll in a Published course. As that course's teacher, the bell's unread
count goes up, the notification names the student and the course, and opening it shows the course's Students
tab with the new student in it.

**Acceptance Scenarios**:

1. **Given** a Published course owned by a teacher, **When** a student enrolls from the course page, **Then**
   the teacher gets one notification naming the student and the course.
2. **Given** the teacher is signed in with the app open, **When** the student enrolls, **Then** the
   notification arrives live, with the toast and sound of 022, without reloading the page.
3. **Given** the teacher opens the notification, **Then** the course opens on its Students tab.
4. **Given** a student enrolls by accepting the teacher's invitation (008), **Then** the teacher gets the same
   notification, saying the student accepted an invitation.
5. **Given** a student who left the course earlier enrolls again, **Then** the teacher is notified as for a new
   enrollment.
6. **Given** an enrollment attempt that fails (course not Published, already enrolled, blocked, invitation not
   usable), **Then** no notification is created.

---

### User Story 2 - Many students enroll at once (Priority: P2)

When several students enroll in the same course within a short time, for example right after a course is
shared, the teacher gets one combined notification instead of one per student.

**Why this priority**: Without this, a popular course floods the teacher's bell and inbox, but the feature
still works for the usual case without it.

**Independent Test**: As three different students, enroll in one course within 5 minutes. The teacher has one
notification for that course saying three students enrolled, naming the most recent one.

**Acceptance Scenarios**:

1. **Given** the teacher has an unread enrollment notification for a course created less than 5 minutes ago,
   **When** another student enrolls, **Then** that notification is updated to count both students instead of a
   new one being added.
2. **Given** the teacher already read that notification, **When** another student enrolls, **Then** a new
   unread notification starts.
3. **Given** the 5 minutes have passed, **When** another student enrolls, **Then** a new notification starts.
4. **Given** enrollments in two different courses of the same teacher, **Then** they are never combined.

---

### User Story 3 - The teacher controls the email copies (Priority: P2)

The teacher receives the notification by email too, following the existing email notifications setting
(011 FR-005), and can turn the emails off without losing the in-app notifications.

**Why this priority**: Teachers who are not in the app still learn about new students, but the in-app
notification already covers the core need.

**Independent Test**: With email notifications on, enroll a student: the teacher gets an email in their
language with an unsubscribe link. Turn email notifications off and enroll another student: only the in-app
notification arrives.

**Acceptance Scenarios**:

1. **Given** the teacher's email notifications are on, **When** a student enrolls, **Then** when the 5-minute
   combining window closes the teacher gets an email in their preferred language naming the student and the course, with a link to the course's student
   list and an unsubscribe link.
2. **Given** the teacher's email notifications are off, **Then** only the in-app notification is created.
3. **Given** enrollments are combined (User Story 2), **Then** the teacher gets at most one email per combined
   notification, sent when the combining window closes.

---

### Edge Cases

- **The student withdraws soon after enrolling**: the notification stays; the Students tab shows the current
  list. Leaving does not notify the teacher (out of scope, see Assumptions).
- **The teacher removes a student who then enrolls again after the block is lifted**: notified as a new
  enrollment.
- **An Admin views the course**: Admins are not notified; only the owning teacher is.
- **The course changes teacher later**: notifications already sent stay with the teacher who got them; new
  enrollments notify the current teacher.
- **The course is archived or deleted after the notification**: opening the notification shows the course if
  the teacher can still see it, otherwise the existing "not available" page.
- **The student changes their display name later**: the notification keeps the name shown when it was
  created.
- **A student account without a display name** (or no longer found): the notification shows a translated
  "A student" instead of a name, never the email address or user name.
- **The teacher's account is deactivated**: no notification or email is created for it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: When a student's enrollment in a course becomes Active (first enrollment, enrolling again after
  leaving, or accepting an invitation), the system MUST create a notification for the teacher who owns the
  course, in the same save as the enrollment.
- **FR-002**: The notification MUST show the student's display name (or "A student" when there is none) and
  the course title. When it covers one student, it MUST also say whether that student came through an
  invitation; the combined wording (FR-005) does not mention invitations. It MUST NOT show the student's email
  address.
- **FR-003**: Opening the notification MUST open that course on its Students tab.
- **FR-004**: The notification MUST be delivered live to the teacher's open sessions with the toast and sound
  rules of 022, and appear in the bell and Notifications page like other notifications (011).
- **FR-005**: An enrollment MUST be combined into the teacher's unread enrollment notification for the same
  course if that notification was created less than 5 minutes earlier, showing the count of students and the
  name of the latest one; otherwise a new notification MUST start. A notification the teacher already read is
  not reopened (research R4).
- **FR-006**: An email copy MUST be sent when the teacher's email notifications are on (011 FR-005), in the
  teacher's preferred language, with an unsubscribe link (011 FR-006); a combined notification MUST send at
  most one email, after its 5-minute window closes.
- **FR-007**: Failed enrollment attempts MUST NOT create notifications or emails.
- **FR-008**: Admins and other teachers MUST NOT receive the notification; only the course's owning teacher
  at the time of enrollment does.
- **FR-009**: The notification text, the toast and the email MUST be available in en, ro and ru.
- **FR-010**: Enrollment notifications MUST follow the existing retention: deleted 180 days after creation
  (011 FR-009).

### Key Entities *(include if feature involves data)*

- **Notification** (existing, 011): a new type, "student enrolled", with the course, the latest student's name,
  the number of students combined and whether the latest one came through an invitation.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Guest | Ownership rule |
|--------|-------|---------|---------|-------|----------------|
| Receive "student enrolled" | ❌ | ✅ | ❌ | ❌ | Only the teacher who owns the course |
| Open it and see the Students tab | ✅ (existing access) | ✅ | ❌ | ❌ | 002 rules for the student list |
| Turn the email copies off | ✅ | ✅ | ✅ | ❌ | Own preference only (011) |

## Business Rules & State Transitions

- **BR-001**: The trigger is an enrollment changing to Active. Withdrawing, being removed, or failed attempts
  do not trigger it.
- **BR-002**: The notification is created by the enrollment use case through the existing notification
  publisher, never by an endpoint (011 FR-004).
- **BR-003**: Combining (FR-005) is per course and per recipient, as for "material added" (011 FR-008).

## API Surface

No new operation. The existing notification list, count and read operations (011) and live delivery (022)
carry the new type.

## Data & Migrations

- **New or changed data**: one new notification type; its display data holds the course, the latest student's
  name, the count and the invitation flag.
- **Existing data**: unchanged; no notifications are created for enrollments made before this feature.
- **Retention / deletion**: 011 FR-009.

## Frontend Experience

- **Screens / routes affected**: the bell list, the Notifications page and the toast show the new type; opening
  it goes to the course's Students tab.
- **Who sees it**: teachers.
- **Wording**: "Ana Popescu enrolled in Algebra 101", "Ana Popescu accepted your invitation to Algebra 101",
  or, combined, "Ana Popescu and 2 other students enrolled in Algebra 101".
- **Localization**: en, ro and ru, with correct plural forms for the combined count.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher with the app open sees a new enrollment within 5 seconds of the student enrolling, in
  at least 95% of enrollments.
- **SC-002**: 100% of successful enrollments produce exactly one new or updated notification for the course's
  teacher; 0 failed attempts produce one.
- **SC-003**: From the notification, the teacher reaches the course's student list in one click.
- **SC-004**: When 20 students enroll in one course within 5 minutes while the teacher hasn't opened the
  notification, the teacher has at most 1 notification and at most 1 email for them.
- **SC-005**: No enrollment notification or email shows a student's email address.

## Assumptions

- **Recipient**: the course has one owning teacher (002); there are no co-teachers to notify.
- **Leaving is out of scope** (Clarifications 2026-12-09): the request is about enrolling. Notifying teachers
  when a student withdraws can be a follow-up.
- **Email copies follow the existing email notifications setting** (011 FR-005); no separate switch for this
  notification type (Clarifications 2026-12-09).
- **Combining window of 5 minutes** matches "material added" (011 FR-008) (Clarifications 2026-12-09).
- **Live delivery** reuses 022 as it is, including no toast inside a live classroom (022 FR-012).
