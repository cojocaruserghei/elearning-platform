# Implementation Plan: Session Recordings

**Branch**: `013-session-recordings` (not created yet; work continues on `develop`) | **Date**: 2026-12-06 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/013-session-recordings/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Every live session is recorded automatically, and enrolled students and the course's teacher watch the
recording later with the chat replayed next to the video.

- **Recording**: starting a session enqueues a job that creates the LiveKit room and starts a room
  composite egress through a new `ISessionRecorder` (research R1). A failure is stored as a Failed
  recording and never affects the session (SC-002). Completing the session stops the egress (R2).
- **Layout**: a custom egress template page, built as a second Vite entry with `livekit-client`, shows a
  grid, the teacher's screen share full frame, or a student's screen share as the largest tile (R6).
- **Output**: HLS written by egress straight into the 012 bucket under
  `recordings/{courseId}/{sessionId}/{recordingId}/` (R5). Not counted in the course quota.
- **Status**: LiveKit's signed webhooks move the recording to Processing, Ready or Failed (R3), with a
  10-minute sweep for missed webhooks (R4). Ready notifies readers with `RecordingAvailable` (R11).
- **Playback**: the API hands out a playlist URL signed for 10 minutes, serves the playlist with each
  segment replaced by a signed storage URL, and has no download endpoint (R7). The player uses hls.js,
  refreshes expired links, and filters the chat by the video's current time (R8, R9).
- **Admin**: Admins delete recordings; the files go in a background job (R12).
- **Platform**: egress in `compose.yaml`, Redis and a webhook in `livekit.yaml` (R14).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, Hangfire (015), `Livekit.Server.Sdk.Dotnet` 1.2.7 (already has the egress client and webhook receiver), `AWSSDK.S3` and `Azure.Storage.Blobs` (012); frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next.
**New dependencies**: frontend only: `hls.js` (player, R8) and `livekit-client` (layout page, R6). No new NuGet package. Platform: the `livekit/egress` image.

**Storage**: PostgreSQL 17 for the `SessionRecordings` rows; the 012 bucket (RustFS locally, S3 or Azure Blob elsewhere) for the HLS files.

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), Testcontainers integration tests (PostgreSQL, RustFS, Azurite), NetArchTest; Vitest for the frontend; a manual end-to-end run with egress (quickstart)

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA, plus LiveKit Egress (Chrome in a container)

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**:
- **Domain**: `SessionRecording`, `RecordingStatus`.
- **Application**: `Recordings/` (interfaces, three jobs, the sweep, the webhook command, five queries and
  the delete command, the playlist rewriter), changes to `StartCourseSession`, `CompleteCourseSession`,
  `GetLiveClassroom`, `IFileStorage`, `StorageKeys`, `IClassroomMessageRepository`,
  `RecordingAvailablePayload`.
- **Infrastructure**: `LiveKit/LiveKitSessionRecorder`, `LiveKit/LiveKitWebhookVerifier`, the `role`
  token attribute, `Recordings/PlaybackTokenSigner`, the two new storage methods on both providers, bucket
  CORS, the repository, EF configuration, migration, job registrations.
- **Api**: seven endpoints (one changed response), the `RecordingStateChanged` hub event.
- **Web**: `features/recordings`, the player page, course page section and tab, the notification target,
  the layout page entry, translations.
- **Platform**: `compose.yaml`, `infra/livekit/*.yaml`, AppHost, `.env.example`, `docs/`.

**Schema change**: Yes. Migration `AddSessionRecordings`: one table with a `Restrict` FK to
`CourseSessions`. See [data-model.md](./data-model.md).

**Performance Goals**:
- SC-001: 95% Ready within 10 minutes of the classroom closing. Egress finishes uploading the last
  segments seconds after it stops; the webhook makes it Ready, and the 10-minute sweep catches misses.
- SC-003: chat within 1 second of its time: offsets from the playlist's program date time (R9) and a
  `timeupdate` filter.
