# Contract: Recordings API

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md)

FastEndpoints classes in `src/EducationPlatform.Api/Endpoints/Recordings/`, DTOs in `DTO/`. JSON is
camelCase. Errors use `ProblemDetails` with `extensions.error` set to the `Error` value, as in 012.
"Readers" are Admins, the course's teacher and Active-enrollment students (research R10); everyone
else gets 404.

## `GET /api/courses/{courseId:guid}/recordings`

Policy `AuthenticatedUser`. Lists the course's recordings, newest first, without Deleted ones.

```json
{
  "recordings": [
    {
      "id": "6f0c…",
      "sessionId": "1b2a…",
      "sessionTitle": "Week 3: Acids",
      "status": "Ready",
      "startedAt": "2026-12-06T09:00:04Z",
      "endedAt": "2026-12-06T10:30:10Z",
      "durationSeconds": 5406
    }
  ]
}
```

- `status`: `Recording`, `Processing`, `Ready` or `Failed`. `endedAt` and `durationSeconds` are null
  until they're known.
- No failure reason, egress ID or storage key is returned.

| Error | Status |
|-------|--------|
| `NotFound` (course missing or caller isn't a reader) | 404 |

## `GET /api/recordings/{recordingId:guid}`

Policy `AuthenticatedUser`. The player page header. Same item shape as above, plus `courseId` and
`courseTitle`.

| Error | Status |
|-------|--------|
| `NotFound` (missing, Deleted, or not a reader) | 404 |

Not in the spec's API table; the player page needs the titles and status before it asks for playback.

## `GET /api/recordings/{recordingId:guid}/playback`

Policy `AuthenticatedUser`.

```json
{
  "playlistUrl": "http://localhost:5253/api/recordings/6f0c…/playlist.m3u8?token=…",
  "expiresAt": "2026-12-06T11:10:00Z",
  "startedAt": "2026-12-06T09:00:04.120Z"
}
```

- `expiresAt` is at most 10 minutes ahead (`Recordings:PlaybackLinkMinutes`).
- `startedAt` is the chat time base (research R9).
- `playlistUrl` is absolute, built from the request's scheme and host, and escaped with `AbsoluteUri`
  (the 012 lesson).

| Error | Status |
|-------|--------|
| `NotFound` | 404 |
| `RecordingNotReady` (Recording, Processing or Failed) | 409 |

## `GET /api/recordings/{recordingId:guid}/playlist.m3u8?token={token}`

**Anonymous.** The token from `/playback` is the credential (research R7).

- 200 with `Content-Type: application/vnd.apple.mpegurl` and `Cache-Control: no-store`. The stored
  playlist with every URI line (segments) replaced by an absolute signed storage URL valid until the
  token expires. Tags, including `#EXT-X-PROGRAM-DATE-TIME`, are kept.
- The token must be valid, unexpired and for this recording.

| Error | Status |
|-------|--------|
| `InvalidToken` (bad signature, expired, other recording) | 401, empty body |
| `NotFound` (recording not Ready any more, or playlist missing in storage) | 404 |

## `GET /api/recordings/{recordingId:guid}/chat`

Policy `AuthenticatedUser`.

```json
{
  "startedAt": "2026-12-06T09:00:04.120Z",
  "messages": [
    {
      "id": "…",
      "senderDisplayName": "Ana P.",
      "content": "Is the lab on Friday?",
      "sentAt": "2026-12-06T09:12:30Z",
      "offsetMs": 746880
    }
  ]
}
```

Oldest first, at most 10,000 messages; `offsetMs` is never negative. Content is plain text, as in 004.
Allowed for every non-Deleted status, so the chat can be read while a recording is Processing.

| Error | Status |
|-------|--------|
| `NotFound` | 404 |

## `DELETE /api/recordings/{recordingId:guid}`

Policy `AdminOnly`. Marks the recording Deleted and removes its files in the background (research R12).

| Outcome | Status |
|---------|--------|
| Deleted | 204 |
| `NotFound` (missing or already Deleted) | 404 |
| `RecordingInProgress` (Recording or Processing) | 409 |
| `ConcurrentChange` | 409 |

## Changed: classroom state

`GET /api/classrooms/{ClassroomId:guid}` (004 `GetLiveClassroomEndpoint`) gains `"isRecording": true|false`. `ClassroomHub` sends
`RecordingStateChanged` with `{ "isRecording": bool }` to the room when it changes (research R13).

## Not provided

There is **no download endpoint** for recordings (FR-005), and no endpoint for teachers to delete or stop
a recording (spec Roles & Access).
