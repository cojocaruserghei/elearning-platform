---

description: "Task list for 013 Session Recordings"
---

# Tasks: Session Recordings

**Input**: Design documents from `specs/013-session-recordings/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/recordings-api.md](./contracts/recordings-api.md),
[contracts/livekit-webhook.md](./contracts/livekit-webhook.md),
[contracts/recordings-ui.md](./contracts/recordings-ui.md), [quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new entities, handlers, validators and endpoints.
- SC-002 asks for a test by name: the session starts when the recorder throws.
- The webhook signature, the playlist rewriting and the new storage methods can only be trusted with
  tests against the real SDK and storage (research R15).

**Organization**: Tasks are grouped by user story in the spec's priority order: US1 (P1), US2 (P1),
US3 (P3). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US3)
- Short forms below: `domain/` is `src/EducationPlatform.Domain/`, `app/` is
  `src/EducationPlatform.Application/`, `infra/` is `src/EducationPlatform.Infrastructure/`, `api/` is
  `src/EducationPlatform.Api/`, `fe/` is `frontend/education-platform-web/`, `web/` is
  `frontend/education-platform-web/src/`, `unit/` is `tests/EducationPlatform.UnitTests/`, `integ/` is
  `tests/EducationPlatform.IntegrationTests/`.
- Owners (AGENTS.md): Platform for Phase 2, Backend for `src/` and `tests/`, Frontend for `fe/`.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddSessionRecordings --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
docker compose up -d postgres redis livekit egress rustfs mailpit
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the approved dependencies (plan.md Complexity Tracking).

- [X] T001 Run the build, unit, architecture and integration tests for `EducationPlatform.slnx` and
  `npm run lint`, `npm run test` and `npm run build` in `fe/`, and record the test counts as the baseline
- [X] T002 [P] Add `hls.js` and `livekit-client` to `fe/package.json` with `npm install` (research R6, R8);
  no other npm or NuGet package
- [X] T003 [P] Choose the current `livekit/egress` release and note it for T004 (research R14); check its
  config reference for the `session_limits` key names used in T005

---

## Phase 2: Platform (local services and settings)

**Purpose**: Egress runs locally and LiveKit reports egress events to the API (research R14). Platform
agent; tell Backend and Frontend when it lands.

- [X] T004 Add `egress` to `compose.yaml`: the image pinned in T003, `cap_add: [SYS_ADMIN]`, config
  `./infra/livekit/egress.yaml` mounted read-only and passed with `EGRESS_CONFIG_FILE`, `depends_on`
  `livekit`, `redis` and `rustfs`, and `extra_hosts: ["host.docker.internal:host-gateway"]`; add the same
  `extra_hosts` to `livekit`
- [X] T005 [P] Create `infra/livekit/egress.yaml` with `api_key`, `api_secret` (the dev pair already in
  `livekit.yaml`), `ws_url: ws://livekit:7880`, `redis.address: redis:6379`, `log_level: info` and a
  4-hour limit for segment output (research R5, R14)
- [X] T006 [P] Extend `infra/livekit/livekit.yaml` with `redis.address: redis:6379` and
  `webhook: { api_key: devkey, urls: [http://host.docker.internal:5253/api/webhooks/livekit] }`
- [X] T007 [P] Add `egress` as an external service in `src/EducationPlatform.AppHost/AppHost.cs`, the
  same way as `rustfs` and `clamav`
- [X] T008 [P] Add `Recordings__LayoutUrl`, `Recordings__EgressStorageEndpoint`,
  `Recordings__PlaybackLinkMinutes`, `Recordings__Playback__Keys__0__Id`,
  `Recordings__Playback__Keys__0__Secret` and `Storage__CorsOrigins__0` to `.env.example`, empty, with a
  comment pointing at `docs/session-recordings.md`
- [X] T009 [P] Write `docs/session-recordings.md`: the egress service and its memory and CPU needs, the
  webhook URL, the settings table from data-model.md "Settings", bucket CORS for HLS (required in every
  environment because hls.js fetches segments from the storage origin; Development sets it from
  `Storage:CorsOrigins`, other environments set it on the bucket), where the layout page is hosted in
  production, and the quickstart prerequisites; add a "Recordings" note on CORS to
  `docs/storage-and-scanning.md`

