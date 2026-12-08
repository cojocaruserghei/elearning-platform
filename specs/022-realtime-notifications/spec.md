# Feature Specification: Real-Time Notifications

**Feature Branch**: `022-realtime-notifications`

**Created**: 2026-12-08

**Status**: Draft

**Input**: User description: "Implement real-time notifications in app. Right now it shows new notifications only after refresh, I need them in real-time like new messages in facebook messenger. Also I need a notification sound when it arrives and a short Toast that will give concise content of the new notification. Toast should be closed in 5 sec. If notification is about live session a join button should be present in notification and in toast message. (Toast message means something like android toast notification)"

## Clarifications

### Session 2026-12-08

- Q: When the app is open in a background tab or window, should a new notification also show a browser system notification? → A: No. In-app only: a toast in the tab the user is looking at, plus the sound; no browser system notifications and no push when the app is closed.
- Q: How should users control the notification sound? → A: A sound on/off switch in the bell's dropdown, remembered per device (browser), on by default.
- Q: While a user is inside a live classroom, what should happen when a new notification arrives? → A: Show nothing in the classroom: no toast and no sound. The count still updates and the notification waits in the list.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - New notifications appear the moment they are created (Priority: P1)

A signed-in user has the app open on any page. A teacher adds a material, schedules a session or starts a
live session in one of the user's courses. Within a few seconds, without a refresh, the bell's unread count
goes up and, if the notification list is open, the new notification appears at the top of it.

**Why this priority**: This is the core of the request. Today the count is checked about once a minute and
the list only changes after a refresh, so users miss time-sensitive news such as a session that just went
live.

**Independent Test**: Open the app as a Student in one browser and as the course's Teacher in another. The
Teacher adds a material; the Student's bell count goes up and the item appears in the open list within 3
seconds, with no refresh.

**Acceptance Scenarios**:

1. **Given** a Student with the app open and the list closed, **When** a notification for them is created,
   **Then** the bell's unread count increases by one within 3 seconds, without a refresh.
2. **Given** a Student with the notification list open, **When** a notification for them is created,
   **Then** it appears at the top of the list as unread within 3 seconds, and the items already shown keep
   their order. On the Notifications page, the first page gains the new item and the oldest item there moves
   to the next page.
3. **Given** a user who lost their connection, **When** the connection comes back, **Then** the count and the
   list catch up with every notification created while they were offline, without a refresh.
4. **Given** a user with the app open in two tabs, **When** they mark a notification read (or all read) in
   one tab, **Then** the unread count in the other tab matches within 3 seconds.

---

### User Story 2 - A short toast and a sound announce each new notification (Priority: P2)

When a new notification arrives while the app is open, a short message (a "toast") appears near the bottom
of the screen with a concise version of the notification, and a short notification sound plays. The toast
closes by itself after 5 seconds. Clicking it opens the notification, just like clicking it in the list.

**Why this priority**: The live count (US1) is easy to miss. The toast and the sound make sure the user
notices, which is what the request compares to a messenger app. It depends on US1, since there is nothing to
announce until notifications arrive live.

**Independent Test**: With the app open as a Student, have the Teacher add a material. A toast with the
notification's short text appears, a sound plays, and the toast disappears after 5 seconds. Repeat and click
the toast: the material's page opens and the notification is marked read.

**Acceptance Scenarios**:

1. **Given** a user with the app open, **When** a new notification arrives, **Then** a toast shows the
   notification's icon, its title and one short line of detail, in the user's language, and a notification
   sound plays once.
2. **Given** a toast on screen, **When** 5 seconds pass with no pointer over it and no keyboard focus in it,
   **Then** it closes by itself.
3. **Given** a toast on screen, **When** the pointer rests on it or keyboard focus is inside it, **Then** it
   stays open, and its 5 seconds start again once the pointer leaves or focus moves out.
4. **Given** a toast on screen, **When** the user clicks the toast, **Then** the notification is marked read
   and its target opens, the same as clicking it in the list, and the toast closes.
5. **Given** a toast on screen, **When** the user presses its close button, **Then** it closes and the
   notification stays unread.
6. **Given** several notifications arriving within a few seconds, **When** they are shown, **Then** at most 3
   toasts are on screen at once, the newest on top, each closing after its own 5 seconds, and the sound plays
   at most once in any 2 seconds.
7. **Given** a user who has turned notification sounds off, **When** a notification arrives, **Then** the
   toast appears and no sound plays.

---

### User Story 3 - Join a live session straight from the notification (Priority: P2)

When a teacher starts a live session, each enrolled Student gets a "session started" notification. Its toast
and its entry in the notification list both carry a Join button that takes the Student straight into the
live classroom.

**Why this priority**: Joining a live session on time is the most time-sensitive action on the platform.
One click from the toast removes the need to find the course and its session.

