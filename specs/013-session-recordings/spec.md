# Feature Specification: Session Recordings

**Feature Branch**: `013-session-recordings` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04: "After live session - as student enrolled in course or as teacher of
this course I can see the recording of this live session". Nothing records sessions today: LiveKit Egress
isn't deployed and the API never starts a recording.

**Depends on**:
- [003-course-sessions](../003-course-sessions/spec.md): starting a session starts the recording (003 FR-016).
- [004-live-classrooms](../004-live-classrooms/spec.md): the LiveKit room, chat history (FR-015), screen share (FR-011c), REC indicator (FR-016).
- [012-course-materials](../012-course-materials/spec.md): `IFileStorage` and the bucket.
- [011-notifications](../011-notifications/spec.md): `RecordingAvailable`.
- [002-enrollments](../002-enrollments/spec.md): the recording notice in the enroll step (002 FR-001a).

## Clarifications

### Session 2026-12-04

- Q: When does recording start? → A: Automatically when every session starts. Teachers can't turn it off.
- Q: What does the video show? → A: Everything: all cameras and all audio in a grid. When the **teacher** shares a screen, the shared screen fills the frame. A **student's** screen share is the largest tile in the grid.
- Q: Is there a consent step? → A: No join-time step. Consent is given by enrolling: the enroll step and registration terms say sessions are recorded. The classroom shows a REC indicator.
- Q: Can recordings be downloaded? → A: No. Stream only (HLS, short-lived signed URLs, no download button).
- Q: How long are recordings kept? → A: Forever. They don't count toward the 012 course quota.
- Q: Is the chat shown? → A: Yes, next to the video and in time with it.
- Q: Can withdrawn students watch? → A: No. Access needs an Active enrollment, as for everything else.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Record every session (Priority: P1)

When a session starts, the room is recorded. When the classroom closes, recording stops and the video is
processed.

**Why this priority**: Without recording nothing can be watched later.

**Independent Test**: Start a session, talk for a minute, complete it; a `SessionRecording` goes
Recording → Processing → Ready and HLS files appear in MinIO.

**Acceptance Scenarios**:

1. **Given** a session starts (003), **When** its classroom is saved, **Then** a room composite recording starts through `ISessionRecorder` and a `SessionRecording` is stored as Recording.
2. **Given** starting the recording fails, **Then** the class goes ahead, the failure is logged, and the recording is marked Failed.
3. **Given** the classroom closes and the room is deleted (004 FR-014), **Then** the recording stops and becomes Processing.
4. **Given** LiveKit's `egress_ended` webhook with a valid signature, **Then** the recording becomes Ready with playlist key, duration and size, or Failed.
5. **Given** a webhook with a bad signature, **Then** 401 and nothing changes.

---

### User Story 2 - Watch a recording (Priority: P1)

An enrolled student or the course's teacher opens a past session and watches it with the chat replayed
alongside.

**Independent Test**: As an Active-enrollment student, open a Ready recording, seek to the middle, and
see the chat messages from that moment.

**Acceptance Scenarios**:

1. **Given** a course page or a past session, **Then** its recordings are listed with date, duration and status (Processing, Ready, Failed).
2. **Given** a Ready recording, **When** playback is requested, **Then** the API checks access and returns a signed HLS playlist URL; segment URLs are signed too and expire within 10 minutes.
3. **Given** the player, **Then** there is no download button, and the page shows the session's chat in time with the video: each message appears at `sentAt − recording.startedAt`.
4. **Given** a student without an Active enrollment, another teacher, or a guest, **Then** 404.
5. **Given** a recording becomes Ready, **Then** Active-enrollment students and the owning teacher get `RecordingAvailable`.

---

### User Story 3 - Admin removal (Priority: P3)

An Admin deletes a recording for a legal request or a mistake.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they delete a recording, **Then** its files are removed from storage and the row is marked Deleted.

### Edge Cases