**Checkpoint**: `docker compose up -d livekit egress` starts both; `docker compose logs egress` shows it
connected to Redis.

---

## Phase 3: Foundational (Blocking Prerequisites)

**Purpose**: The entity, its table, the settings and the storage methods every story needs.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests

- [X] T010 [P] Entity tests for every transition in data-model.md "Factories and methods" (allowed and
  refused, data-model.md `SessionRecording.Status`), `IsFinished`, the bounds of data-model.md
  `SessionRecording.StartedAt`, `SessionRecording.EndedAt` and `SessionRecording.DeletedAt`, the empty-ID
  checks on data-model.md `SessionRecording.Id` and `SessionRecording.CourseSessionId`, and the field
  rules of data-model.md `SessionRecording.EgressId`, `SessionRecording.StorageKeyPrefix`, `SessionRecording.PlaylistKey`
  (must start with the prefix), `SessionRecording.DurationSeconds`, `SessionRecording.SizeBytes` and
  `SessionRecording.FailureReason` (trimmed and cut, not refused) in
  `unit/Domain/Entities/SessionRecordingTests.cs`
- [X] T011 [P] `StorageKeys.RecordingPrefix` tests (format, trailing slash, no user input) in
  `unit/Application/Common/Storage/StorageKeysTests.cs`
- [X] T012 [P] Options validator tests for data-model.md "Settings": `Recordings:LayoutUrl` required and
  absolute, `Recordings:PlaybackLinkMinutes` 1–10, `Recordings:Playback:Keys` at least one with a unique
  `Id` and a secret of at least 32 bytes, `Recordings:EgressStorageEndpoint` optional and absolute, in
  `unit/Infrastructure/Recordings/RecordingOptionsValidatorTests.cs`
- [X] T013 [P] Extend the shared storage contract tests (run on RustFS and Azurite) with
  `GetStreamUrl` (fetches the bytes inline with the given content type, no attachment disposition,
  refused after expiry) and `DeleteByPrefixAsync` (removes every object under the prefix and nothing
  outside it; an empty prefix is refused) in `integ/Storage/FileStorageContractTests.cs`
- [X] T014 [P] Repository tests on PostgreSQL: add and read back, the filtered unique index on
  data-model.md `SessionRecording.EgressId`, `GetByEgressIdAsync`, `ListByCourseAsync` (newest first,
  without Deleted), `GetOpenAsync` for the sweep, the Ready check constraint, and a concurrency conflict on
  `Version`, in `integ/Recordings/SessionRecordingRepositoryTests.cs`

### Implementation

- [X] T015 [P] Add `RecordingStatus` (`Recording = 0`, `Processing = 1`, `Ready = 2`, `Failed = 3`,
  `Deleted = 4`) in `domain/Enums/RecordingStatus.cs` (data-model.md "RecordingStatus")
- [X] T016 Add the `SessionRecording` entity in `domain/Entities/SessionRecording.cs` with the fields of
  data-model.md "SessionRecording": `SessionRecording.Id`, `SessionRecording.CourseSessionId`,
  `SessionRecording.EgressId`, `SessionRecording.Status`, `SessionRecording.StorageKeyPrefix`,
  `SessionRecording.PlaylistKey`, `SessionRecording.DurationSeconds`, `SessionRecording.SizeBytes`,
  `SessionRecording.StartedAt`, `SessionRecording.EndedAt`, `SessionRecording.FailureReason` and
  `SessionRecording.DeletedAt`; the factories `Start` and `StartFailed`; and the methods
  `CorrectStartTime`, `MarkProcessing`, `Complete`, `Fail` and `Delete` of data-model.md "Factories and
  methods". `SessionRecording.Version` is EF-only (T021), not a property (depends on T015)
- [X] T017 [P] Add `StorageKeys.RecordingPrefix(courseId, sessionId, recordingId)` returning
  `recordings/{courseId}/{sessionId}/{recordingId}/` in `app/Common/Storage/StorageKeys.cs`
- [X] T018 [P] Add `GetStreamUrl(key, contentType, lifetime)` and `DeleteByPrefixAsync(prefix, ct)` to
  `app/Common/Interfaces/IFileStorage.cs`, and update its comment
