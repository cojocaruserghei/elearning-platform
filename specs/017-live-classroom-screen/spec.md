# Feature Specification: Live Classroom Screen

**Feature Branch**: `017-live-classroom-screen`

**Created**: 2026-12-06

**Status**: Draft

**Input**: User description: "After a teacher started a new live session he should see a button to join session and go live with video, chat and document attachments in real time."

## Clarifications

### Session 2026-12-06

- Q: Where do shared documents come from, and who can share them? → A: Both a new upload and an existing
  course material; teacher only. New uploads become course materials.
- Q: Are students in scope? → A: Yes: students join, and the teacher manages the room (User Stories 4 and 5).
- Q: When a teacher starts a session, should enrolled students be told it is live? → A: Yes, by in-app
  notification only ("{Session} in {course} is live", with a Join link); no email.
- Q: Who sees and hears a student the teacher has allowed to publish? → A: Everyone in the room.
- Q: Can participants reread a session's chat after it ends? → A: Yes, read-only: "View chat" on each
  completed session for the course's teacher, Admins and actively enrolled students.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Teacher joins the session they started and goes live (Priority: P1)

A teacher starts a session from the course's sessions tab, as today. The session then shows a **Join
session** button, also shown on the Schedule. Join opens the classroom screen. The teacher sees a camera
and microphone preview, picks devices, and enters the room. Once in, they turn the camera, microphone and
screen sharing on and off, see themselves and everyone who publishes video, and hear everyone who speaks.
The screen shows the course and session titles, the running time, a REC badge while the session is
recorded, and **Leave** and **Finish session** buttons.

**Why this priority**: Starting a session today opens a room that nobody can enter from the app (004
Gap 12). Without this screen the live part of the platform can't be used at all.

**Independent Test**: As a teacher, start a session, choose Join session, allow the camera and
microphone, and check that the preview shows, that after entering the teacher's video and microphone are
live, that screen sharing starts and stops, and that Leave returns to the course with the session still
live.

**Acceptance Scenarios**:

1. **Given** a teacher has just started a session, **When** the sessions tab refreshes, **Then** that session
   shows Join session, and so does its entry on the Schedule.
2. **Given** a session is Scheduled, Completed or Cancelled, **When** the teacher looks at it, **Then** there
   is no Join session button.
3. **Given** the teacher chooses Join session, **When** the classroom opens, **Then** a preview shows their
   camera and microphone level with device pickers, and "Enter classroom" with camera and microphone
   on or off as chosen.
4. **Given** the teacher enters, **When** they turn the camera, microphone or screen share on or off, **Then**
   the change shows for them and for every participant within 2 seconds.
5. **Given** the teacher is in the room, **When** students publish video or speak, **Then** the teacher sees
   and hears them.
6. **Given** the session is being recorded, **When** the teacher is in the room, **Then** a REC badge shows,
   and it appears or disappears when recording starts or stops.
7. **Given** the teacher chooses Leave, **When** they confirm, **Then** they return to the course page and the
   session stays live; Join session brings them back in.
8. **Given** the teacher chooses Finish session, **When** they confirm the warning, **Then** the session ends
   for everyone, as finishing does today.
9. **Given** the browser refuses camera or microphone access, **When** the preview opens, **Then** it explains
   how to allow access and still lets the teacher enter without them.

---

### User Story 2 - Chat in real time (Priority: P1)

Everyone in the classroom has a chat panel. It shows the earlier messages of the session and every new
one as it is sent, with the sender's name and time. Participants type and send messages; the panel
stays scrolled to the newest message unless the user has scrolled up, in which case it shows a "New
messages" marker.

**Why this priority**: Chat is how students ask questions without interrupting and is half of what the
teacher asked for.

**Independent Test**: With a teacher and a student in the room, send messages from each side and check
they appear on the other side within 1 second, in order, and stay after a reload.

**Acceptance Scenarios**:

1. **Given** a participant enters the room, **When** the chat panel loads, **Then** it shows the session's
   earlier messages in order.
2. **Given** a participant sends a message, **When** it is accepted, **Then** every participant sees it within
   1 second.
3. **Given** a message is empty or longer than 2,000 characters, **When** the participant tries to send it,
   **Then** it is refused with the reason and the text stays in the box.
4. **Given** the connection drops, **When** it comes back, **Then** the chat reconnects on its own and shows
   any messages sent meanwhile.