- The teacher starts sharing a screen mid-session: the layout switches to full-frame screen share; when sharing stops it returns to the grid.
- A student shares a screen (004 FR-011c): grid layout with the shared screen as the largest tile.
- Egress crashes mid-session: the webhook reports Failed; the session is unaffected.
- A session is completed seconds after starting: a very short recording is still stored.
- Storage grows forever: the spec accepts this; operators watch bucket size.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Starting a session MUST start a LiveKit room composite egress through an Application `ISessionRecorder`, after the session and classroom are saved. A failure MUST NOT block or roll back the start.
- **FR-002**: The egress MUST use a custom layout: grid of all participants by default; teacher screen share full frame; student screen share as the largest grid tile. All audio MUST be recorded.
- **FR-003**: Output MUST be HLS written to the 012 storage under `recordings/{courseId}/{sessionId}/`.
- **FR-004**: The API MUST accept LiveKit webhooks at an anonymous endpoint and verify the signed webhook token before acting.
- **FR-005**: Playback MUST be allowed only for Active-enrollment students, the owning teacher and Admins, using signed URLs that expire within 10 minutes. No download endpoint MUST exist.
- **FR-006**: Recordings MUST be kept until an Admin deletes them, and MUST NOT count toward the course quota (012 FR-004).
- **FR-007**: The playback page MUST show the session's chat (004 FR-015) synchronized with the video.
- **FR-008**: A Ready recording MUST notify Active-enrollment students and the owning teacher (011).

### Key Entities

- **SessionRecording** (NEW, Domain): `Id`, `CourseSessionId`, `EgressId`, `Status`, `PlaylistKey?`, `DurationSeconds?`, `SizeBytes?`, `StartedAt`, `EndedAt?`, `FailureReason?`.
- **RecordingStatus** (NEW enum): Recording, Processing, Ready, Failed, Deleted.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| List recordings | ✅ | own courses | Active enrollment | |
| Watch | ✅ | own courses | Active enrollment | |
| Delete | ✅ | ❌ | ❌ | |

## Business Rules & State Transitions

- **BR-001**: Recording → Processing (classroom closed) → Ready or Failed (webhook). Recording → Failed (start failure or webhook). Ready → Deleted (Admin).

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/courses/{id}/recordings` | Readers | 200 list | 404 |
| `GET /api/recordings/{id}/playback` | Readers | 200 `{playlistUrl, expiresAt, startedAt}` | 404, 409 not Ready |
| `GET /api/recordings/{id}/chat` | Readers | 200 chat messages with offsets | 404 |
| `DELETE /api/recordings/{id}` | Admin | 204 | 404 |
| `POST /api/webhooks/livekit` | LiveKit (signed) | 200 | 401 bad signature |

## Data & Migrations

- **New or changed data**: `SessionRecordings` table, foreign key to CourseSessions with Restrict, unique `EgressId`.
- **Existing data**: none.
- **Retention / deletion**: forever unless deleted by an Admin.

## Platform Work

- Add `livekit/egress` to `compose.yaml` and AppHost, sharing Redis with the LiveKit server (`infra/livekit/livekit.yaml`).
- Configure the LiveKit webhook URL and key.
- Host the custom layout template (static page) where Egress can load it.

## Frontend Experience

- **Screens / routes affected**: a Recordings section on the course page; `/recordings/:id` player page with HLS playback (hls.js where needed) and a chat panel; a REC indicator in the classroom (004).
- **Who sees it**: per Roles & Access.
- **Empty / loading / error states**: "Processing, we'll notify you"; "Recording failed"; "No recordings yet".
- **Localization**: en, ro, ru.

## Realtime Behavior

- **Audio/video**: Egress joins the room as a hidden recorder participant; it isn't shown in participant lists or counted in presence.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 95% of recordings are Ready within 10 minutes after the classroom closes.
- **SC-002**: A failed recording start never prevents a session from starting (tested by making the recorder throw).
- **SC-003**: Chat messages appear within 1 second of their original time during playback.

## Assumptions

- Streaming only discourages downloading; a determined user can still capture the stream. This is accepted.
- Captions and transcripts are out of scope.