- [X] T019 Implement both methods in `infra/Storage/S3FileStorage.cs` (presigned GET with only a
  content-type override; `ListObjectsV2` pages plus `DeleteObjects` batches) and
  `infra/Storage/AzureBlobFileStorage.cs` (SAS with `ContentType`; list by prefix and delete) (depends on
  T018)
- [X] T020 [P] Declare `ISessionRecordingRepository` (`AddAsync`, `GetByIdAsync`, `GetByEgressIdAsync`,
  `GetBySessionIdAsync`, `ListByCourseAsync`, `GetOpenAsync`) in
  `app/Recordings/Interfaces/ISessionRecordingRepository.cs`, with read models that include the course ID
  and session title for the list
- [X] T021 Add `SessionRecordingConfiguration` with the lengths of data-model.md
  `SessionRecording.EgressId`, `SessionRecording.StorageKeyPrefix`, `SessionRecording.PlaylistKey` and
  `SessionRecording.FailureReason`, data-model.md `SessionRecording.Status` as `int`, the shadow
  data-model.md `SessionRecording.Version` row version, the `Restrict` FK on data-model.md
  `SessionRecording.CourseSessionId`,
  and every index and the check constraint of data-model.md "Table `SessionRecordings`", in
  `infra/Persistence/Configurations/SessionRecordingConfiguration.cs`; add the `DbSet` to
  `infra/Persistence/EducationPlatformDbContext.cs` (depends on T016)
- [X] T022 Implement `SessionRecordingRepository` in
  `infra/Persistence/Repositories/SessionRecordingRepository.cs` (depends on T020, T021)
- [X] T023 Create the migration `AddSessionRecordings` in `infra/Persistence/Migrations/` and review the SQL
  (one table, one FK, three indexes, one check constraint) (depends on T021)
- [X] T024 [P] Add `RecordingOptions` in `app/Recordings/Services/RecordingOptions.cs` with data-model.md
  "Settings" `Recordings:LayoutUrl`, `Recordings:EgressStorageEndpoint`, `Recordings:PlaybackLinkMinutes`
  and `Recordings:Playback:Keys`, and its validator in `infra/Recordings/RecordingOptionsValidator.cs`
- [X] T025 Register the repository and options (validated on start) in `infra/DependencyInjection.cs`,
  and add `Recordings:LayoutUrl` (`http://host.docker.internal:5173/recording-layout.html`) and
  `Recordings:EgressStorageEndpoint` (`http://rustfs:9000`) to `api/appsettings.Development.json`; the
  playback keys come from user secrets (depends on T022, T024)

**Checkpoint**: build, unit, architecture tests and T013–T014 pass.

---

## Phase 4: User Story 1 - Record every session (Priority: P1) 🎯 MVP

**Goal**: Every started session is recorded with the custom layout, and its recording ends Ready or
Failed without ever affecting the session.

**Independent Test**: quickstart scenarios 1–5: start a session, talk, complete it; the row goes
Recording → Processing → Ready and HLS files are in RustFS. With egress stopped, the session still starts
and the row is Failed.

### Tests for User Story 1

- [X] T026 [P] [US1] `StartCourseSession` handler tests: a successful start enqueues
  `StartSessionRecordingJob` once; a failed save or any error enqueues nothing; the start succeeds even
  when the recorder would throw (SC-002, by not calling it) in
  `unit/Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs`
- [X] T027 [P] [US1] `CompleteCourseSession` handler tests: completion enqueues `StopSessionRecordingJob`
  next to `DeleteClassroomRoomJob` in
  `unit/Application/CourseSessions/CompleteCourseSessionCommandHandlerTests.cs`
- [X] T028 [P] [US1] Start job tests: success stores a Recording row with the egress ID and prefix;
  a throwing recorder stores a Failed row (data-model.md `SessionRecording.FailureReason`) and logs
  `RecordingStartFailed` without rethrowing; an existing non-Deleted recording makes it a no-op; a session
  that is no longer Live does nothing; the session completes while the egress is starting, so the egress is
  stopped and the row stored as Processing; `RecordingStateChanged` sent on success, in
  `unit/Application/Recordings/StartSessionRecordingJobHandlerTests.cs`