**Independent Test**: As the Teacher, start a session in a course where a Student is enrolled and has the app
open. The Student's toast shows Join; clicking it opens the classroom. The same notification in the list also
shows Join while the session is live, and no longer offers it once the session has ended.

**Acceptance Scenarios**:

1. **Given** an enrolled Student with the app open, **When** the teacher starts a session of the course,
   **Then** the toast names the session and the course and shows a Join button.
2. **Given** that toast, **When** the Student presses Join, **Then** the live classroom opens, the
   notification is marked read and the toast closes.
3. **Given** a "session started" notification in the list, **When** the session is still live, **Then** the
   item shows a Join button that opens the classroom.
4. **Given** a "session started" notification in the list, **When** the session has ended or was cancelled,
   **Then** the item shows no Join button and says "You can no longer join this session".
5. **Given** a Student who is no longer enrolled in the course, **When** they look at an older "session
   started" notification, **Then** its list entry shows no Join button and says "You can no longer join this
   session"; if they press Join on a toast, the classroom page tells them they can no longer join and links
   to the course, and they do not enter the class.

---

### Edge Cases

- The browser blocks sound until the user has interacted with the page (common after a fresh load): the toast
  still appears, no error is shown, and sounds work after the first click or key press.
- The app is open in several tabs: each tab updates its count and list, the toast appears in the tab the user
  is looking at, and the sound plays once, not once per tab.
- The tab is in the background when a notification arrives: the count updates, the sound plays once, and no
  toast is queued up to appear later; the notification waits in the list.
- The user is inside a live classroom: no toast appears and no sound plays, in that tab or any other tab of
  the same browser, so the class is not interrupted. The unread count still updates and the notification
  waits in the list.