5. **Given** a session has been completed, **When** the course's teacher, an Admin or an actively enrolled
   student chooses "View chat" on it in the course's sessions list, **Then** they see that session's
   messages and shared-document cards, read-only, in order.

---

### User Story 3 - Share documents in the session (Priority: P2)

During the session, the teacher shares documents with the room from the chat panel. A shared document
appears in the chat as an attachment card (file name, type, size) that every participant can open or
download once it has been checked for viruses.
The teacher either uploads a new file or picks an existing material from the course's Materials. A new
upload is added to the course's Materials, so it stays available after the session. Only the teacher
shares documents; students open them.

**Why this priority**: Handouts make the session more useful, but video and chat come first.

**Independent Test**: As the teacher in a live session, upload a PDF and pick an existing course
material; check that the upload appears in every participant's chat as "Checking…" and then as
downloadable, that the picked material appears as downloadable at once, that a student can open both,
and that the uploaded PDF is listed in the course's Materials.

**Acceptance Scenarios**:

1. **Given** the teacher uploads an allowed document, **When** it is sent, **Then** every participant sees an
   attachment card in the chat within 1 second, marked "Checking…" until the virus check passes, and the
   file is added to the course's Materials.
2. **Given** the teacher picks an existing, already-checked course material, **When** it is sent, **Then**
   every participant sees an openable attachment card within 1 second.
3. **Given** the check passes, **When** participants look at the card, **Then** they can open or download the
   file.
4. **Given** the check finds a threat, **When** participants look at the card, **Then** it says the file was
   rejected and cannot be opened; the teacher is told the file was rejected.
5. **Given** a file is over 25 MB or not an allowed type, **When** the teacher tries to share it, **Then** it
   is refused with the reason before anything is sent.
6. **Given** the session has ended, **When** an enrolled student opens the course, **Then** the session's
   shared documents are still available to them.

---

### User Story 4 - Students join the live session (Priority: P2)

Actively enrolled students see Join session on a live session (course page and Schedule) and enter the
same classroom screen. They see and hear the teacher and shared screens, use the chat, open shared
documents, and raise their hand. They can turn on their camera and microphone only after the teacher
allows them.

**Why this priority**: The classroom is for students; the teacher going live is only useful when
students can join. It comes after US1 and US2 because it reuses that screen.

**Independent Test**: As an enrolled student, open the course while a session is live, choose Join
session, and check that the teacher's video and audio play, chat works both ways, and the camera and
microphone buttons stay disabled until the teacher allows them.

**Acceptance Scenarios**:

1. **Given** a session of a course the student is actively enrolled in is live, **When** they open the course
   or the Schedule, **Then** Join session is shown; it is not shown to students who aren't enrolled.
2. **Given** the teacher starts a session, **When** it goes live, **Then** every actively enrolled student
   gets an in-app notification "{Session} in {course} is live" (in their bell within 60 seconds), whose Join link opens the
   classroom; no email is sent.
3. **Given** the student is in the room without permission to publish, **When** they look at the camera and
   microphone buttons, **Then** the buttons are disabled with "Ask the teacher to allow you".
4. **Given** the student raises their hand, **When** the teacher looks at the participant list, **Then** the
   student is marked with a raised hand within 2 seconds; the teacher can lower it.
5. **Given** the teacher allows a student, **When** the permission arrives, **Then** the student's camera and
   microphone buttons become active without rejoining, and once turned on the teacher and the other
   students see and hear them; when the teacher takes the permission back, the student's tracks stop.
6. **Given** the teacher removes a student, **When** it happens, **Then** the student leaves the room with
   "You were removed from this session" and can't rejoin it.

---

### User Story 5 - Teacher manages the room (Priority: P3)

The teacher has a participant list showing who is in the room, who has a raised hand, and who may
publish. From it they allow or stop a student's camera and microphone, lower a hand, and remove a
student, using what 004 already provides.

**Why this priority**: Useful for larger groups; a small class can run with video and chat alone.

**Independent Test**: With two students in the room, allow one, lower a raised hand, and remove the
other, checking each change reaches the students within 2 seconds.

**Acceptance Scenarios**:

1. **Given** students are in the room, **When** the teacher opens the participant list, **Then** it shows each
   participant's name, raised hand and publishing permission, updated live.
2. **Given** the teacher chooses Remove on a student, **When** they confirm, **Then** the student is
   disconnected and blocked for the rest of the session.