- [X] T029 [P] [US1] Stop job tests: stops the Recording row's egress and marks Processing; an egress
  LiveKit no longer knows leaves the row as it is; no row is a no-op, in
  `unit/Application/Recordings/StopSessionRecordingJobHandlerTests.cs`
- [X] T030 [P] [US1] `EgressResultApplier` tests for every row of contracts/livekit-webhook.md: started,
  ending, complete, limit reached with and without segments, failed, aborted, finished recordings
  ignored, duration rounded from nanoseconds, `PlaylistKey` from the playlist name (data-model.md
  `SessionRecording.PlaylistKey`), start time from `#EXT-X-PROGRAM-DATE-TIME` with the egress time as
  fallback, in `unit/Application/Recordings/EgressResultApplierTests.cs`
- [X] T031 [P] [US1] Webhook command handler tests: `InvalidSignature` for a null verification; non-egress
  events and unknown egress IDs succeed without changes; a concurrency conflict returns `ConcurrentChange`,
  in `unit/Application/Recordings/HandleLiveKitWebhookCommandHandlerTests.cs`
- [X] T032 [P] [US1] Webhook endpoint tests: anonymous, reads the raw body and `Authorization`, 401 for
  `InvalidSignature`, 500 for `ConcurrentChange`, 200 otherwise, in
  `unit/Api/Endpoints/Recordings/LiveKitWebhookEndpointTests.cs`
- [X] T033 [P] [US1] Sweep tests: only open recordings past the rules of research R4 are checked; ended
  egresses are applied; unknown egresses and 24-hour-old Processing rows become Failed, in
  `unit/Application/Recordings/ReconcileRecordingsJobTests.cs`
- [X] T034 [P] [US1] Verifier integration test: a body signed with the SDK's `AccessToken` and the
  `sha256` claim verifies and parses to `LiveKitEgressEvent`; a tampered body, a wrong secret and a missing
  header return null, in `integ/Recordings/LiveKitWebhookVerifierTests.cs`
- [X] T035 [P] [US1] Token tests: join tokens carry the `role` attribute (`moderator` for moderators,
  `participant` otherwise) in `unit/Infrastructure/LiveKit/LiveKitClassroomConnectionTokenProviderTests.cs`
- [X] T036 [P] [US1] Classroom state tests: `GetLiveClassroom` returns `IsRecording` true only while the
  session has a Recording row, in `unit/Application/LiveClassrooms/ClassroomQueryHandlerTests.cs`
- [X] T037 [P] [US1] Layout tests for the three cases in contracts/recordings-ui.md "Layout page" (moderator
  share full frame, student share as the largest tile, plain grid), the recorder never drawn, and every audio track attached and not muted, in
  `web/recording-layout/layout.test.ts`

### Implementation for User Story 1

- [X] T038 [P] [US1] Add `RecordingStartRequest`, `LiveKitEgressEvent` and `EgressKind` in
  `app/Recordings/Models/` and declare `ISessionRecorder` and `ILiveKitWebhookVerifier` in
  `app/Recordings/Interfaces/` (data-model.md "New Application interfaces")
- [X] T039 [US1] Implement `LiveKitSessionRecorder` in `infra/LiveKit/LiveKitSessionRecorder.cs`:
  `CreateRoom` (idempotent, 2-hour empty timeout), `StartRoomCompositeEgress` with `CustomBaseUrl` =
  `Recordings:LayoutUrl`, preset `H264_720P_30`, one `SegmentedFileOutput` (6-second segments,
  `playlist.m3u8`, prefix from the request) and an `S3Upload` or `AzureBlobUpload` built from
  `StorageOptions` and `Recordings:EgressStorageEndpoint`; `StopEgress`; `ListEgress` by ID for
  `GetStatusAsync` (research R1, R5) (depends on T038)
- [X] T040 [P] [US1] Implement `LiveKitWebhookVerifier` with `WebhookReceiver.Receive(byte[], …)` and
  `LiveKit:ApiKey`/`ApiSecret`, mapping `EgressInfo` to `LiveKitEgressEvent` and returning null for any
  verification failure, in `infra/LiveKit/LiveKitWebhookVerifier.cs` (depends on T038)