- Playlist rewriting is per request and in memory: about 1,800 local signatures for a 3-hour recording.

**Constraints**:
- Signed playlist and segment URLs live at most 10 minutes; no download endpoint (FR-005).
- A recording failure never blocks or rolls back a session start (FR-001, SC-002).
- One egress uses about 2 CPU cores and 2–4 GB of memory; concurrent sessions need that per session.
- Recordings are kept until an Admin deletes them and aren't in the 012 quota (FR-006).

**Scale/Scope**: One recording per session, sessions of 1–3 hours, a handful at the same time. Chat
replay is capped at 10,000 messages per session.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**:
  - `ISessionRecorder`, `ILiveKitWebhookVerifier`, `IPlaybackTokenSigner` and the repository interface
    live in Application and use only BCL types and Application records (`LiveKitEgressEvent`).
  - The LiveKit SDK stays in `Infrastructure/LiveKit`; the token signer uses
    `System.Security.Cryptography`, not ASP.NET Data Protection, which Infrastructure may not reference
    (R7).
  - The webhook endpoint passes raw bytes to a command; no SDK type reaches Api.
- [x] **II. Domain**: `SessionRecording` is sealed with factories (`Start`, `StartFailed`) and methods for
  every transition; time is passed in; invalid transitions throw.
- [x] **III. Use cases**: one folder per use case under `Application/Recordings/UseCases/`
  (`GetCourseRecordings`, `GetRecording`, `GetRecordingPlayback`, `GetRecordingPlaylist`,
  `GetRecordingChat`, `DeleteRecording`, `HandleLiveKitWebhook`), each with its Result and Error enum.
  Jobs follow the 015 `IJob`/`IJobHandler` pattern. `TimeProvider` and `ICurrentUser` are injected.
  A recorder failure in the start job is caught and stored as Failed, which is the expected outcome the
  spec defines, not an exception path.
- [x] **IV. Endpoints**: one class per action in `Api/Endpoints/Recordings/`, DTOs in `DTO/`.
  `AuthenticatedUser` for readers, `AdminOnly` for delete. The webhook and the playlist are
  `AllowAnonymous()`, like the catalog and invitation preview, because their credential is a signature
  (the LiveKit JWT, the playback token). Every `Error` value is mapped
  ([contracts/recordings-api.md](./contracts/recordings-api.md)).
- [x] **V. Persistence**: `SessionRecordingConfiguration`, `SessionRecordingRepository` behind
  `ISessionRecordingRepository`, migration `AddSessionRecordings`.
- [x] **VI. Tests**: unit tests for the entity, every handler and error, validators, endpoints, the
  playlist rewriter and the token signer; integration tests for the repository, the new storage methods
  and the webhook verifier (R15).
- [x] **VII. Frontend**: `features/recordings/{api,hooks,components}` and `types.ts`,
  `pages/RecordingPage.tsx` behind `ProtectedRoute`, TanStack Query through `api-client`, en/ro/ru keys.
  The layout page is a separate Vite entry without the SPA, because egress loads it anonymously (R6).
- [x] **VIII. Realtime**: LiveKit changes stay in `Infrastructure/LiveKit`; the hub event goes through
  `IClassroomNotifier` and `ClassroomHub`.
- [x] **Quality gates**: `dotnet format`, build, unit, architecture and integration tests; `npm run lint`,
  `npm run test` and `npm run build`.

Complexity Tracking lists the new dependencies and the three anonymous or non-standard endpoint choices.

**Re-check after Phase 1**: still passing. The design added `GET /api/recordings/{id}` (player header),
`StorageKeyPrefix` and `DeletedAt` on the entity, and `Storage:CorsOrigins`; none changes a gate.

## Project Structure

### Documentation (this feature)

