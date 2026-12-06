# Research: Live Classroom Screen (017)

Checked against the code on 2026-12-06. This feature is the classroom frontend 004 left as Gap 12; most
of the backend exists (004 hub, join token, moderation; 012 materials; 013 recording state; 011
notifications).

## R1. Realtime client

- **Decision**: Add `@microsoft/signalr` (8.x) to the frontend and connect to the existing
  `ClassroomHub` at `/hubs/classrooms/{classroomId}`, passing the access token as `access_token` (the API
  already reads it for this path, `Program.cs`). Use automatic reconnect with delays 0, 2, 5, 10, 10 s,
  then show "Connection lost" with Retry (spec FR-008, SC-006).
- **Rationale**: Chat, presence, hands, publishing permissions, removal, recording state and the closed
  event are all hub messages today (`MessageReceived`, `ChatHistoryReceived`, `ParticipantsUpdated`,
  `ParticipantJoined`, `ParticipantLeft`, `RaisedHandsUpdated`, `MediaPermissionsUpdated`,
  `ParticipantAllowed`, `ParticipantRemoved`, `RecordingStateChanged`, `ClassroomClosed`). Only the
  official client speaks the hub protocol; writing one is not reasonable.
- **Alternatives considered**: HTTP polling as in 016's observer screen. Rejected: sending messages,
  raising hands and moderation are hub methods, and 1-second delivery (SC-002) needs push.
- **Constitution**: a new npm dependency; recorded in plan.md Complexity Tracking.

## R2. Video client

- **Decision**: `livekit-client` 2 (already a dependency, used by `recording-layout`). Join through the
  existing `POST /api/classrooms/{classroomId}/join`, which returns the server URL, token,
  `isModerator` and `canPublishMedia`. Pre-join preview with `createLocalTracks` and
  `Room.getLocalDevices`; adaptive stream and dynacast on; simulcast for camera.
- **Publishing permission changes**: when the teacher allows or stops a student, the backend already
  updates the participant's LiveKit permission (`LiveKitMediaPermissions.CreatePermission`) and the hub
  sends `MediaPermissionsUpdated`. The client enables or disables its buttons from
  `ParticipantPermissionsChanged` and unpublishes its tracks when publishing is taken away.
- **Layout**: screen share first, then the teacher, then others; at most 9 tiles on screen, the rest
  paged; tiles off screen are unsubscribed (adaptive stream) so 30 students stay usable (SC-004).

## R3. Join session button and route

- **Decision**: The classroom route is `/classrooms/:classroomId` (reserved for this in
  `features/schedule/classroom-link.ts`). `classroomPath` now returns that path, which turns on Join on the
  Schedule for every role it already shows Join to (010 R8).
- **Sessions tab**: `GET /api/courses/{courseId}/sessions` gains `classroomId` (nullable, set once the session
  has been started) and `hasChat` (true when the session's classroom has at least
  one message). The sessions tab (teacher) and the student course view show Join session for Live
  sessions and "View chat" for Completed sessions with `hasChat`.
- **Right after Start**: the start mutation's response already makes the list refetch; the session turns
  Live with its classroom id, so Join session appears without a reload (US1 scenario 1).

## R4. Sharing documents

- **Decision**:
  - A shared document is a `CourseMaterial` (spec clarification). `ClassroomMessage` gains
    `SharedMaterialId` (nullable FK to `course_materials`, `ON DELETE SET NULL`). A message has text, a
    shared material, or both; at least one.
  - **Upload during the session**: the client uploads with the existing
    `POST /api/courses/{courseId}/materials` (012; scan, quota, 25 MB, notifications unchanged), then
    calls a new hub method `ShareMaterial(materialId, content?)`.
  - **Pick**: the picker lists the course's Clean materials (existing materials list) and calls
    `ShareMaterial` the same way.
  - New use case `ShareClassroomMaterial` (Command, Handler, Validator, Result, Error): the caller must be
    the course's teacher (a moderator who is not an Admin observer), the classroom Open, the material of
    the same course and not Rejected (Pending is allowed only for a material uploaded by the caller in the
    last 10 minutes, so freshly uploaded files can be shared while they are checked).
- **Live status**: `ScanCourseMaterialJobHandler` already marks materials Clean or Rejected. After saving,
  it calls a new `IClassroomNotifier.SharedMaterialUpdatedAsync(classroomIds, material)` for every Open
  classroom with a message sharing that material, and the hub sends `SharedMaterialUpdated`
  (`{ materialId, scanStatus }`). Clients also refetch the card states after a reconnect.
- **Opening**: cards link to the existing download endpoint (012), which already refuses anything not
  Clean and checks course access (teacher, Admin, active enrollment).