- [X] T041 [P] [US1] Add the `role` participant attribute in
  `infra/LiveKit/LiveKitClassroomConnectionTokenProvider.cs` (research R6)
- [X] T042 [US1] Add `StartSessionRecordingJob` and its handler (research R1, including the
  completed-while-starting case) in
  `app/Recordings/Jobs/StartSessionRecording/` (depends on T016, T020, T038)
- [X] T043 [US1] Add `StopSessionRecordingJob` and its handler (research R2) in
  `app/Recordings/Jobs/StopSessionRecording/` (depends on T042)
- [X] T044 [US1] Enqueue `StartSessionRecordingJob` before the save in
  `app/CourseSessions/UseCases/Commands/StartCourseSession/StartCourseSessionCommandHandler.cs`, and
  `StopSessionRecordingJob` in
  `app/CourseSessions/UseCases/Commands/CompleteCourseSession/CompleteCourseSessionCommandHandler.cs`
  (depends on T042, T043)
- [X] T045 [US1] Add `EgressResultApplier` (shared by the webhook and the sweep; reads the playlist once
  through `IFileStorage.OpenReadAsync` for the program date time) in
  `app/Recordings/Services/EgressResultApplier.cs` (depends on T016, T038)
- [X] T046 [US1] Add the `HandleLiveKitWebhook` use case (Command with `Body` and `Authorization`, Error
  `InvalidSignature` and `ConcurrentChange`, Result, Handler) in
  `app/Recordings/UseCases/Commands/HandleLiveKitWebhook/` (depends on T045)
- [X] T047 [US1] Add `LiveKitWebhookEndpoint` (`POST /api/webhooks/livekit`, `AllowAnonymous()`, raw body,
  no request DTO) per contracts/livekit-webhook.md in `api/Endpoints/Recordings/LiveKitWebhookEndpoint.cs`
  (depends on T046)
- [X] T048 [US1] Add `ReconcileRecordingsJob` (`IRecurringJob`, every 10 minutes, research R4) in
  `app/Recordings/Jobs/ReconcileRecordingsJob.cs` (depends on T045)
- [X] T049 [US1] Add `RecordingStateChanged` to `app/LiveClassrooms/Interfaces/IClassroomNotifier.cs` and
  its SignalR implementation, call it best effort from the start job and the applier, and add
  `IsRecording` to `app/LiveClassrooms/UseCases/Queries/GetLiveClassroom/` and the classroom response DTO
  in `api/Endpoints/LiveClassrooms/DTO/` (research R13) (depends on T042, T045)
- [X] T050 [US1] Register the recorder, the verifier, the applier, the three jobs and the recurring job in
  `infra/DependencyInjection.cs` (depends on T039–T048)
- [X] T051 [P] [US1] Add the pure layout function in `web/recording-layout/layout.ts` (contracts/recordings-ui.md
  "Layout page")
- [X] T052 [US1] Add the layout page: `fe/recording-layout.html`, `web/recording-layout/main.tsx` and
  `web/recording-layout/RecordingLayout.tsx` (connects with `url` and `token`, renders T051's layout and
  plays every audio track, logs `START_RECORDING` after the first render), add the second entry to
  `build.rollupOptions.input` in `fe/vite.config.ts`, and allow egress's host in the dev server with
  `server.allowedHosts: ['host.docker.internal']` in the same file (depends on T002, T051)
- [X] T053 [US1] Log `RecordingStarted`, `RecordingStartFailed`, `RecordingReady` and `RecordingFailed`
  with the recording, session and course IDs only (research R16) in the start job and the applier

**Checkpoint**: quickstart scenarios 1–5 pass with egress running; T026–T037 green.

---

## Phase 5: User Story 2 - Watch a recording (Priority: P1)

**Goal**: Readers list recordings, watch Ready ones with signed, expiring links and no download, see the
chat in time with the video, and get `RecordingAvailable`.

**Independent Test**: quickstart scenarios 6–11 and 14: as an Active-enrollment student, open a Ready
recording, seek to the middle and see the chat from that moment; others get 404.

### Tests for User Story 2

- [X] T054 [P] [US2] Token signer tests: round trip, expiry, tampering, wrong recording, key rotation (the
  first key signs, all keys verify) in `unit/Infrastructure/Recordings/PlaybackTokenSignerTests.cs`