```text
specs/013-session-recordings/
├── plan.md              # This file
├── research.md          # R1–R16
├── data-model.md        # SessionRecording, settings, interface changes
├── quickstart.md        # End-to-end scenarios with egress
├── contracts/
│   ├── recordings-api.md
│   ├── livekit-webhook.md
│   └── recordings-ui.md
└── tasks.md             # /speckit-tasks (not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/SessionRecording.cs                                  # NEW
│   └── Enums/RecordingStatus.cs                                      # NEW
├── EducationPlatform.Application/
│   ├── Common/Interfaces/IFileStorage.cs                             # MODIFIED: GetStreamUrl, DeleteByPrefixAsync
│   ├── Common/Storage/StorageKeys.cs                                 # MODIFIED: RecordingPrefix
│   ├── CourseSessions/UseCases/Commands/StartCourseSession/…Handler.cs     # MODIFIED: enqueue start job
│   ├── CourseSessions/UseCases/Commands/CompleteCourseSession/…Handler.cs  # MODIFIED: enqueue stop job
│   ├── LiveClassrooms/Interfaces/IClassroomMessageRepository.cs      # MODIFIED: GetForReplayAsync
│   ├── LiveClassrooms/Interfaces/IClassroomNotifier.cs               # MODIFIED: RecordingStateChanged
│   ├── LiveClassrooms/UseCases/Queries/GetLiveClassroom/             # MODIFIED: IsRecording
│   ├── Notifications/Payloads/RecordingAvailablePayload.cs           # MODIFIED: RecordingId
│   └── Recordings/                                                   # NEW
│       ├── Interfaces/{ISessionRecordingRepository,ISessionRecorder,ILiveKitWebhookVerifier,IPlaybackTokenSigner}.cs
│       ├── Models/{RecordingStartRequest,LiveKitEgressEvent,PlaybackToken}.cs
│       ├── Services/{EgressResultApplier,PlaylistRewriter,RecordingOptions}.cs
│       ├── Jobs/{StartSessionRecording,StopSessionRecording,DeleteRecordingFiles}/
│       ├── Jobs/ReconcileRecordingsJob.cs
│       └── UseCases/
│           ├── Commands/{HandleLiveKitWebhook,DeleteRecording}/
│           └── Queries/{GetCourseRecordings,GetRecording,GetRecordingPlayback,GetRecordingPlaylist,GetRecordingChat}/
├── EducationPlatform.Infrastructure/
│   ├── LiveKit/LiveKitSessionRecorder.cs                             # NEW
│   ├── LiveKit/LiveKitWebhookVerifier.cs                             # NEW
│   ├── LiveKit/LiveKitClassroomConnectionTokenProvider.cs            # MODIFIED: role attribute
│   ├── Recordings/PlaybackTokenSigner.cs                             # NEW
│   ├── Storage/{S3FileStorage,AzureBlobFileStorage}.cs               # MODIFIED: stream URL, prefix delete
│   ├── Storage/{StorageOptions,StorageBucketInitializer}.cs          # MODIFIED: CorsOrigins
│   ├── Persistence/Configurations/SessionRecordingConfiguration.cs   # NEW
│   ├── Persistence/Repositories/SessionRecordingRepository.cs        # NEW
│   ├── Persistence/Repositories/ClassroomMessageRepository.cs        # MODIFIED
│   ├── Persistence/Migrations/<timestamp>_AddSessionRecordings.cs    # NEW
│   └── DependencyInjection.cs                                        # MODIFIED: services, jobs, options
├── EducationPlatform.Api/
│   ├── Endpoints/Recordings/                                         # NEW (folder exists, empty)
│   │   ├── GetCourseRecordingsEndpoint.cs, GetRecordingEndpoint.cs, GetRecordingPlaybackEndpoint.cs
│   │   ├── GetRecordingPlaylistEndpoint.cs, GetRecordingChatEndpoint.cs, DeleteRecordingEndpoint.cs
│   │   ├── LiveKitWebhookEndpoint.cs
│   │   └── DTO/
│   ├── Endpoints/LiveClassrooms/DTO/…                                # MODIFIED: isRecording
│   └── appsettings.Development.json                                  # MODIFIED: Recordings, Storage:CorsOrigins
├── EducationPlatform.AppHost/AppHost.cs                              # MODIFIED (Platform): egress
compose.yaml                                                          # MODIFIED (Platform): egress
infra/livekit/livekit.yaml                                            # MODIFIED (Platform): redis, webhook
infra/livekit/egress.yaml                                             # NEW (Platform)
.env.example                                                          # MODIFIED (Platform)
docs/session-recordings.md                                            # NEW (Platform)

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/Entities/SessionRecordingTests.cs
│   ├── Application/Recordings/…HandlerTests.cs, PlaylistRewriterTests.cs, EgressResultApplierTests.cs
│   ├── Application/CourseSessions/…  (start and complete enqueue the jobs)
│   ├── Infrastructure/Recordings/PlaybackTokenSignerTests.cs
│   └── Api/Endpoints/Recordings/…EndpointTests.cs
└── EducationPlatform.IntegrationTests/
    ├── Recordings/SessionRecordingRepositoryTests.cs
    ├── Recordings/LiveKitWebhookVerifierTests.cs
    └── Storage/FileStorageContractTests.cs                           # MODIFIED: stream URL, prefix delete

frontend/education-platform-web/
├── recording-layout.html                                             # NEW: second Vite entry
├── vite.config.ts                                                    # MODIFIED: build inputs
├── package.json                                                      # MODIFIED: hls.js, livekit-client
└── src/
    ├── recording-layout/{main.tsx,RecordingLayout.tsx,layout.ts,layout.test.ts}   # NEW
    ├── features/recordings/{api,hooks,components}/, types.ts                      # NEW
    ├── features/courses/components/{CourseStudentView,CourseManagementView}.tsx    # MODIFIED
    ├── features/notifications/{notification-target.ts,types.ts}                   # MODIFIED
    ├── pages/RecordingPage.tsx                                                     # NEW
    ├── App.tsx (routes)                                                            # MODIFIED
    └── i18n/locales/{en,ro,ru}/translation.json                                    # MODIFIED
```

