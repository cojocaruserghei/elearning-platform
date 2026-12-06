# Research: Session Recordings

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-06

Each section records a decision, why it was made, and what else was considered. The codebase facts
were read from the repository on this date.

## What exists today

- **Session start** (`StartCourseSessionCommandHandler`): starts the session, creates the `LiveClassroom`,
  ends pending invitations, and saves once. Nothing talks to LiveKit at start; the LiveKit room is
  created implicitly when the first participant joins with a token.
- **Session end** (`CompleteCourseSessionCommandHandler`): closes the classroom and schedules
  `DeleteClassroomRoomJob` 5 minutes later (`RoomDeletionDelay`). Completing is the only path that
  closes a classroom; no job auto-completes an overdue Live session.
- **LiveKit**: `Livekit.Server.Sdk.Dotnet` 1.2.7, wrapped in `Infrastructure/LiveKit`. Room names come
  from `LiveKitRoomNames.For(classroomId)`, identities are user IDs in `N` format, and tokens carry no
  role. The SDK already has `EgressServiceClient` (`StartRoomCompositeEgress`, `StopEgress`,
  `ListEgress`), `SegmentedFileOutput`, `S3Upload` (with `ForcePathStyle`), `AzureBlobUpload` and
  `WebhookReceiver.Receive(byte[] body, string authHeader, ...)`. **No new backend package is needed.**