- [X] T055 [P] [US2] `PlaylistRewriter` tests: every URI line replaced with the signed URL for
  prefix + name, tags kept in order, absolute URIs refused, `#EXT-X-PROGRAM-DATE-TIME` of the first
  segment returned, in `unit/Application/Recordings/PlaylistRewriterTests.cs`
- [X] T056 [P] [US2] Query handler tests with every Error value: `GetCourseRecordings` (readers only,
  Deleted hidden), `GetRecording`, `GetRecordingPlayback` (`RecordingNotReady` for Recording, Processing and
  Failed; expiry at most `Recordings:PlaybackLinkMinutes`), `GetRecordingPlaylist` (`InvalidToken`,
  `NotFound` when no longer Ready or the playlist is missing), `GetRecordingChat` (offsets clamped at 0,
  10,000 cap, allowed while Processing), in `unit/Application/Recordings/`
- [X] T057 [P] [US2] Endpoint tests for the five reader endpoints per contracts/recordings-api.md
  (policies, anonymous playlist, `application/vnd.apple.mpegurl` with `no-store`, absolute escaped
  `playlistUrl`, every Error mapped) in `unit/Api/Endpoints/Recordings/`
- [X] T058 [P] [US2] Notification tests: a recording becoming Ready publishes `RecordingAvailable` with
  `RecordingId` to Active-enrollment students and the course's teacher, once, in
  `unit/Application/Recordings/EgressResultApplierTests.cs`
- [X] T059 [P] [US2] Repository test for `GetForReplayAsync` (oldest first, capped) in
  `integ/LiveClassrooms/ClassroomMessageRepositoryTests.cs`
- [X] T060 [P] [US2] Frontend tests: `ReplayChat` filtering and re-filtering on seek, the player's single
  refresh on 401 and the error after a second failure, the recordings section's states, and the
  notification target with and without `recordingId`, in `web/features/recordings/components/*.test.tsx`
  and `web/features/notifications/notification-target.test.ts`

### Implementation for User Story 2

- [X] T061 [P] [US2] Declare `IPlaybackTokenSigner` and `PlaybackToken` in `app/Recordings/Interfaces/` and
  `app/Recordings/Models/`, and implement `PlaybackTokenSigner` (HMAC-SHA256 with
  `Recordings:Playback:Keys`, the same scheme as `UnsubscribeTokenSigner`) in
  `infra/Recordings/PlaybackTokenSigner.cs` (research R7)
- [X] T062 [P] [US2] Add `PlaylistRewriter` in `app/Recordings/Services/PlaylistRewriter.cs`
- [X] T063 [P] [US2] Add `GetForReplayAsync(classroomId, max, ct)` to
  `app/LiveClassrooms/Interfaces/IClassroomMessageRepository.cs` and
  `infra/Persistence/Repositories/ClassroomMessageRepository.cs`
- [X] T064 [US2] Add the queries `GetCourseRecordings`, `GetRecording` and `GetRecordingChat` (Query,
  Result, Error, Handler, validator for empty IDs) using `CourseContentAccess.ForReadAsync` in
  `app/Recordings/UseCases/Queries/` (depends on T020, T063)
- [X] T065 [US2] Add the queries `GetRecordingPlayback` and `GetRecordingPlaylist` in
  `app/Recordings/UseCases/Queries/` (depends on T061, T062, T019)
- [X] T066 [P] [US2] Add the response DTOs of contracts/recordings-api.md in `api/Endpoints/Recordings/DTO/`
- [X] T067 [US2] Add `GetCourseRecordingsEndpoint`, `GetRecordingEndpoint`, `GetRecordingPlaybackEndpoint`,
  `GetRecordingPlaylistEndpoint` (anonymous, builds no URL from user input) and `GetRecordingChatEndpoint`
  in `api/Endpoints/Recordings/` (depends on T064–T066)
- [X] T068 [US2] Add `RecordingId` to `app/Notifications/Payloads/RecordingAvailablePayload.cs` and publish
  it from `EgressResultApplier` on Ready (research R11) (depends on T045)
