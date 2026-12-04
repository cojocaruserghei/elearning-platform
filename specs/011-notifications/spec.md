# Feature Specification: Notifications

**Feature Branch**: `011-notifications` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04. Flow 4 asked for a morning digest of today's live sessions by email
and in the app. Flows 3, 5 and 6 added invitation, session change, material and recording notifications.
Nothing notifies users today.

**Depends on**:
- [009-email-delivery](../009-email-delivery/spec.md): email copies.
- [015-background-jobs](../015-background-jobs/spec.md): the daily digest job.
- [003-course-sessions](../003-course-sessions/spec.md): sessions for the digest and session change events.
- [014-user-profiles](../014-user-profiles/spec.md): preferred language.

**Used by**: [003](../003-course-sessions/spec.md) (session changes), [008](../008-course-invitations/spec.md)
(invitations), [012](../012-course-materials/spec.md) (materials and FAQ),
[013](../013-session-recordings/spec.md) (recording available).

## Clarifications

### Session 2026-12-04

- Q: When is the morning digest sent? → A: Every day at 07:00 UTC.
- Q: Which sessions does the digest list? → A: Scheduled or Live sessions starting today between 07:00 and 24:00 UTC. *(Default accepted.)*
- Q: Who gets the digest? → A: Students (sessions of courses with an Active enrollment) and teachers (sessions of courses they own). A user with both roles gets one combined digest. Admins get none. Nobody gets an empty digest.
- Q: Can users turn off emails? → A: Yes. One "Email notifications" setting, on by default, with a signed one-click unsubscribe link in every optional email. In-app notifications are always created.
- Q: Does the opt-out cover session change emails? → A: Yes. It covers the digest, session changes, materials, FAQ and recordings. It does **not** cover invitations (008).
- Q: Does the bell update live? → A: No push. The app checks on page load and polls every 60 seconds while the tab is visible.
- Q: Which language do emails use? → A: The user's stored preferred language (014), English as fallback. *(Default accepted.)*
- Q: Are bulk material uploads one notification or many? → A: One. Uploads to the same course within 5 minutes are combined ("3 new materials"). *(Default accepted.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - In-app notifications (Priority: P1)

A user sees a bell with an unread count, opens the list, clicks a notification to go to its page, and
marks notifications read.

**Why this priority**: Every other notification story shows up here.

**Independent Test**: Create a session in a course a student is enrolled in; within 60 seconds the
student's bell shows 1 unread, and clicking it opens the course.

**Acceptance Scenarios**:

1. **Given** unread notifications, **Then** the top bar bell shows the count (99+ above 99).
2. **Given** the dropdown, **Then** it lists the latest 20, newest first, with a link to "See all" (`/notifications`, paged).
3. **Given** a click on a notification, **Then** it is marked read and the app navigates to its target (course, session, schedule, recording, invitation).
4. **Given** "Mark all as read", **Then** the count becomes 0.
5. **Given** the tab is visible, **Then** the count refreshes every 60 seconds; hidden tabs don't poll.

---

### User Story 2 - Morning digest (Priority: P1)

At 07:00 UTC each user with sessions today gets one email and one in-app notification listing them.

**Independent Test**: With a session today at 15:00 UTC, run the digest job; the student and the teacher
each get one notification and one email (in Mailpit). Running it again sends nothing new.

**Acceptance Scenarios**:

1. **Given** Scheduled or Live sessions today between 07:00 and 24:00 UTC, **When** the job runs at 07:00 UTC, **Then** each affected student and teacher gets one `DailyDigest` notification and one email listing course, session title and times.
2. **Given** a teacher's own sessions, **Then** they appear under "You teach today"; attended sessions under "Your sessions today".
3. **Given** emails turned off, **Then** only the in-app notification is created.
4. **Given** the job runs twice on the same day, or on two instances, **Then** each user gets at most one digest that day (unique on user, type and date).
5. **Given** no sessions for a user, **Then** nothing is sent to them.

---

### User Story 3 - Change and content notifications (Priority: P1)

Users are told when something changes in their courses.

**Acceptance Scenarios**:

1. **Given** a session is created, rescheduled or cancelled (003 FR-015), **Then** every Active-enrollment student of the course gets `SessionScheduled`, `SessionRescheduled` or `SessionCancelled`, including the description or the teacher's reason, in the app and by email (opt-out applies).
2. **Given** a clean material is added or an FAQ entry is added or changed (012), **Then** students get `MaterialAdded` (combined per FR-008) or `FaqUpdated`.
3. **Given** an upload is found infected (012), **Then** the uploading teacher gets `MaterialRejected`.
4. **Given** a recording becomes Ready (013), **Then** students and the owning teacher get `RecordingAvailable`.
5. **Given** an invitation to a registered student (008), **Then** they get `InvitationReceived` in the app; the email is sent by 008 regardless of the opt-out.

---

### User Story 4 - Email preference (Priority: P2)

A user turns email notifications off in Settings, or with one click from an email.

**Acceptance Scenarios**:

1. **Given** `/settings`, **Then** an "Email notifications" switch shows the current value and saves it.
2. **Given** the unsubscribe link in an optional email, **When** opened (no login), **Then** emails are turned off and a page confirms it, with a link to turn them back on after logging in.
3. **Given** a tampered or unknown unsubscribe token, **Then** 400 and nothing changes.

### Edge Cases

- A session is rescheduled twice within a minute: both notifications are sent; each carries its own reason.
- A student is removed from a course: they get no further notifications for it.
- A user is deactivated (005): no emails are queued for them; in-app notifications stop being created.
- Notifications older than 180 days are deleted.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST store notifications per user with type, a JSON payload with the target and display data, created time and read time.
- **FR-002**: Users MUST be able to list their notifications (paged, newest first), get the unread count, mark one read, and mark all read. Only their own.
- **FR-003**: The digest job MUST run daily at 07:00 UTC through 015, cover sessions starting 07:00–24:00 UTC that day, and send at most one digest per user per day.
- **FR-004**: Use cases MUST raise notifications through an Application interface (`INotificationPublisher`), stored in the same save as the change. Endpoints MUST NOT send notifications.
- **FR-005**: A single `EmailNotificationsEnabled` preference (default true) MUST control optional emails: digest, session changes, materials, FAQ, recordings. Invitations are not optional.
- **FR-006**: Every optional email MUST carry a signed unsubscribe token (HMAC with a server secret, user ID, no expiry) and a `List-Unsubscribe` header.
- **FR-007**: The frontend MUST poll the unread count every 60 seconds while the tab is visible, and on page load.
- **FR-008**: `MaterialAdded` notifications for the same course and recipient within 5 minutes MUST be combined into one, with a count.
- **FR-009**: Notifications MUST be deleted 180 days after creation.
- **FR-010**: Emails MUST use the recipient's preferred language (014), English as fallback.

### Key Entities

- **Notification** (NEW, Domain): `Id`, `UserId`, `Type`, `PayloadJson`, `CreatedAt`, `ReadAt?`, `DedupKey?` (unique when set, e.g. `digest:{userId}:{date}`).
- **NotificationType** (NEW enum): DailyDigest, SessionScheduled, SessionRescheduled, SessionCancelled, MaterialAdded, FaqUpdated, MaterialRejected, RecordingAvailable, InvitationReceived.
- **NotificationPreferences** (NEW): `UserId`, `EmailNotificationsEnabled`, `UpdatedAt`.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| List, count, mark read | ✅ | ✅ | ✅ | own notifications only |
| Get and update preferences | ✅ | ✅ | ✅ | own only |
| Unsubscribe link | anyone with a valid token | | | token's user |

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/me/notifications?page&pageSize` | Authenticated | 200, paged | 400 |
| `GET /api/me/notifications/unread-count` | Authenticated | 200 `{count}` | — |
| `POST /api/me/notifications/{id}/read` | Authenticated | 204 | 404 not mine |
| `POST /api/me/notifications/read-all` | Authenticated | 204 | — |
| `GET /api/me/notification-preferences` | Authenticated | 200 | — |
| `PUT /api/me/notification-preferences` | Authenticated | 204 | 400 |
| `POST /api/notifications/unsubscribe?token` | Anyone | 204 | 400 invalid token |

## Data & Migrations

- **New or changed data**: `Notifications` (index on `(UserId, ReadAt, CreatedAt)`, unique filtered index on `DedupKey`), `NotificationPreferences`.
- **Existing data**: users without a preferences row are treated as enabled.
- **Retention / deletion**: FR-009, by a 015 cleanup job.

## Frontend Experience

- **Screens / routes affected**: bell and dropdown in the top bar; `/notifications`; an "Email notifications" switch on `/settings`; a public `/unsubscribe` confirmation page.
- **Who sees it**: all authenticated users.
- **Empty / loading / error states**: "You're all caught up"; silent retry for polling errors.
- **Localization**: en, ro, ru for every notification type's text (rendered from the payload on the client) and the email templates (009).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A session change reaches affected students' bells within 60 seconds and their inbox within 2 minutes.
- **SC-002**: No user receives two digests on the same day, with two API instances running (tested).
- **SC-003**: Turning emails off stops all optional emails from the next queued email onward.

## Assumptions

- Admins get notifications only where they are also a teacher or student; no admin-specific types yet.
- Browser push and mobile push are out of scope.
