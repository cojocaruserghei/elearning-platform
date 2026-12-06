# Quickstart: Session Recordings

**Feature**: [spec.md](./spec.md) | **Contracts**: [contracts/](./contracts/) | **Date**: 2026-12-06

How to prove 013 works end to end. The automated tests cover the logic; these scenarios need a real
LiveKit room and egress.

## Prerequisites

1. Local services, including egress:

   ```powershell
   docker compose up -d postgres redis livekit egress rustfs mailpit
   ```

   Egress runs Chrome: give Docker at least 4 GB of memory. `docker compose logs egress` should show it
   connected to Redis and waiting for requests.
2. The migration `AddSessionRecordings` applied (the API doesn't migrate at startup):

   ```powershell
   dotnet ef database update --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api
   ```

3. `appsettings.Development.json` has a local `dev` playback key (`Recordings:Playback:Keys`), and
   `Recordings:LayoutUrl = http://host.docker.internal:5173/recording-layout.html`,
   `Recordings:EgressStorageEndpoint = http://rustfs:9000` and `Storage:CorsOrigins = [http://localhost:5173]`.
4. The API on `http://localhost:5253` (the webhook URL in `infra/livekit/livekit.yaml`) and the frontend
   dev server on `http://localhost:5173`.
5. A course with a teacher, one Active-enrollment student, one student without an enrollment, and a
   session inside its start window. Two browser profiles (teacher, student) with camera and microphone.
   The classroom UI doesn't exist yet (004 Gap 12), so join the room with LiveKit's sample app
   (`https://meet.livekit.io`, custom server `ws://localhost:7880`) using tokens from
   `POST /api/classrooms/{id}/join`. A student can publish only after the teacher calls `AllowMedia`
   on the classroom hub (004 FR-011b). Scenario 8 is quicker with `Recordings__PlaybackLinkMinutes=1`.

## Scenarios

| # | Story | Steps | Expected |
|---|-------|-------|----------|
| 1 | US1 | Start the session (`POST …/start`) | Within seconds a `SessionRecordings` row in Recording with an egress ID; `docker compose logs egress` shows the layout page loaded and `START_RECORDING`; files appear under `recordings/{courseId}/{sessionId}/{recordingId}/` in the RustFS console. Also confirm the research R14 points: `#EXT-X-PROGRAM-DATE-TIME` in the playlist, the room stays open until the teacher joins |
| 2 | US1 | Join as teacher and student, talk, then the teacher shares a screen, stops, and the student shares | Afterwards, the video shows the grid, then the teacher's screen full frame, then the grid with the student's screen as the largest tile; both voices are audible |
| 3 | US1 | Send a few chat messages, complete the session | The row goes to Processing at once, then Ready within 10 minutes (SC-001) with duration and size; the student and teacher get `RecordingAvailable` |
| 4 | US1 | `docker compose stop egress`, start another session | The session starts normally (SC-002); the row is Failed with a reason; the API log has `RecordingStartFailed` |
| 5 | US1 | `POST /api/webhooks/livekit` with a made-up body and `Authorization` | 401, no row changes |
| 6 | US2 | As the student, open the course | Recordings section lists the recording with date and duration; Ready links to the player |
| 7 | US2 | Play, seek to the middle | Video plays without a download button; the chat shows exactly the messages sent before that moment, each appearing within 1 second of its time (SC-003) |
| 8 | US2 | Keep playing past 10 minutes (or set `Recordings:PlaybackLinkMinutes = 1`) | Playback continues: the player refreshes the link once; the network tab shows a new `/playback` call |
| 9 | US2 | Open a segment URL from the network tab after it expires; open `playlist.m3u8` with an expired token | Storage refuses the expired segment; the API answers 401 |
| 10 | US2 | As the non-enrolled student and as another teacher, call `GET …/recordings`, `…/playback`, `…/chat` | 404 each |
| 11 | US2 | Withdraw the student, call `…/playback` | 404 |
| 12 | US3 | As Admin, `DELETE /api/recordings/{id}` | 204; the row is Deleted; the prefix is gone from RustFS shortly after; the list no longer shows it; `…/playback` is 404 |
| 13 | US3 | As the teacher, `DELETE /api/recordings/{id}` | 403 |
| 14 | — | Switch the UI to ro and ru | Recordings texts are translated |
| 15 | — | Check the 012 quota after recording | The course's used storage is unchanged (FR-006) |

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```