- [X] T069 [US2] Add `Storage:CorsOrigins` to `infra/Storage/StorageOptions.cs`, apply a GET rule for those
  origins in `infra/Storage/StorageBucketInitializer.cs` (S3 `PutCORSConfiguration`, Azure blob service
  CORS) when it creates the bucket, in Development only (data-model.md `Storage:CorsOrigins`), and set `["http://localhost:5173"]` in
  `api/appsettings.Development.json`
- [X] T070 [US2] Register the signer and the rewriter in `infra/DependencyInjection.cs` (depends on T061,
  T062)
- [X] T071 [P] [US2] Add `types.ts` and `api/recordings-api.ts` in `web/features/recordings/` per
  contracts/recordings-api.md
- [X] T072 [US2] Add the hooks `useCourseRecordings`, `useRecording`, `useRecordingPlayback` (not cached
  past `expiresAt`) and `useRecordingChat` with a query-key factory in `web/features/recordings/hooks/`
  (depends on T071)
- [X] T073 [US2] Add `RecordingsSection` and `RecordingRow` in `web/features/recordings/components/`, and
  show them in `web/features/courses/components/CourseStudentView.tsx` (`id="recordings"`,
  `?tab=recordings`) and as a tab after FAQ in `web/features/courses/components/CourseManagementView.tsx`
  (depends on T072)
- [X] T074 [US2] Add `RecordingPlayer` (hls.js or native, no download controls, one refresh on 401 or
  403) and `ReplayChat` in `web/features/recordings/components/` (depends on T002, T072)
- [X] T075 [US2] Add `web/pages/RecordingPage.tsx` with the states of contracts/recordings-ui.md and a lazy
  `/recordings/:recordingId` route inside `ProtectedRoute` in `web/App.tsx` (depends on T073, T074)
- [X] T076 [US2] Link `RecordingAvailable` to `/recordings/{recordingId}` (fallback `?tab=recordings`) in
  `web/features/notifications/notification-target.ts` and add `recordingId` to
  `web/features/notifications/types.ts`
- [X] T077 [US2] Add the `recordings.*` keys and `courses.manage.tabs.recordings` to
  `web/i18n/locales/{en,ro,ru}/translation.json`

**Checkpoint**: quickstart scenarios 6–11 and 14 pass; T054–T060 green.

---

## Phase 6: User Story 3 - Admin removal (Priority: P3)

**Goal**: An Admin deletes a recording; its files leave storage and the row stays as Deleted.

**Independent Test**: quickstart scenarios 12–13.

### Tests for User Story 3

- [X] T078 [P] [US3] `DeleteRecording` handler tests: Ready and Failed become Deleted (data-model.md
  `SessionRecording.DeletedAt` set) and enqueue `DeleteRecordingFilesJob`; `NotFound` for missing or
  Deleted; `RecordingInProgress` for Recording and Processing; `ConcurrentChange`, in
  `unit/Application/Recordings/DeleteRecordingCommandHandlerTests.cs`
- [X] T079 [P] [US3] Files job tests: deletes by the recording's data-model.md
  `SessionRecording.StorageKeyPrefix`; a re-run is safe, in
  `unit/Application/Recordings/DeleteRecordingFilesJobHandlerTests.cs`
- [X] T080 [P] [US3] Endpoint tests: `AdminOnly`, 204, 404, 409 for both errors, in
  `unit/Api/Endpoints/Recordings/DeleteRecordingEndpointTests.cs`

### Implementation for User Story 3

- [X] T081 [US3] Add the `DeleteRecording` use case (Command, Validator, Result, Error, Handler; logs
  `RecordingDeleted`) in `app/Recordings/UseCases/Commands/DeleteRecording/`
- [X] T082 [P] [US3] Add `DeleteRecordingFilesJob` and its handler in
  `app/Recordings/Jobs/DeleteRecordingFiles/` and register it in `infra/DependencyInjection.cs`
- [X] T083 [US3] Add `DeleteRecordingEndpoint` (`DELETE /api/recordings/{recordingId:guid}`) in
  `api/Endpoints/Recordings/DeleteRecordingEndpoint.cs` (depends on T081)