- The user is already on the page the notification points to (for example the course's Materials tab): the
  toast still appears; clicking it marks the notification read and keeps the user where they are.
- The connection drops: no error is shown to the user; once it is back, the count and list catch up, and only
  notifications newer than one minute are announced with a toast and sound. Older ones appear only in the list.
- A notification is created for one user: no other user's app shows it, receives it or plays a sound for it.
- The user signs out: their tabs stop receiving notifications at once, and nothing is announced on the
  sign-in page.
- A notification type the app does not recognise: it still counts and appears in the list with a generic
  icon, and its toast uses a generic "You have a new notification" text.
- The daily digest is a summary of things already announced: it updates the count and the list live, but
  never produces a toast or a sound.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST deliver each new in-app notification to every open, signed-in session of its
  recipient without a page refresh, so that it is visible within 3 seconds of being created.
- **FR-002**: The bell's unread count MUST update live when a notification arrives and when notifications
  are marked read in another tab or device of the same user.
- **FR-003**: The bell's open list and the first page of the Notifications page MUST show newly arrived
  notifications at the top as unread, keeping the order of the items already shown. Later pages of the
  Notifications page MAY shift by the number of new items when they reload.
- **FR-004**: After a lost connection comes back, the app MUST bring the count and the list up to date with
  everything created while it was away, without a refresh and without showing a notification twice.
- **FR-005**: The app MUST keep working as it does today (count checked at least once a minute and on
  returning to the tab) if live delivery is unavailable.
- **FR-006**: When a notification arrives in the tab the user is looking at, the app MUST show a toast near
  the bottom of the screen with the notification's icon, title and at most one short line of detail, in the
  user's current language.
- **FR-007**: A toast MUST close by itself 5 seconds after it appears. The countdown MUST pause while the
  pointer rests on it or keyboard focus is inside it, and start again from 5 seconds when that ends.
- **FR-008**: A toast MUST have a close button. Clicking the toast itself MUST open the notification exactly
  as clicking it in the list does: mark it read and go to its target.
- **FR-009**: At most 3 notification toasts MUST be on screen at once; when a fourth arrives, the oldest
  closes. At 375 px and 1280 px wide, toasts MUST NOT cover the visible page's primary buttons, the bell, or
  the existing success messages.
- **FR-010**: A notification sound MUST play once when a notification arrives, at most once in any 2 seconds
  and at most once per notification across all the user's open tabs.
- **FR-011**: Users MUST be able to turn notification sounds on and off with a switch in the bell's dropdown;
  the choice MUST be remembered on that device (browser) only. Sounds are on by default.
- **FR-012**: While a live classroom (or the live "watch" view) is open in the user's browser, no toast MUST appear in the classroom and
  no notification sound MUST play in any tab; the unread count still updates. No toast and no sound MUST be
  produced for a notification older than one minute when it reaches the app (for example after a reconnect).
- **FR-013**: A "session started" notification's toast and its list entry MUST show a Join button while the
  session is live. Join MUST open the live classroom, mark the notification read and close the toast.
- **FR-014**: When the user can no longer join the session of a "session started" notification (it ended,
  was cancelled, or their enrollment ended), its list entry MUST show no Join button and say "You can no
  longer join this session". If a toast's Join is pressed in that case, the classroom page MUST tell the user
  they can no longer join and link to the course, without entering the class.
- **FR-015**: Notifications MUST only ever reach their own recipient. Signing out MUST stop delivery to that
  browser at once.
- **FR-016**: Toasts MUST be announced to screen readers politely, without taking keyboard focus away from
  what the user is doing, and every toast control MUST be reachable and usable by keyboard.
- **FR-017**: All new text (toast texts, Join, "You can no longer join this session", sound setting) MUST be available in English,
  Romanian and Russian.
- **FR-018**: Which notifications are created, their content and email delivery MUST NOT change; this
  feature changes only how in-app notifications reach the user.

### Key Entities *(include if feature involves data)*

- **Notification** (EXISTING): the in-app notification a user receives, with its type, content, time and read
  state. Unchanged; it is now also pushed to the recipient as soon as it is created.
- **Unread count** (EXISTING): the number of the user's unread notifications, now kept current live.
- **Notification sound setting** (NEW, per device): whether notification sounds play in this browser. On by
  default. Not shared between devices.
- **Toast** (NEW, on screen only): a short-lived announcement of one notification; never stored.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Receive own notifications live (count, list, toast, sound) | ✅ | ✅ | ✅ | Only notifications whose recipient is the current user |
| Turn notification sounds on or off | ✅ | ✅ | ✅ | Own device only |
| Join a live session from a notification | ❌ | ❌ | enrolled only | Active enrollment in the course, session is live |

Admins and Teachers receive the notification types they receive today (for example a rejected material or a
course invitation); the "session started" type goes to enrolled Students only, as today.

## API Surface *(include if the feature exposes or changes HTTP behavior)*

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| Receive notifications live | Any signed-in user | New notifications and unread-count changes reach the user's open sessions | Not signed in: no connection |
| See which sessions the user can join now (existing "live now" list, 018) | Any signed-in user | The list knows whether to offer Join | Not signed in |

Existing operations (list notifications, unread count, mark read, mark all read, preferences) are unchanged.

## Frontend Experience *(include if the feature has UI)*

- **Screens / routes affected**: the app shell (bell and its list), a new toast area shown on every signed-in
  page, the notification list entry for "session started", and a sound on/off switch in the bell's dropdown.
- **Who sees it**: every signed-in user; Join only appears for enrolled Students.
- **Empty / loading / error states**: live delivery failing is silent and falls back to today's periodic
  check; a toast never shows an error; a list entry that can no longer be joined says so instead of Join.
- **Localization**: toast texts reuse the notification texts already translated; new keys for Join, "You can
  no longer join this session", the close button and the sound setting, in en, ro and ru.

## Realtime Behavior *(include if the feature touches live classrooms)*

- **Live updates**: new notifications and unread-count changes reach each signed-in user's open tabs without a
  refresh, only for that user.
- **Audio/video**: no change to classroom audio or video. While a live classroom is open, notifications show
  no toast there and play no sound, so they never reach the class through the user's microphone.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In 95% of cases, a new notification shows in the recipient's open app (count and toast) within 3
  seconds of being created, with no refresh.
- **SC-002**: An enrolled Student with the app open can be in a just-started live session with one click from
  the toast, within 10 seconds of the teacher starting it.
- **SC-003**: Every toast closes on its own after 5 seconds (±0.5 s) when the user does not interact with it.
- **SC-004**: With the app open in 3 tabs, one notification plays exactly one sound and raises the count by
  one in each tab.
- **SC-005**: In a test with two users, 0 notifications meant for one user ever appear, or make a sound, in the
  other user's app.
- **SC-006**: After 2 minutes offline, the count and the list are correct within 5 seconds of the connection
  returning, with no duplicates.
- **SC-007**: The toast and the Join button pass an automated accessibility check with no failures, and can be
  used with the keyboard alone.

## Assumptions

- The existing notifications (feature 011 and its successors, including 017's "session started"), their types, texts, targets and email delivery
  stay as they are; this feature only adds live delivery, toasts, sound and Join.
- The app already keeps a live connection for classrooms; live notification delivery uses the same signed-in
  identity, and users need no extra permission.
- "Like an Android toast" is read as: short, near the bottom of the screen, out of the way, closing on its
  own. Unlike an Android toast it may hold a button (Join) and a close button, as the request asks.
- The sound is a short, gentle built-in tone that ships with the app; users cannot pick a different sound.
- The sound setting is per device (kept in the browser), not part of the account's email preferences.
- Browser system notifications (the browser's own pop-ups, which need the user's permission) are out of scope,
  both for a background tab and for push when the app is closed; toasts and sound only happen while the app
  is open (Clarifications 2026-12-08).
- A toast is shown only in the tab the user is looking at; background tabs update their count silently.
- The "session started" notification already identifies its session, so whether the session is still live
  can be checked when the list or toast is shown.