- **Jobs** (015): `IJobScheduler.Enqueue/Schedule` buffers jobs until the unit of work commits;
  `IRecurringJob` runs sweeps (012's `RescanPendingMaterialsJob`). Hangfire underneath.
- **Storage** (012): `IFileStorage` (put, open, delete, signed attachment URL), S3 and Azure Blob
  providers, RustFS locally. The 012 interface comment already says 013 adds the HLS method.
- **Access** (012): `CourseContentAccess.ForReadAsync` allows Admins, the course's teacher and
  Active-enrollment students, and returns NotFound for everyone else.
- **Chat** (004): `ClassroomMessage` rows (`ClassroomId`, `SenderDisplayName`, `Content`, `SentAt`)
  behind `IClassroomMessageRepository` (recent and paged reads).
- **Notifications** (011): `NotificationType.RecordingAvailable` and `RecordingAvailablePayload(CourseId,
  CourseTitle, SessionId, SessionTitle)` exist; nothing raises them yet. The frontend links the type to
  the course's sessions tab.
- **Signed tokens**: `UnsubscribeTokenSigner` (Infrastructure) signs with HMAC-SHA256 and a list of
  configured keys for rotation. Infrastructure may not reference `Microsoft.AspNetCore.*`
  (`LayerDependencyTests`), so ASP.NET Data Protection isn't available there.
- **Frontend**: no live classroom UI exists (004 Gap 12), so there is no `livekit-client`, no classroom
  page and nowhere to show a REC indicator yet (004 Gap 14). The enroll step already shows the
  recording notice (`catalog.enroll.recordingNotice`, 002 FR-001a).
- **Platform**: `compose.yaml` runs `livekit/livekit-server:latest` with `infra/livekit/livekit.yaml`
  (single node, no Redis, no webhook) and Redis, RustFS, ClamAV, Mailpit, PostgreSQL.

## R1. Starting the recording

**Decision**:
- `StartCourseSessionCommandHandler` enqueues `StartSessionRecordingJob(SessionId)` through
  `IJobScheduler` before its save, so the job is handed over only when the session and classroom are
  saved (FR-001) and a failed save drops it.
- The job handler loads the session, course and classroom, and calls `ISessionRecorder.StartAsync`.
  The recorder (Infrastructure) first **creates the LiveKit room** (`CreateRoom`, idempotent), then starts a
  room composite egress. On success the handler stores a `SessionRecording` in `Recording` with the
  egress ID.
- **Any recorder exception is caught**: the handler logs it at Error, stores a `SessionRecording` in
  `Failed` with a short reason, and the job ends successfully. It doesn't retry, because a retry
  minutes later would record a different part of the class with no clear owner. Database errors aren't
  caught, so the job framework retries those.
- A session already having a non-Deleted recording makes the job a no-op (idempotent re-run).
- After the egress starts, the handler reloads the session. If it is no longer Live (the stop job ran
  before this save), it stops the egress at once and stores the row as Processing, so a session completed
  seconds after starting still keeps its short recording.

**Rationale**:
- The job runs after the commit, so the start request never waits for LiveKit and can't be rolled back
  by it (SC-002). The `IJobScheduler` buffering gives "after the session and classroom are saved" for
  free.
- A room composite egress needs the room to exist. At session start nobody has joined, so the room
  doesn't exist yet; creating it explicitly avoids depending on who joins first. The room gets a long
  empty timeout (2 hours) so it isn't closed before the teacher arrives; `DeleteClassroomRoomJob` still
  deletes it after completion.

**Alternatives considered**:
- Calling the recorder inside the start request after the save: adds LiveKit latency to the request and
  needs its own second save; a crash between the two leaves no trace. Rejected.
- Starting on LiveKit's `room_started` webhook: records only from the first join, but couples recording
  to webhook delivery and contradicts FR-001 ("starting a session starts the recording"). Rejected.
- Retrying failed starts: see above.

## R2. Stopping the recording

**Decision**:
- `CompleteCourseSessionCommandHandler` enqueues `StopSessionRecordingJob(SessionId)` (no delay) next to
  the existing `DeleteClassroomRoomJob`.
- The job calls `ISessionRecorder.StopAsync(egressId)` for the session's `Recording` row and marks it
  `Processing`. An egress that LiveKit no longer knows (404) or that already ended is not an error: the
  row stays as it is and the webhook or the sweep (R4) finishes it.
- Deleting the room 5 minutes later (004 FR-014) ends any egress still running, as a backstop.

**Rationale**: Stopping at completion keeps the recording from running 5 empty minutes until the room
is deleted. The spec's "recording stops when the room is deleted" still holds as the backstop.

**Alternatives considered**: relying only on room deletion (5 extra minutes of video, and the status
stays `Recording` until the webhook). Rejected.

## R3. LiveKit webhooks

**Decision**:
- `POST /api/webhooks/livekit`, anonymous, one FastEndpoints class. It reads the **raw body bytes** and
  the `Authorization` header and sends `HandleLiveKitWebhookCommand(Body, AuthorizationHeader)`.
- The handler asks `ILiveKitWebhookVerifier` (Application interface; Infrastructure wraps
  `WebhookReceiver` with `LiveKit:ApiKey`/`ApiSecret`) to verify and parse. A bad or missing signature
  or body hash returns `InvalidSignature` → **401**, and nothing changes (US1 AC5).
- Only egress events are handled: `egress_started` (sets the actual start time), `egress_updated` with
  status `EGRESS_ENDING` (→ `Processing`), and `egress_ended`. Other events (rooms, participants, tracks)
  are acknowledged with 200 and ignored.
- `egress_ended` maps the egress status:
  - `EGRESS_COMPLETE`, or `EGRESS_LIMIT_REACHED` with at least one segment → **Ready**, with the
    playlist key, duration (seconds, rounded) and total size from the segment results.
  - `EGRESS_FAILED`, `EGRESS_ABORTED`, or `LIMIT_REACHED` with no segments → **Failed**, with the egress
    error as the reason (truncated to 500 characters).
- Unknown egress IDs (another environment on the same LiveKit) → 200, ignored. A repeated event for a
  finished recording → 200, no change. A concurrency conflict → 500, so LiveKit retries.
- The verifier is the only place that touches the SDK's webhook types; the handler sees an Application
  record `LiveKitEgressEvent`.

**Rationale**: LiveKit signs the SHA-256 of the exact body in a JWT in `Authorization`; the
`byte[]` overload avoids re-encoding. Keeping the verification behind an interface makes the handler
unit-testable without real tokens; one integration test signs a real token with the SDK.

## R4. Reconciliation sweep

**Decision**: a recurring job `ReconcileRecordingsJob` every 10 minutes. For each recording in
`Recording` or `Processing` whose session is no longer Live, or that has been `Processing` for more than
10 minutes, it asks `ISessionRecorder.GetStatusAsync(egressId)` (`ListEgress` by ID) and applies the same
mapping as `egress_ended`. A recording still `Processing` after 24 hours, or whose egress LiveKit no longer
knows, becomes `Failed` ("Recording result was not received") and is logged at Error.

**Rationale**: webhooks can be missed (API down, network). SC-001 (95% Ready within 10 minutes) needs a
safety net, as 012's `materials.rescan-pending` sweep does for scans.

## R5. Output format and where files go

**Decision**:
- Room composite egress with one `SegmentedFileOutput` (HLS), preset `H264_720P_30`, 6-second segments,
  playlist `playlist.m3u8`, under the prefix `recordings/{courseId}/{sessionId}/{recordingId}/`. The
  prefix comes from a new `StorageKeys.RecordingPrefix(...)`; nothing comes from user input.
- **Egress writes the files itself** to the 012 bucket, with upload settings built from `StorageOptions`:
  `S3Upload` (access key, secret, region, bucket, endpoint, `ForcePathStyle`) for `S3`, or
  `AzureBlobUpload` (account name and key parsed from the connection string, container) for `AzureBlob`.
  The endpoint egress uses can differ from the API's (`Recordings:EgressStorageEndpoint`, for example
  `http://rustfs:9000` inside the compose network).