- [X] T084 [US3] Add `useDeleteRecording` in `web/features/recordings/hooks/` and an Admin-only Delete with
  confirmation on Ready and Failed rows in `web/features/recordings/components/RecordingRow.tsx`, with
  keys in `web/i18n/locales/{en,ro,ru}/translation.json`

**Checkpoint**: quickstart scenarios 12–13 pass.

---

## Phase 7: Polish & Quality Gates

**Purpose**: Every gate in the constitution, the end-to-end run, and the docs.

- [X] T085 `dotnet format EducationPlatform.slnx --verify-no-changes`
- [X] T086 `dotnet build EducationPlatform.slnx` with no warnings, and the unit, architecture and
  integration tests
- [X] T087 [P] `npm run lint`, `npm run test` and `npm run build` in `fe/`; check the build output has
  `recording-layout.html` and that `hls.js` is only in the player's chunk
- [X] T088 [P] Check the `recordings.*` keys exist in en, ro and ru
- [X] T089 Run quickstart.md scenarios 1–15 with egress, and confirm the open points at the end of
  research R14 (correct research and data-model.md if one doesn't hold); also check whether LiveKit
  retries a webhook answered with 409, and if it does, map `ConcurrentChange` to 409 and drop that row of
  plan.md Complexity Tracking
- [X] T090 [P] Update 004 Gap 14 in `specs/004-live-classrooms/spec.md`: the backend part (`isRecording`,
  `RecordingStateChanged`) shipped in 013; the badge waits for the classroom UI
- [X] T091 Add `## Implementation Notes` to `specs/013-session-recordings/spec.md`: deviations, the egress
  release, verification results and test counts

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none.
- **Platform (Phase 2)**: T004 needs T003. Can run alongside Phase 3. US1's end-to-end checkpoint needs it.
- **Foundational (Phase 3)**: needs Setup. Blocks every story.
- **US1 (Phase 4)**: needs Foundational.
- **US2 (Phase 5)**: needs Foundational. Its backend reads the rows US1 creates, but can be built and
  unit-tested on its own; T068 extends US1's `EgressResultApplier` (T045). Watching a real recording needs
  US1.
- **US3 (Phase 6)**: needs Foundational; its UI extends `RecordingRow` from US2 (T073).
- **Polish (Phase 7)**: after the stories you ship.

### Story completion order

US1 → US2 (the MVP: record and watch), then US3.

### Within each story

- Tests first, failing before the code.
- Domain → Application (models, jobs, command/query, handler) → Infrastructure → Api endpoint → Frontend.
- `infra/DependencyInjection.cs`, `EgressResultApplier.cs`, `RecordingRow.tsx` and the translation files
  are touched by several stories: change them one story at a time.

---

## Parallel Examples

### Foundational

```text
T010, T011, T012 (unit tests)  |  T013, T014 (integration tests)
T015, T017, T018, T020, T024 (enum, keys, interfaces, options)
```

### User Story 1

```text
T026–T037 (tests, all different files)
T038 then T039, T040, T041 (Infrastructure LiveKit files) alongside T051 (frontend layout function)
```

### User Story 2

```text
T054–T060 (tests)
T061, T062, T063, T066, T071 (backend and frontend files with no shared edits)
```

### Platform alongside Foundational

```text
T005, T006, T007, T008, T009 (Platform)  |  T010–T025 (Backend)
```

---

## Implementation Strategy

### MVP first

1. Phase 1 Setup and Phase 2 Platform.
2. Phase 3 Foundational.
3. Phase 4 US1, then Phase 5 US2.
4. **Stop and validate**: quickstart scenarios 1–11.

### Incremental delivery

1. US1: every session is recorded (validate in RustFS and the rows).
2. US2: readers watch with the chat.
3. US3: Admins delete.

### Agent hand-off (AGENTS.md)

- Platform delivers Phase 2 and tells the others about the egress service and the new settings.
- Backend owns contracts/recordings-api.md and contracts/livekit-webhook.md; Frontend starts US2's UI once
  T066–T067 exist, and the layout page (T051–T052) any time after T002.

---

## Notes

- [P] tasks touch different files and depend on no unfinished task.
- Never log signed URLs, playback tokens, webhook bodies or JWTs.
- Checklists in `checklists/` are reviewer-owned; don't change their markers.
- Commit only when asked.