---

### Edge Cases

- The teacher opens Join session in two tabs: the second takes over and the first shows "You joined from
  another tab".
- The session is finished (by the teacher, an Admin or a reschedule rule) while people are in the room:
  everyone sees "This session has ended" with a way back to the course; the chat becomes read-only.
- The connection drops: the screen shows "Reconnecting…" and returns on its own; after 30 seconds without
  success it offers Retry.
- The camera is used by another app: the preview says so and lets the user enter without it.
- The browser blocks sound until the page is clicked: a "Turn on sound" button appears.
- A shared document is still being checked when the session ends: it becomes available once the check
  passes; it is never offered before.
- An Admin watching through 016's view-only screen stays hidden from the participant list.
- A student whose enrollment is withdrawn during the session is disconnected and can't rejoin.
- Many participants (e.g., 30) publish video: the screen shows the teacher and screen share first and
  pages or shrinks the others so it stays usable.
- A student opens the "session is live" notification after the session ended: the link shows "This session
  has ended" with a way to the course.
- Join session is shown, but the classroom closed in the meantime: entering shows "This session has
  ended".

## Requirements *(mandatory)*

### Functional Requirements

**Joining**

- **FR-001**: A live session MUST show Join session to the course's teacher on the course's sessions tab
  and on the Schedule, as soon as the session is started.
- **FR-002**: Join session MUST NOT be shown for sessions that are not live.
- **FR-003**: Before entering, the screen MUST show a camera and microphone preview with device pickers
  and on/off choices, and MUST let the user enter with neither when access is refused or no device exists.

**Video and audio**

- **FR-004**: In the room, a user allowed to publish MUST be able to turn camera, microphone and screen
  sharing on and off; changes MUST reach other participants within 2 seconds.
- **FR-005**: Every participant MUST see the video and screen shares and hear the audio of everyone who
  publishes, with the screen share and the teacher given the most space.
- **FR-006**: The screen MUST show the course and session titles, the running time, and a REC badge
  whenever the session is being recorded.
- **FR-007**: Leave MUST disconnect the user and keep the session live; Finish session (teacher and Admin
  only) MUST end it after a warning, with the same effects as finishing today.
- **FR-008**: The screen MUST reconnect on its own after a dropped connection and show the
  "Reconnecting…", "This session has ended", "You were removed" and "Connection lost" states.

**Chat**

- **FR-009**: The chat MUST show the session's earlier messages on entry and each new message to every
  participant within 1 second, in send order, with sender name and time.
- **FR-010**: Sending MUST refuse empty messages and messages over 2,000 characters, keeping the text.
- **FR-011**: The chat MUST become read-only when the session ends.
- **FR-011a**: Each completed session on the course page MUST offer "View chat" to the course's teacher,
  Admins and actively enrolled students, showing its messages and shared-document cards read-only. It MUST
  NOT be offered for sessions that never went live or have no messages.

**Shared documents**

- **FR-012**: The course's teacher MUST be able to share documents with the room from the chat, either by
  uploading a new file or by picking a Clean material of the course. Students MUST NOT be able to share
  documents.
- **FR-012a**: A file uploaded in the session MUST be added to the course's Materials, with the same
  notifications and rules as an upload from the Materials tab, and the chat card MUST point to it.
- **FR-013**: Shared documents MUST follow the course materials rules: allowed types, at most 25 MB, and a
  virus check before anyone can open them.
- **FR-014**: A shared document MUST appear in every participant's chat within 1 second as "Checking…",
  then as openable or rejected.
- **FR-015**: Documents shared in a session MUST stay available to the course's teacher, Admins and
  actively enrolled students after the session ends.

**Students and moderation**

- **FR-016**: Actively enrolled students MUST see Join session on live sessions of their courses (course
  page and Schedule) and enter the same screen.
- **FR-016a**: Starting a session MUST send every actively enrolled student an in-app notification
  "{Session} in {course} is live" with a link that opens the classroom. No email is sent for it.
- **FR-017**: Students MUST be able to publish camera and microphone only while the teacher allows them,
  and MUST be able to raise and lower their hand. An allowed student's camera and microphone MUST reach
  everyone in the room (teacher and other students), like the teacher's.
- **FR-018**: The teacher MUST see a live participant list with raised hands and publishing permission,
  and be able to allow or stop a student's publishing, lower a hand, and remove a student.