**Structure Decision**: The standard four layers plus the SPA. `Application/Recordings/` is its own
feature folder, like `Courses/Materials` in 012. The only path outside the template is the layout page
(`recording-layout.html` and `src/recording-layout/`), a second Vite entry that egress loads without the
SPA (R6). The `Api/Endpoints/Recordings/` folder already exists and is empty.

**Agents** (AGENTS.md): Backend owns `src/` and `tests/` except the AppHost; Frontend owns
`frontend/education-platform-web/`, including the layout page; Platform owns the compose, `infra/`,
AppHost, `.env.example` and `docs/` changes. The API contract above is the hand-off.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New npm dependency `hls.js` | Chrome, Edge and Firefox can't play HLS natively | Native-only playback works in Safari alone; writing an MSE HLS player isn't reasonable |
| New npm dependency `livekit-client` | The layout page must join the room to render it (FR-002) | Built-in egress templates can't tell the teacher's screen share from a student's |
| New container `livekit/egress` | LiveKit records rooms only through Egress | No other way to record a LiveKit room server-side |
| Anonymous playlist endpoint | Native HLS players can't send a bearer token | The playback token (10 minutes, HMAC) replaces it; see R7 |
| Anonymous webhook endpoint `POST /api/webhooks/livekit` (Principle IV asks for a named policy) | LiveKit signs each call with a JWT over the body hash; it has no user token | A named policy would refuse every LiveKit call. The signature check (R3) is the credential |
| Webhook returns 500 for `ConcurrentChange`, not 409 (Principle IV) | The event must be delivered again after a lost race | Relying only on the sweep (R4) can delay Ready by 10 minutes (SC-001). T089 checks whether LiveKit retries a 409; if it does, map to 409 and drop this row |

## Open points for tasks

- The classroom REC badge waits for the classroom frontend (004 Gaps 12 and 14); 013 ships
  `isRecording` and the hub event only (R13).
- Pin the `livekit/egress` release and confirm the points listed at the end of research R14 during
  quickstart §1.