- The `Ready` row keeps the **playlist key** (`…/playlist.m3u8`); segments are listed in the playlist.
- Recordings aren't `CourseMaterials` rows, so the 012 quota (which sums material sizes) never counts
  them (FR-006). Nothing deletes them except an Admin (R12).
- Egress's `session_limits.segment_output_max_duration` is set to 4 hours, so a session nobody completes
  doesn't record forever; the result is `LIMIT_REACHED` and the recorded part is kept (R3).

**Rationale**: HLS is what FR-003 asks for and plays in every browser through hls.js or natively. Egress
uploading directly avoids moving video through the API. FR-003's folder gets one subfolder per recording,
so a second recording of the same session (for example after a manual retry) can't overwrite the first.

**Alternatives considered**: MP4 file output (no streaming without a full download, and FR-005 forbids
download); egress writing to a local volume and the API uploading (doubles the I/O). Rejected.

## R6. Layout template

**Decision**:
- A custom egress template page, `recording-layout.html`, built as a **second entry of the existing Vite
  app** (`frontend/education-platform-web`), using `livekit-client` (new npm dependency). Egress opens
  `Recordings:LayoutUrl` with `url` and `token` query parameters and records the page.
- The page joins the room as the hidden recorder (egress's token), subscribes to everything, and renders:
  - **grid** of all camera tiles by default;
  - **full frame** when a moderator (teacher or Admin) publishes a screen share;
  - a student's screen share as the **largest grid tile** (004 FR-011c);
  - every remote audio track played through an `<audio>` element. Egress records the page's sound, so a
    track the page doesn't play is missing from the recording.
- Moderators are told apart by a participant attribute `role` (`moderator` or `participant`) that
  `LiveKitClassroomConnectionTokenProvider` now adds to every token (004 already knows `isModerator`).
- The page logs `START_RECORDING` once connected (the egress template protocol), so the recording
  starts when the page is ready, and has no other UI, no auth and no API calls.
- Hosted wherever the SPA is hosted (`/recording-layout.html`). Locally egress reaches the Vite dev
  server at `http://host.docker.internal:5173/recording-layout.html`.

**Rationale**: FR-002 needs a layout the built-in templates don't have (teacher share full frame, student
share in the grid). A second Vite entry reuses the frontend's toolchain and lint without loading the SPA
(auth, router, query client).

