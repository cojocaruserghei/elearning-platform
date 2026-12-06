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
Recording → Processing → Ready and HLS files appear in RustFS.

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
4. **Given** a student without an Active enrollment or another teacher, **Then** 404. A guest who isn't signed in gets 401.
5. **Given** a recording becomes Ready, **Then** Active-enrollment students and the owning teacher get `RecordingAvailable`.

---

### User Story 3 - Admin removal (Priority: P3)

An Admin deletes a recording for a legal request or a mistake.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they delete a Ready or Failed recording, **Then** its files are removed from storage and the row is marked Deleted.

### Edge Cases

- The teacher starts sharing a screen mid-session: the layout switches to full-frame screen share; when sharing stops it returns to the grid.
- A student shares a screen (004 FR-011c): grid layout with the shared screen as the largest tile.
- Egress crashes mid-session: the webhook reports Failed; the session is unaffected.
- A session is completed seconds after starting: if the recording had started, the short recording is kept. If the session was completed before the recording started, there is none.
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

- **SessionRecording** (NEW, Domain): `Id`, `CourseSessionId`, `EgressId?`, `Status`, `StorageKeyPrefix`, `PlaylistKey?`, `DurationSeconds?`, `SizeBytes?`, `StartedAt`, `EndedAt?`, `FailureReason?`, `DeletedAt?`.
- **RecordingStatus** (NEW enum): Recording, Processing, Ready, Failed, Deleted.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| List recordings | ✅ | own courses | Active enrollment | |
| Watch | ✅ | own courses | Active enrollment | |
| Delete | ✅ | ❌ | ❌ | |

## Business Rules & State Transitions

- **BR-001**: Recording → Processing (classroom closed) → Ready or Failed (webhook). Recording → Ready when the egress ends before the stop. Recording → Failed (start failure or webhook). Ready or Failed → Deleted (Admin).

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/courses/{id}/recordings` | Readers | 200 list | 404 |
| `GET /api/recordings/{id}` | Readers | 200 detail | 404 |
| `GET /api/recordings/{id}/playback` | Readers | 200 `{playlistUrl, expiresAt, startedAt}` | 404, 409 not Ready |
| `GET /api/recordings/{id}/playlist.m3u8?token=…` | Anyone with a valid playback token | 200 rewritten playlist | 401, 404 |
| `GET /api/recordings/{id}/chat` | Readers | 200 chat messages with offsets | 404 |
| `DELETE /api/recordings/{id}` | Admin | 204 | 404; 409 while Recording or Processing, or on a concurrent change |
| `POST /api/webhooks/livekit` | LiveKit (signed) | 200 | 401 bad signature |

## Data & Migrations

- **New or changed data**: `SessionRecordings` table, foreign key to CourseSessions with Restrict, `EgressId` unique when not null.
- **Existing data**: none.
- **Retention / deletion**: forever unless deleted by an Admin.

## Platform Work

- Add `livekit/egress` to `compose.yaml` and AppHost, sharing Redis with the LiveKit server (`infra/livekit/livekit.yaml`).
- Configure the LiveKit webhook URL and key.
- Host the custom layout template (static page) where Egress can load it.

## Frontend Experience

- **Screens / routes affected**: a Recordings section on the course page; `/recordings/:id` player page with HLS playback (hls.js where needed) and a chat panel; a REC indicator in the classroom (004). 013 ships `isRecording` and the `RecordingStateChanged` event; the badge ships with the classroom UI (004 Gaps 12 and 14).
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

## Implementation Notes

- **Platform**:
  - Egress is `livekit/egress:v1.15.0`, configured by `infra/livekit/egress.yaml`. Its health port is 9091 on 127.0.0.1. LiveKit now uses the compose Redis so egress can find it. See [docs/session-recordings.md](../../docs/session-recordings.md).
  - The layout page is a second Vite entry (`recording-layout.html`). The dev server allows the `host.docker.internal` host so egress can load it.
- **Backend**:
  - The bound settings are `RecordingSettings` with `RecordingSettingsValidator` in `infra/Recordings/`; tasks.md T024 names them `RecordingOptions` and `RecordingOptionsValidator`. `app/Recordings/Services/RecordingOptions.cs` holds what the Application layer reads: the limits, content types and playback link lifetime. The validator tests are in `RecordingSettingsValidatorTests.cs`, not `RecordingOptionsValidatorTests.cs`.
  - `appsettings.Development.json` has a published `dev` playback key, so local runs need no user secrets. It is for local work only; the docs say so. The first configured key signs and every key verifies.
  - The recording services, jobs and the reconcile job are registered by `AddRecordings` (`infra/Recordings/RecordingServiceCollectionExtensions.cs`), which `DependencyInjection.cs` calls, instead of inline in `DependencyInjection.cs`.
  - Added beyond data-model.md: check constraints on `DurationSeconds` and `SizeBytes` (not negative) and on Ready rows (playlist, duration and size required).
  - Added helpers not in tasks.md: `ISessionRecordingRepository.GetSessionInfoAsync`, `RecordingReadAccess` (the shared reader check for the five reader queries) and `PlaylistRewrite` (the rewritten playlist with its first `#EXT-X-PROGRAM-DATE-TIME`).
  - The webhook endpoint reads at most 1 MiB and answers 413 above it.
  - `RecordingDeleted` also logs the course ID.
  - Test helpers: `NoOpJobScheduler` and `IgnoredJobHandler<TJob>` in the integration tests, because starting a session now enqueues `StartSessionRecordingJob`.