- **Alternatives considered**: A separate "session attachment" table and storage. Rejected: duplicates
  012's checks and storage, and the clarification says uploads become course materials.

## R5. "Session is live" notification

- **Decision**: New `NotificationType.SessionStarted = 10` (stored as int; no schema change).
  `StartCourseSessionCommandHandler` publishes it through `INotificationPublisher` to every Active
  enrollment of the course, in the same unit of work, with no email (`Email = null`) and payload
  `{ courseId, courseTitle, sessionId, sessionTitle, classroomId }`, dedup key `session-started:<sessionId>`.
- **Frontend**: `notification-text.ts` and `notification-target.ts` handle `SessionStarted`; the target is
  `/classrooms/<classroomId>`. The classroom screen shows "This session has ended" for a closed classroom.
- **Timing**: the notification exists within 10 seconds (same transaction as the start). The bell polls
  the unread count every 60 s (`UNREAD_COUNT_POLL_MS`), so it may show up to a minute later; the course
  page and Schedule show Join session immediately on their own refresh. SC-008 is reworded to "stored
  within 10 seconds and shown in the bell within 60 seconds" (spec updated).
- **Alternatives considered**: Lower the poll interval for everyone. Rejected: more load on every page
  for one notification type; a push channel for notifications is a feature of its own.

## R6. Students removed from the course

- **Finding**: `WithdrawEnrollmentCommandHandler` and `RemoveStudentFromCourseCommandHandler` don't touch
  open classrooms, so a withdrawn student stays connected (spec edge case).
- **Decision**: Both handlers, after saving, find the course's Open classrooms through a new
  `ILiveClassroomRepository.GetOpenByCourseIdAsync(courseId)` and, for each one, do what the moderator's
  Remove does for connections:
  - publish an eviction (`IClassroomEvictionChannel.PublishAsync`), which closes the student's hub
    connections on every API instance;
  - remove the student from the LiveKit room (`ILiveKitRoomService.RemoveParticipantAsync`); the hub
    eviction alone would leave their video and audio connected. A student who isn't in the room is not
    an error.

  Rejoining is already refused by the access check (no active enrollment), so no block entry is needed.

## R7. Chat history and "View chat"

- **Decision**: The hub sends the last 50 messages on connect (`ChatHistoryReceived`); the screen shows
  them and appends `MessageReceived`. "View chat" uses the existing
  `GET /api/classrooms/{classroomId}/messages` (oldest first, any classroom status, same access rules as
  the spec) with paging, read-only, at `/classrooms/:classroomId/chat`.
- **Message shape**: `ClassroomChatMessage` gains `sharedMaterial`
  (`{ id, fileName, contentType, sizeBytes, scanStatus }` or null; null also when the material was
  deleted, shown as "File no longer available"). Both the hub and the HTTP endpoint return it.
- **Cross-feature note**: 016's view-only screen first polled page 1 of this endpoint, which is the
  *oldest* page. Fixed on 2026-12-06 in 016's research R5, contract and T055: it now reads the last page
  (from `totalCount`) and follows new pages. 017's View chat pages from the start, which is correct for a
  read-only history.

## R8. Two tabs, removal, end of session

- **Two tabs**: LiveKit replaces a participant with the same identity; the old tab gets
  `Disconnected` with reason `DUPLICATE_IDENTITY` and shows "You joined from another tab". The old tab
  also stops its hub connection, so it no longer receives or sends chat; "Use this tab" joins again and
  restarts both connections.
- **Removed**: hub `ParticipantRemoved` for the current user, or LiveKit `PARTICIPANT_REMOVED` → "You were
  removed from this session".
- **Ended**: hub `ClassroomClosed` or LiveKit `ROOM_DELETED` → "This session has ended"; chat read-only.

## R9. Shared components with 016

- **Decision**: The video grid, track tiles and chat list are built in `features/classroom` and reused by
  016's view-only screen (which has no controls and polls chat). Whichever feature is implemented first
  creates them; the other reuses them.

## R10. Browser support and accessibility

- Desktop Chrome, Edge, Firefox, Safari current versions; mobile portrait layout (video above, chat
  below). All controls are buttons with labels and `aria-pressed`; keyboard shortcuts are out of scope.
  "Turn on sound" when autoplay is blocked (`RoomEvent.AudioPlaybackStatusChanged`).

## R11. Tests

- **Backend**: handler, validator and hub tests for `ShareMaterial`; `ClassroomMessage` factory tests
  (text, material, both, neither); scan job notifies open classrooms; start handler publishes
  `SessionStarted` to active enrollments only; withdraw and remove evict; sessions response fields.
- **Frontend (Vitest)**: hub event reducer (pure function), tile ordering, notification text and target,
  share-file validation (type and size before upload), Join/View chat visibility.