**General**

- **FR-019**: All new user-facing text MUST be available in English, Romanian and Russian.
- **FR-020**: The screen MUST work in current desktop Chrome, Edge, Firefox and Safari; on phones it MUST be
  usable in portrait with video above and chat below.

### Key Entities

- **CourseSession** (existing, unchanged): Join session appears while it is Live.
- **LiveClassroom** (existing, unchanged): the room users enter.
- **ClassroomMessage** (EXTENSION): a message may carry one shared document instead of, or in addition
  to, text.
- **CourseMaterial** (existing, reused): a document shared in a session is a course material, either
  picked or newly uploaded; its check status drives the chat card.
- **ClassroomMessage → CourseMaterial** (NEW link): which material a chat message shares.
- **Notification** (EXTENSION): a new type, "session started", in-app only.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| See Join session | ✅ (016 view-only screen) | own courses | actively enrolled | course.TeacherId == current user; enrollment Active |
| Enter the classroom screen | via 016 only | own courses | actively enrolled, not removed | 004 access rules |
| Publish camera, mic, screen | n/a | ✅ | when allowed by the teacher | 004 FR-011b |
| Send chat messages | ❌ (hidden observer) | ✅ | ✅ | |
| Share documents (upload or pick a material) | ❌ | ✅ | ❌ | course's teacher |
| Open shared documents | ✅ | ✅ | actively enrolled | |
| Read a completed session's chat ("View chat") | ✅ | own courses | actively enrolled | course.TeacherId == current user; enrollment Active |
| Raise hand | n/a | n/a | ✅ | |
| Allow publishing, lower hands, remove | n/a | ✅ | ❌ | course's teacher |
| Finish session | ✅ | own courses | ❌ | course.TeacherId == current user |

## Business Rules & State Transitions

- **BR-001**: Join session exists only while the session is Live and its classroom is Open.
- **BR-002**: A shared document can be opened only after its check status is Clean; Rejected documents are
  never served.
- **BR-003**: A removed student stays blocked for the rest of that session (004 FR-011a).

## Frontend Experience

- **Screens / routes affected**: course sessions tab (Join session, View chat), Schedule (Join), new
  classroom screen, read-only session chat view.
- **Who sees it**: course's teacher and actively enrolled students; Admins use 016's view-only screen.
- **Empty / loading / error states**: preview loading, no devices, access refused, connecting,
  reconnecting, ended, removed, connection lost; empty chat; document "Checking…" and "Rejected".
- **Localization**: every new label and state in en / ro / ru.

## Realtime Behavior

- **Live updates**: chat messages, shared documents and their check status, raised hands, publishing
  permissions, participants joining and leaving, recording state, session end.
- **Audio/video**: the teacher publishes camera, microphone and screen; students publish only while
  allowed; removed users are disconnected; Admins watching via 016 stay hidden.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A teacher goes from starting a session to being live on camera in under 30 seconds.
- **SC-002**: Chat messages and shared-document cards reach every participant within 1 second in 95% of
  sends.
- **SC-003**: Camera, microphone and screen-share changes reach other participants within 2 seconds.
- **SC-004**: A session with a teacher and 30 students runs for 60 minutes without anyone having to reload.
- **SC-005**: A clean 10 MB PDF shared in a session can be opened by students within 2 minutes.
- **SC-006**: After a dropped connection of up to 30 seconds, users are back in the room without action.
- **SC-007**: Every new text is present in en, ro and ru.
- **SC-008**: The "session is live" notification exists for every enrolled student within 10 seconds of the
  start and shows in their notification bell within 60 seconds.

## Assumptions

- This feature is the classroom frontend that 004 lists as Gap 12; it reuses 004's access rules, chat,
  hand raising, publishing permissions and removal, and 013's recording state.
- Starting a session stays as today (sessions tab, 007); this feature adds what happens after it.
- Shared documents are course materials (012): same types, size limit, virus scan, storage, quota and
  notifications. A picked material that isn't Clean can't be shared.
- Students are in scope (User Stories 4 and 5), using what 004's backend already provides.
- 016's view-only Admin screen stays separate; Admins don't get a publishing classroom.
- Browser support: current desktop browsers and mobile browsers in portrait; native apps are out of scope.
- Out of scope: breakout rooms, whiteboard, polls, chat reactions or editing, private messages,
  background blur.
