# Feature Specification: Course Invitations

**Feature Branch**: `008-course-invitations` (not created yet)

**Created**: 2026-12-04

**Status**: Implemented (2026-12-06)

**Input**: Flow modeling, 2026-12-04: "as teacher can open it's course and ... send invitations to specific
students (registered in system) ... send invitations to emails (to advertise a course for not registered
students)".

**Depends on**:
- [001-course-management](../001-course-management/spec.md): only Published courses; unpublish and archive revoke invitations (001 FR-019).
- [002-enrollments](../002-enrollments/spec.md): accepting goes through the normal enroll step, which skips and clears a removal block for an invited student (002 FR-006d).
- [003-course-sessions](../003-course-sessions/spec.md): the course's first session start ends all invitations (003 FR-017).
- [006-public-course-catalog](../006-public-course-catalog/spec.md): the invitation link lands on the catalog page.
- [009-email-delivery](../009-email-delivery/spec.md): every invitation is emailed.
- [011-notifications](../011-notifications/spec.md): registered students also get an in-app notification.
- [015-background-jobs](../015-background-jobs/spec.md): sending emails and marking invitations Expired.

## Clarifications

### Session 2026-12-04

- Q: Can a teacher invite students to a Draft course? → A: No. The course must be Published.
- Q: Does accepting enroll the student at once? → A: No. Accepting opens the normal enroll step; enrolling with a valid invitation marks it Accepted.
- Q: Does an invitation override a removal block (002 FR-006c)? → A: Yes. Enrolling with a valid invitation skips the block and clears it.
- Q: How long is an invitation valid? → A: Until the course's **first** session starts. If no session is scheduled yet, it stays valid until one is scheduled and starts.
- Q: Must an email invitee register with the exact invited address? → A: Yes. The link works only for an account with that email.
- Q: Do registered students get invitations in the app, by email, or both? → A: Both.
- Q: Can admins invite? → A: No. Only the owning teacher. Admins get 403.
- Q: What happens to pending invitations when a course is unpublished or archived? → A: They are revoked for good. Republishing doesn't restore them.
- Q: What happens when the invitee is already enrolled? → A: They are skipped and reported per person; the rest of a bulk invite goes ahead.
- Q: Can someone be invited again after declining? → A: No. A decline is final for that course and person.
- Q: Do invitation emails respect the email opt-out (011)? → A: No. Invitation emails are always sent.
- Q: Can a teacher send invitations after the course has started? → A: No. Since invitations expire at the first session start, sending is refused with 409 "Course has already started." *(Consequence of the validity rule, accepted.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Invite registered students (Priority: P1)

The owning teacher searches for students by name or email, selects several, and invites them. Each
student gets an in-app notification and an email.

**Why this priority**: The direct way for a teacher to fill a course.

**Independent Test**: As the owner of a Published course, invite two students, one of them already
enrolled. The response says one invited and one skipped; the invited student sees the invitation.

**Acceptance Scenarios**:

1. **Given** the owner of a Published course whose sessions haven't started, **When** they search students (at least 3 characters), **Then** they see Active students whose display name contains the text, or whose email equals it exactly, paged. Results show display name and avatar, never the email (014).
2. **Given** selected students, **When** invited, **Then** each gets a Pending invitation, an in-app notification and an email, and the response reports `invited` per student.
3. **Given** a student already Active in the course, already invited (Pending), or who declined before, **Then** they are skipped with `alreadyEnrolled`, `alreadyInvited` or `declined`.
4. **Given** an Admin or another teacher, **When** they invite, **Then** 403.
5. **Given** a Draft or Archived course, **Then** 409 "Course is not published."; given a course with a started session, **Then** 409 "Course has already started."

---

### User Story 2 - Invite by email (Priority: P1)

The owner pastes email addresses of people who may not have an account. Each address gets an email with
a link to the course.

**Why this priority**: Lets teachers advertise courses to people outside the platform.

**Independent Test**: Invite an unregistered address, open the link from Mailpit, register with that
address, and enroll.

**Acceptance Scenarios**:

1. **Given** a list of up to 50 addresses, **When** sent, **Then** invalid addresses are reported as `invalidEmail`, and each valid one gets a Pending invitation and an email.
2. **Given** an address that belongs to a registered Student, **Then** it is treated as a student invitation (User Story 1), including the in-app notification.
3. **Given** the link, **When** opened, **Then** it lands on `/catalog/{courseId}?invitation={token}` and shows "You were invited by {teacher}".
4. **Given** the visitor registers or logs in with **the invited email**, **Then** the Enroll button uses the invitation.
5. **Given** an account with a different email, **When** it tries to use the token, **Then** 403 "This invitation is for another email address."

---

### User Story 3 - Accept or decline (Priority: P1)

A student sees their invitations, opens one, and either enrolls or declines.

**Independent Test**: As an invited student, open "My invitations", enroll from one, and see it marked
Accepted; decline another and see it gone for good.

**Acceptance Scenarios**:

1. **Given** Pending invitations, **When** the student opens "My invitations", **Then** they see course, teacher display name and date sent, with "View course" and "Decline".
2. **Given** a valid invitation, **When** the student enrolls on the course page, **Then** 002 enrolls them, the invitation becomes Accepted, and a removal block (if any) is cleared, all in one save.
3. **Given** "Decline", **Then** the invitation becomes Declined and no new invitation can be sent to this student or email for this course.
4. **Given** an Expired or Revoked invitation, **When** used, **Then** 409 with "This invitation is no longer valid", and enrolling falls back to the normal rules (a removal block still applies).

---

### User Story 4 - Track and revoke invitations (Priority: P2)

The owner sees all invitations of their course and revokes Pending ones.

**Acceptance Scenarios**:

1. **Given** the Invitations tab, **Then** it lists invitations with recipient (student display name or email), status and dates, filterable by status.
2. **Given** a Pending invitation, **When** revoked, **Then** it becomes Revoked and can't be used.

### Edge Cases

- A course is unpublished or archived: all Pending invitations become Revoked in the same save (001 FR-019).
- The course's first session starts: all Pending invitations become Expired in the same save (003 FR-017). Any invitation found Pending afterwards is treated as Expired when used.
- An email invitee registers with the invited address before opening the link: the invitation becomes visible in "My invitations" (matched by normalized email).
- The same address is pasted twice in one request: it's invited once.
- An invited email later becomes a Teacher or Admin account: using the invitation returns 403 (only Students enroll, 002).
- Abuse: at most 200 invitations per course per day; extra ones are refused with 429.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Only the owning teacher MUST be able to send, list and revoke invitations. Admins MUST get 403.
- **FR-002**: Sending MUST require a Published course with no session that has ever started (Live or Completed).
- **FR-003**: An invitation MUST target either a registered Student (by ID) or an email address (normalized to lowercase), never both.
- **FR-004**: A bulk invite MUST return a per-recipient result: `invited`, `alreadyEnrolled`, `alreadyInvited`, `declined`, `invalidEmail` or `notAStudent`. Skipped recipients MUST NOT fail the request.
- **FR-005**: At most one Pending invitation MUST exist per course and student, and per course and email.
- **FR-006**: A Declined invitation MUST block any further invitation for that course and student or email.
- **FR-007**: Each invitation MUST carry a random token, stored only as a hash in `CourseInvitations`. The plain token MAY exist only in the invitation email's queued data in the 009 outbox (`ModelJson`), which 009 sets to null when the email is Sent or Failed. It MUST NOT be logged or stored anywhere else. Links MUST contain the token, never the invitation ID alone.
- **FR-008**: Using an email invitation MUST require the current user's email to equal the invited email (case-insensitive).
- **FR-009**: Enrolling with a valid invitation MUST follow 002 FR-006d: skip and clear a removal block, and mark the invitation Accepted in the same save.
- **FR-010**: Every invitation MUST be emailed through 009, ignoring the email opt-out, in the recipient's preferred language (014) or English.
- **FR-011**: Invitations to registered students MUST also create an `InvitationReceived` notification (011).
- **FR-012**: Unpublishing or archiving MUST revoke Pending invitations; the first session start MUST expire them.
- **FR-013**: A course MUST accept at most 200 new invitations per day; a single request at most 50 recipients.
- **FR-014**: The student search for inviting MUST return only Active Students whose display name contains the search text or whose email equals it exactly, with a minimum of 3 characters, paged, and MUST be available to Teacher and Admin. Results MUST include ID, display name and avatar URL, and MUST NOT include email.

### Key Entities

- **CourseInvitation** (NEW, Domain): `Id`, `CourseId`, `InvitedByTeacherId`, `StudentId?`, `Email?`, `TokenHash`, `Status`, `CreatedAt`, `RespondedAt?`. Unique filtered indexes for Pending per (CourseId, StudentId) and (CourseId, Email).
- **InvitationStatus** (NEW enum): Pending, Accepted, Declined, Revoked, Expired.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Search students to invite | ✅ | ✅ | ❌ | — |
| Send, list, revoke invitations | ❌ | own only | ❌ | course.TeacherId == current user |
| See my invitations, decline | ❌ | ❌ | ✅ | invitation for my ID or email |
| Enroll with an invitation | ❌ | ❌ | ✅ | email must match for email invitations |

## Business Rules & State Transitions

- **BR-001**: Pending → Accepted (enroll with it), Pending → Declined (student), Pending → Revoked (teacher, unpublish, archive), Pending → Expired (first session start). Every other transition returns 409.
- **BR-002**: Accepted, Declined, Revoked and Expired are final.

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/students?search&page&pageSize` | Teacher, Admin | 200, Active students | 400 search too short |
| `POST /api/courses/{id}/invitations` `{studentIds[], emails[]}` | Owner | 200, per-recipient results | 403, 404, 409 not published or started, 429 |
| `GET /api/courses/{id}/invitations?status` | Owner | 200, paged | 403, 404 |
| `POST /api/courses/{id}/invitations/{invitationId}/revoke` | Owner | 204 | 403, 404, 409 not Pending |
| `GET /api/me/invitations` | Student | 200, Pending invitations | — |
| `GET /api/invitations/{token}` | Anyone | 200, course ID, title, teacher name, validity | 404 unknown token |
| `POST /api/me/invitations/{invitationId}/decline` | Student | 204 | 403, 404, 409 not Pending |
| `POST /api/courses/{id}/enrollments` `{invitationToken?}` (changed, 002) | Student | 201 | 002 errors, 403 email mismatch, 409 invitation not valid |

## Data & Migrations

- **New or changed data**: `CourseInvitations` table with the indexes above; foreign keys to Courses and AspNetUsers with Restrict.
- **Existing data**: none.
- **Retention / deletion**: invitations are kept for history.

## Frontend Experience

- **Screens / routes affected**: Invitations tab on the management page (007); "My invitations" page `/invitations` and a dashboard badge; the catalog page handles `?invitation=` (006).
- **Who sees it**: owning teacher for the tab; Students for "My invitations".
- **Empty / loading / error states**: "No invitations yet"; a closed state "Invitations are closed because the course has started"; per-recipient results shown after sending.
- **Localization**: en, ro and ru for all labels, results and the email templates (009).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher can invite 20 students in one action in under a minute.
- **SC-002**: An invited person can go from the email link to an Active enrollment in under 3 minutes, including registration.
- **SC-003**: No invitation can be used after the course's first session started, or after unpublishing or archiving (tested).

## Assumptions

- Because 005 has no email confirmation yet, the exact-email rule proves only that the person has the link and registered with that address. This is accepted.
- The invitation email has to carry the link, so the plain token sits in the 009 outbox row until that email is sent or fails (usually seconds, or a few minutes after a retry). Anyone who can read that table could use a waiting invitation. This is accepted, in the same way as 009's other queued emails.
- Teachers never see student emails (014). Exact-email matching lets a teacher find a known student without the search revealing other addresses.

## Implementation Notes

- 2026-12-06: Built on top of 009 (email outbox) and 011 (notifications), so research R1's interim gaps are closed. A send stores the invitations, the `InvitationReceived` notification for registered students and a `CourseInvitation` email for every recipient in one save (FR-010, FR-011). The send response still returns each new link for "Copy link".
- The plain token exists only in the send response and in the outbox `ModelJson` until that email is Sent or Failed (FR-007). Traces show the preview route as `/api/invitations/{token}`, never the real path.
- Unpublish and archive revoke Pending invitations, and the first session start expires them, each in the same save (001 FR-019, 003 FR-017). Enrolling with an invitation lifts a removal block (002 FR-006d).
- The Invitations tab treats a course as started when any of its sessions is Live or Completed.
- 2026-12-06 quickstart run against the local API, Postgres and Mailpit, with throwaway accounts:
  - Passed: §3 search by exact email; §4 send to a registered student, a new address, a bad address and
    an existing student by email; §5 the email arrived in Mailpit with a working link, the public
    preview, another account refused (403), the newcomer enrolled with the token (201), and the
    preview then showed the invitation as no longer usable; §6 decline (204) and enrolling without an
    invitation; §7 revoke (204). The plain token was not found in `CourseInvitations`, and the sent
    outbox rows had `ModelJson` cleared.
  - The run found two bugs, both fixed with tests: `GET /api/me/invitations` answered 500 (EF couldn't
    translate an ordering placed after the projection), and enrolling with no body answered 415 once the
    request DTO gained a body property. Enroll now clears the default accepts metadata and uses a binder
    that reads the body only when one is sent.
  - Covered by integration tests instead of by hand: §7 expiry on session start and revoke on
    unpublish or archive, and §8 limits and races. Not checked: §9 language and timing in the browser UI.
