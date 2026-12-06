# Data Model: Session Recordings

**Feature**: [spec.md](./spec.md) | **Research**: [research.md](./research.md) | **Date**: 2026-12-06

## SessionRecording (NEW, Domain)

`src/EducationPlatform.Domain/Entities/SessionRecording.cs`. Sealed, private parameterless constructor,
`private set` properties, time passed in (constitution II).

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Set by the factory |
| `CourseSessionId` | `Guid` | Required; FK to `CourseSessions`, `Restrict` |
| `EgressId` | `string?` | Max 64. Null only when the start failed before LiveKit returned an ID. Unique when not null |
| `Status` | `RecordingStatus` | See transitions below |
| `StorageKeyPrefix` | `string` | Max 200. `recordings/{courseId}/{sessionId}/{recordingId}/` from `StorageKeys.RecordingPrefix` (research R5). Added to the spec's fields: deletion needs the prefix even when there's no playlist |
| `PlaylistKey` | `string?` | Max 300. Set when Ready; starts with `StorageKeyPrefix` |
| `DurationSeconds` | `int?` | ≥ 0. Set when Ready |
| `SizeBytes` | `long?` | ≥ 0. Set when Ready |
| `StartedAt` | `DateTimeOffset` | Row creation time, then corrected by `egress_started` and the playlist (research R9) |
| `EndedAt` | `DateTimeOffset?` | Set on Ready or Failed |
| `FailureReason` | `string?` | Max 500. Set on Failed; never shown to students |
| `DeletedAt` | `DateTimeOffset?` | Set on Deleted. Added to the spec's fields for audit |
| `Version` (shadow) | `uint` (`xmin`) | Concurrency token configured in EF only, as on `CourseSession`. The webhook, the stop job and the sweep can race |

### Factories and methods

| Member | From | To | Checks |
|--------|------|----|--------|
| `Start(sessionId, recordingId, prefix, egressId, startedAt)` | (new) | Recording | Non-empty IDs, egress ID and prefix |
| `StartFailed(sessionId, recordingId, prefix, reason, at)` | (new) | Failed | `EndedAt = at` |
| `CorrectStartTime(startedAt)` | Recording, Processing, Ready | same | Not later than `EndedAt` when set |
| `MarkProcessing()` | Recording | Processing | No-op when already Processing |
| `Complete(playlistKey, durationSeconds, sizeBytes, endedAt)` | Recording, Processing | Ready | Key starts with the prefix; non-negative numbers; `endedAt ≥ StartedAt` |
| `Fail(reason, endedAt)` | Recording, Processing | Failed | Reason trimmed and cut to 500 |
| `Delete(at)` | Ready, Failed | Deleted | Others throw `InvalidOperationException`; handlers check first and return `RecordingInProgress` |

`IsFinished` is true for Ready, Failed and Deleted; the webhook handler ignores events for finished
recordings (research R3).

### State transitions (spec BR-001)

```text
            start ok                stop / egress ENDING        egress COMPLETE
 (new) ───────────────► Recording ─────────────────────► Processing ──────────────► Ready ──► Deleted
   │                       │  │                              │                               ▲
   │ start failed          │  └──── egress COMPLETE ─────────┼─────────────────────► Ready    │
   └──────────► Failed ◄───┴──── egress FAILED/ABORTED ──────┘                                │
                  └──────────────────────────────────────── Admin delete ─────────────────────┘
```

`Recording → Ready` directly is allowed: the egress can end before the stop job runs (room deleted,
4-hour limit). The spec lists Recording → Processing → Ready as the usual path.

## RecordingStatus (NEW enum, Domain)

`src/EducationPlatform.Domain/Enums/RecordingStatus.cs`: `Recording = 0`, `Processing = 1`, `Ready = 2`,
`Failed = 3`, `Deleted = 4`. Stored as `int` (`HasConversion<int>()`), like the other status enums.

## Table `SessionRecordings` (migration `AddSessionRecordings`)

- Primary key `Id`.
- FK `CourseSessionId` → `CourseSessions.Id`, `OnDelete(Restrict)`.
- Unique index on `EgressId` with filter `"EgressId" IS NOT NULL`.
- Index on `(CourseSessionId, StartedAt)` for the course list (joined through `CourseSessions.CourseId`).
- Index on `Status` filtered to `Status IN (0, 1)` (Recording, Processing), for the sweep (research R4).
- Check constraint: `Status = 2` (Ready) requires `PlaylistKey`, `DurationSeconds` and `SizeBytes`.
- No existing data changes.

## Changed types

| Type | Change |
|------|--------|
| `RecordingAvailablePayload` (Application) | Gains `Guid RecordingId` (research R11). Nothing raises it before 013 |
| `StorageKeys` (Application) | `RecordingPrefix(courseId, sessionId, recordingId)` |
| `IFileStorage` (Application) | `GetStreamUrl(key, contentType, lifetime)` (inline, no attachment) and `DeleteByPrefixAsync(prefix, ct)` (research R7, R12). Both providers implement them |
| `IClassroomMessageRepository` | `GetForReplayAsync(classroomId, max, ct)`, oldest first |
| `GetLiveClassroomResult` / classroom response | `IsRecording` (research R13) |
| LiveKit join tokens | Participant attribute `role`: `moderator` or `participant` (research R6) |
| `StorageOptions` | `CorsOrigins` (string array), applied by the bucket initializer in Development |

## New Application interfaces

| Interface | Folder | Purpose |
|-----------|--------|---------|
| `ISessionRecordingRepository` | `Recordings/Interfaces` | Get by ID, by egress ID, by session; list by course (excluding Deleted); open ones for the sweep; add |
| `ISessionRecorder` | `Recordings/Interfaces` | `StartAsync(RecordingStartRequest)` → egress ID; `StopAsync(egressId)`; `GetStatusAsync(egressId)` → `LiveKitEgressEvent?` |
| `ILiveKitWebhookVerifier` | `Recordings/Interfaces` | `Verify(byte[] body, string? authorization)` → verified event or null for a bad signature |
| `IPlaybackTokenSigner` | `Recordings/Interfaces` | `Sign(recordingId, userId, expiresAt)` and `TryRead(token, out PlaybackToken)` |

`RecordingStartRequest(RecordingId, ClassroomId, StorageKeyPrefix)` and
`LiveKitEgressEvent(Kind, EgressId, Status, StartedAt?, EndedAt?, PlaylistName?, DurationNanoseconds?,
SizeBytes?, SegmentCount, Error?)` are Application records; the SDK types stay in Infrastructure.

## Settings

| Setting | Default | Notes |
|---------|---------|-------|
| `Recordings:LayoutUrl` | none | Required. The layout page as egress sees it (research R6) |
| `Recordings:EgressStorageEndpoint` | `Storage:S3:ServiceUrl` | The S3 endpoint as egress sees it, for example `http://rustfs:9000` |
| `Recordings:PlaybackLinkMinutes` | 10 | 1–10 (FR-005) |
| `Recordings:Playback:Keys` | none | Required. List of `{Id, Secret}`, the first signs; secrets at least 32 bytes. User secrets or environment, never `appsettings*.json` |
| `Storage:CorsOrigins` | empty | Frontend origins allowed to `GET` from the bucket; applied in Development only |
| `LiveKit:ApiKey`, `LiveKit:ApiSecret` | existing | Also verify webhooks |