**Alternatives considered**: built-in `grid`/`speaker` templates (can't tell teacher from student);
a separate npm project (another toolchain to maintain). Rejected.

## R7. Signed playback

**Decision**:
- `GET /api/recordings/{id}/playback` checks access (R10) and returns `playlistUrl`, `expiresAt` and
  `startedAt`. `playlistUrl` points at the API:
  `/api/recordings/{id}/playlist.m3u8?token=…`.
- The **token** is signed by `IPlaybackTokenSigner` (Infrastructure, HMAC-SHA256 with rotating keys
  under `Recordings:Playback:Keys`, the same scheme as `UnsubscribeTokenSigner`). It carries the
  recording ID, the user ID and the expiry, and lives **10 minutes**.
- `GET /api/recordings/{id}/playlist.m3u8` is anonymous: it checks the token (signature, expiry, recording
  ID), reads the playlist from storage, and returns it with **every segment line replaced by a signed
  storage URL** from the new `IFileStorage.GetStreamUrl(key, contentType, lifetime)` (inline, no
  attachment), valid for the token's remaining lifetime. A bad, expired or mismatched token → 401;
  a recording that isn't Ready any more → 404.
- **No download endpoint** exists (FR-005); the player hides download controls (R8).
- Signed segment URLs are fetched by hls.js with XHR, so the **bucket needs CORS** for `GET` from the
  frontend origins. `StorageBucketInitializer` (Development) sets it from the new `Storage:CorsOrigins`;
  elsewhere the operator sets it (documented in `docs/storage-and-scanning.md`).

**Rationale**:
- A signed playlist alone isn't enough: segment paths inside it are relative and would resolve to
  unsigned storage URLs. Rewriting the playlist per request is cheap (presigning is a local HMAC; a
  3-hour recording has about 1,800 segments).
- Native HLS players (Safari without MSE) can't add an `Authorization` header, so the playlist URL must
  carry its own short-lived token.
- HMAC with configured keys works in Infrastructure without ASP.NET and survives restarts and multiple
  instances.

**Alternatives considered**:
- Proxying segments through the API: all video bytes through the API. Rejected.
- Redirecting each segment request to a signed URL: a cross-origin redirect after a cross-origin request
  sends `Origin: null`, which needs a wildcard CORS rule. Rejected.
- ASP.NET Data Protection: can't be used from Infrastructure (layer rule), and keys are per machine unless
  persisted. Rejected.

## R8. Player

**Decision**:
- `/recordings/:recordingId` page with a `<video>` element, `hls.js` (new npm dependency) where Media
  Source Extensions are available (`Hls.isSupported()`), and native HLS otherwise (`canPlayType`).
- **Expiry**: signed URLs live 10 minutes, but recordings are longer. When a segment or playlist request
  fails with 401 or 403, the player fetches `/playback` again, reloads the source and seeks back to the
  current time (one retry per refresh; a second failure shows the error state). The native path does
  the same on the `error` event.
- No download button: `controlsList="nodownload noremoteplayback"`, `disablePictureInPicture`, and no
  context menu on the video. The spec accepts that a determined user can still capture the stream.
- The chat panel sits next to the video (below it on narrow screens) and shows the messages whose offset
  is at or before the current time, scrolling to the latest. Seeking re-filters, so it's always in time
  (SC-003: within 1 second; `timeupdate` fires about every 250 ms).

**Rationale**: hls.js is the standard MSE HLS player (about 120 KB gzipped, loaded only on the player
page through a lazy route). Chrome, Edge and Firefox need it; Safari can play natively.

## R9. Chat replay and time base

**Decision**:
- `GET /api/recordings/{id}/chat` returns the session classroom's messages, oldest first, each with
  `offsetMs = sentAt − recording.StartedAt` (negative offsets clamp to 0), capped at 10,000 messages. The
  repository gets `GetForReplayAsync(classroomId, max)`.
- **Time base**: `StartedAt` is set when the row is created, replaced by egress's `started_at` from
  `egress_started`, and finally by the first segment's `#EXT-X-PROGRAM-DATE-TIME` when the recording
  becomes Ready (the handler reads the playlist once). The playlist time is the wall-clock time of the
  first frame, so offsets match the video within a frame.

**Rationale**: SC-003 asks for 1 second. Egress's `started_at` is taken before the template page has
loaded, which can be a few seconds early; the program date time of the first segment isn't.

## R10. Access

**Decision**: list, detail, playback and chat use `CourseContentAccess.ForReadAsync(courseId)` with the
recording's course. Anyone else gets **404**, including students without an Active enrollment and other
teachers (US2 AC4, FR-005). Deleted recordings are 404 for everyone. Delete is `AdminOnly`.

**Rationale**: the same rule and the same hiding as 012 materials; no new access code.

## R11. Notification

**Decision**: when a recording becomes Ready, the webhook (or sweep) handler publishes
`RecordingAvailable` through `INotificationPublisher` to Active-enrollment students and the course's
teacher, in the same save. The payload gains `RecordingId` (nothing raises it yet, so nothing breaks), and
the frontend links the notification to `/recordings/{recordingId}`. In-app only: the 011 contract has no
email for this type.

## R12. Admin deletion

**Decision**: `DELETE /api/recordings/{id}` (AdminOnly) marks the row **Deleted** (allowed from Ready or
Failed; Recording or Processing → 409 `RecordingInProgress`) and enqueues `DeleteRecordingFilesJob`, which
calls the new `IFileStorage.DeleteByPrefixAsync(prefix)` (S3: list and batch delete; Azure: list and
delete). The row stays for audit. A failed recording may have partial files, so its prefix is deleted too.
The deletion is logged as `RecordingDeleted` with the recording, course and admin IDs.

## R13. REC indicator (004 FR-016)

**Decision**: the backend part ships here, the UI waits for the classroom frontend:
- The classroom state (`GetLiveClassroom`) gains `isRecording` (the session has a recording in
  `Recording`), and `ClassroomHub` sends `RecordingStateChanged { isRecording }` to the room when a
  recording starts or stops (best effort, through `IClassroomNotifier`).
- The REC badge itself is part of the classroom page, which doesn't exist yet (004 Gaps 12 and 14).

**Rationale**: there's no classroom UI to put it in. Shipping the state now means the classroom feature
only needs to render it.

## R14. Platform

**Decision** (Platform agent):
- `compose.yaml`: add `egress` (`livekit/egress`, pinned to a release at implementation time) with
  `cap_add: [SYS_ADMIN]` (Chrome sandbox), config from `infra/livekit/egress.yaml`, depending on
  `livekit`, `redis` and `rustfs`, and `extra_hosts: host.docker.internal:host-gateway` (to load the
  layout page from the Vite dev server). It needs about 2 CPU cores and 2–4 GB of memory per recording.
- `infra/livekit/livekit.yaml`: add `redis: {address: redis:6379}` (egress talks to the server through
  Redis) and `webhook: {api_key: devkey, urls: [http://host.docker.internal:5253/api/webhooks/livekit]}`;
  add `extra_hosts` to the `livekit` service too.
- `infra/livekit/egress.yaml`: `api_key`, `api_secret` (the local dev pair already committed for LiveKit,
  004 Gap 11), `ws_url: ws://livekit:7880`, `redis`, and
  `session_limits: {segment_output_max_duration: 4h}`.
- AppHost: `AddExternalService("egress", …)` like the other services.
- `.env.example`: `Recordings__LayoutUrl`, `Recordings__EgressStorageEndpoint`,
  `Recordings__Playback__Keys__0__Id/Secret`, `Storage__CorsOrigins__0`.
- `docs/session-recordings.md`: services, settings, resources, bucket CORS, webhook URL, and the
  production hosting of the layout page.

**To confirm against the pinned egress release** (quickstart §1 does this): the `session_limits` key
names, that `CreateRoom` with a long empty timeout keeps the room open until the teacher joins, that the
hidden recorder doesn't count as a participant for 004 presence, and that the playlist carries
`#EXT-X-PROGRAM-DATE-TIME`. If the last one doesn't hold, R9 falls back to egress's `started_at`.

## R15. Testing

**Decision**:
- **Unit**: `SessionRecording` transitions; each handler (start job with a recorder that succeeds or
  throws, stop job, webhook for each event and status, sweep, list, detail, playback, playlist with valid,
  expired and wrong-recording tokens, chat offsets, delete) with every `Error` value; validators;
  endpoints (status mapping, anonymous playlist and webhook); the playlist rewriter (segment lines
  replaced, tags kept, `#EXT-X-PROGRAM-DATE-TIME` read); the token signer; the start and complete
  handlers enqueue their jobs; `StartCourseSession` succeeds when the job would fail (SC-002).
- **Integration**: the repository on PostgreSQL; `GetStreamUrl` and `DeleteByPrefixAsync` in the shared
  storage contract tests on RustFS and Azurite; the webhook verifier against a body signed with the SDK's
  `AccessToken` (and a tampered body).
- **Frontend**: Vitest for the recordings list states, the player's chat filtering and the refresh on
  401, and the layout's tile ordering logic.
- **End to end** (quickstart): a real session with egress in compose.

Egress itself isn't started in automated tests: it needs Chrome, 2+ GB and a real room.

## R16. Logging and privacy

**Decision**: structured events `RecordingStarted`, `RecordingStartFailed`, `RecordingReady`,
`RecordingFailed` and `RecordingDeleted` with recording, session and course IDs. Signed URLs, tokens and
webhook bodies aren't logged. The consent basis is the enroll step and registration terms (spec
clarifications, 002 FR-001a); nothing new is collected.
