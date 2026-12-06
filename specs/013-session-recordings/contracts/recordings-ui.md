# Contract: Recordings UI and layout page

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md) R6, R8, R11

Frontend agent, `frontend/education-platform-web`. Text goes through i18next under `recordings.*`, in
en, ro and ru.

## Feature folder `src/features/recordings/`

- `types.ts`: `RecordingStatus`, `RecordingListItem`, `RecordingDetail`, `RecordingPlayback`,
  `RecordingChat`, matching [recordings-api.md](./recordings-api.md).
- `api/recordings-api.ts`: the five reader calls through `api-client`; `deleteRecording` for Admins.
- `hooks/`: `useCourseRecordings(courseId)`, `useRecording(id)`, `useRecordingPlayback(id)` (not cached
  past `expiresAt`), `useRecordingChat(id)`, `useDeleteRecording()`.
- `components/`: `RecordingsSection`, `RecordingRow`, `RecordingPlayer`, `ReplayChat`.

## Course page

- **Student view** (`CourseStudentView`, Active enrollment only): a **Recordings** section after Materials
  and FAQ, `id="recordings"`, reachable as `?tab=recordings`.
- **Management view** (`CourseManagementView`): a **Recordings** tab after FAQ.
- Each row: session title, date, duration, status badge. Ready rows link to `/recordings/{id}`.
  Admins see Delete with a confirmation on Ready and Failed rows.

| State | Text (en) |
|-------|-----------|
| Loading | Skeleton rows |
| Empty | "No recordings yet." |
| Recording | "Recording in progress" |
| Processing | "Processing. We'll notify you when it's ready." |
| Failed | "Recording failed" (no reason shown) |
| Load error | Inline error with "Try again" |

## Player page `/recordings/:recordingId`

Lazy-loaded route inside `ProtectedRoute` (`src/pages/RecordingPage.tsx`), so `hls.js` loads only here.

- **Header**: course title (link back to the course), session title, date, duration.
- **Video**:
  - `hls.js` when `Hls.isSupported()`, otherwise the native player when it can play
    `application/vnd.apple.mpegurl`; otherwise "Your browser can't play this recording."
  - No download: `controlsList="nodownload noremoteplayback"`, `disablePictureInPicture`, context menu
    blocked on the video. No download link anywhere.
  - **Expired links**: a 401 or 403 on the playlist or a segment fetches `/playback` again, reloads the
    source and seeks back to where the viewer was. A second failure in a row shows "Playback stopped.
    Reload the page to continue."
- **Chat** (`ReplayChat`): next to the video on wide screens, below it on narrow ones. It shows the
  messages with `offsetMs ≤ currentTime × 1000`, newest at the bottom, sender and time of day. Seeking
  back hides later messages again. "No chat messages in this session." when empty.
- **Not Ready**: Recording or Processing shows the processing text and no player; Failed shows "This
  recording failed and can't be played."; 404 shows the app's not-found page.

## Notifications

`RecordingAvailable` links to `/recordings/{payload.recordingId}` (`notification-target.ts`);
`RecordingAvailablePayload` in `features/notifications/types.ts` gains `recordingId`. Old notifications
without it fall back to `/courses/{courseId}?tab=recordings`.

## Layout page `recording-layout.html` (egress template)

A second Vite entry (`build.rollupOptions.input`), not part of the SPA: no router, auth, query client or
i18n. Built to `/recording-layout.html`.

- Reads `url` and `token` from the query string (egress adds them) and connects with `livekit-client`,
  subscribing to all tracks. It publishes nothing.
- Plays every subscribed audio track (`track.attach()`, never muted), including screen-share audio. Egress
  records only what the page plays.
- Logs `START_RECORDING` to the console once connected and the first layout has rendered.
- Layout, recomputed on every track and participant change:
  1. A participant whose `role` attribute is `moderator` shares a screen → that screen fills the frame
     (camera tiles hidden).
  2. Otherwise, a student shares a screen → grid with the screen as the largest tile (double width and
     height), cameras around it.
  3. Otherwise → equal grid of cameras; participants without video show their name on a dark tile.
- The recorder itself is hidden and never drawn. Black background, names under tiles, 1280×720.
- The tile ordering is a pure function with unit tests (research R15).