- **Frontend**:
  - Admin Delete is in `RecordingsSection` (passed to `RecordingRow` through its `actions` prop), with `canDeleteRecording` in `replay.ts`.
  - `isRecording` and `RecordingStateChanged` aren't used by the frontend yet: the REC badge waits for the classroom UI (004 Gap 14).
- **Verification** (2026-12-06):
  - Backend: format and build with no warnings; unit (1806), architecture (26) and integration (197) tests.
  - Frontend: 280 tests, lint and build. The build has `recording-layout.html`, and `hls.js` is only in the `RecordingPage` chunk. en, ro and ru have the same 29 recording keys.
  - [quickstart.md](./quickstart.md) was run against local egress `v1.15.0`, the API and the dev server, with the seeded dev accounts. The classroom UI doesn't exist yet, so a local test page joined the room with livekit-client and published synthetic camera, microphone (440 Hz and 660 Hz tones) and screen tracks, and a small SignalR client sent `AllowMedia` and the chat messages.
    - **1**: the row was Recording with an egress ID within a second; egress logged `START_RECORDING`. Every segment carries `#EXT-X-PROGRAM-DATE-TIME`, and the finished playlist ends with `#EXT-X-ENDLIST`. The room stayed open for the 2.5 minutes before the teacher joined.
    - **2**: frames decoded from the recording showed the camera grid, the teacher's screen full frame, and the student's screen as the large tile beside both cameras. The audio has peaks at both tones.
    - **3**: Ready 5 s after completing the session (324 s, 23.6 MB); the teacher and the student each got `RecordingAvailable`. Chat offsets matched the send times within 1 s.
    - **4**: with egress stopped, the session started in 0.04 s; the row became Failed (`Egress could not start (TwirpException).`) after the RPC timeout, and `RecordingStartFailed` was logged.
    - **5**: a webhook without `Authorization` and one with a made-up JWT both got 401; no row changed.
    - **6, 7, 14** (in the browser as the student): the list showed the Ready recording with duration and Watch, and the failed one with its text and no link. The player has no download control. After seeking, the chat showed exactly the earlier messages; message 4 appeared 0.12 s after its offset, on the frame sent at the same time. Recordings texts were translated in ro and ru.
    - **8**: with 1-minute links, a segment got 403, the player fetched a new `/playback` link and kept playing (42.5 s to 83.7 s in 40 s, never paused).
    - **9**: tampered, missing and other-recording tokens got 401; after expiry the old playlist link got 401 and the old segment URL 403 from RustFS.
    - **10, 11**: a non-enrolled student and another teacher got 404 on the list, detail, playback and chat; anonymous calls got 401; a withdrawn student got 404.
    - **12, 13**: Admin delete of a Ready and a Failed recording gave 204, then 404 for a second delete, playback and the old playlist link; a segment URL fetched before the delete returned 404 after it. The teacher and the student got 403.
    - **15**: the course's used storage stayed 0 bytes.
    - Research R14: the `session_limits` key is accepted without warnings, but the 4-hour stop wasn't run. The recorder never connects to the classroom hub, so it can't appear in 004 presence.
  - **Fixes from the quickstart run**:
    - Egress got `ERR_CONNECTION_REFUSED` loading the layout page: Vite listened on `::1` only and `host.docker.internal` reaches the host's IPv4 loopback. `vite.config.ts` now binds `127.0.0.1`. The failed start was recorded correctly (Failed with the reason, through the webhook).
    - A stopped screen share stayed on the recording as an empty large tile until something else changed in the room: `TrackUnsubscribed` fires while the publication still holds the track. The layout page now also refreshes on `TrackUnpublished`; re-recorded, the camera grid came back right after the share stopped.
    - After refreshing an expired link the player restored the position but stayed paused, because re-attaching hls.js resets the video element. It now resumes playing when it was playing (two new tests).
  - **Not verified**: whether LiveKit retries a webhook answered with 500 or 409 (`ConcurrentChange` still answers 500), and the 4-hour limit.
