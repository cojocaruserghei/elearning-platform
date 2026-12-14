# Contract: Transcript Notifications (030)

Four new types in the existing list, count, read and live-delivery operations (011, 022). No new endpoint.

## Types

| `type` | Recipient | Opens |
|--------|-----------|-------|
| `TranscriptReady` | The course's teacher at that moment | `/recordings/{recordingId}/transcript` |
| `TranscriptFailed` | The course's teacher at that moment | `/recordings/{recordingId}/transcript` |
| `TranscriptsWaiting` | The course's teacher at that moment | One: `/recordings/{recordingId}/transcript`. Several: `/courses/{courseId}?tab=recordings` |
| `TranscriptAvailable` | Students with an Active enrollment | One: `/recordings/{latestRecordingId}?panel=transcript`. Several: `/courses/{courseId}?tab=recordings` |

`TranscriptReady` payload:

```json
{ "courseId": "...", "courseTitle": "Algebra 101", "sessionId": "...", "sessionTitle": "Algebra basics", "recordingId": "..." }
```

`TranscriptFailed`: the same, plus `"earlierTextKept": false`.

`TranscriptsWaiting`: `courseId`, `courseTitle`, `count` (≥ 1), `recordingId` (null when `count` is more than 1).

`TranscriptAvailable`: `courseId`, `courseTitle`, `count` (≥ 1), `latestRecordingId`, `latestSessionTitle`.

No payload, text or email contains anything from a transcript (FR-028).

## When

| Event | Notification |
|-------|--------------|
| The service gave a text, also when created again | `TranscriptReady`, in the same save |
| The last attempt failed, also when the earlier text was kept | `TranscriptFailed`, in the same save |
| No speech found | none |
| First confirmation | `TranscriptAvailable`, in the same save |
| Later confirmation, saving, withdrawing, deleting | none |
| Waiting for 3 days, never confirmed, not reminded yet | `TranscriptsWaiting`, once, one per course and day |
| The speech service is down | none |

**Combining** (011 FR-008): only `TranscriptAvailable`, into the student's unread notification for the same course that
is less than 5 minutes old. `count` adds up and the latest recording wins.

Deactivated people get nothing. An Admin gets these only as the course's teacher.

## Text (en; ro and ru translated, with plural forms)

| Case | In-app and toast |
|------|------------------|
| `TranscriptReady` | "The transcript of Algebra basics in Algebra 101 is ready to review" |
| `TranscriptFailed` | "The transcript of Algebra basics in Algebra 101 couldn't be created" |
| `TranscriptFailed`, earlier text kept | "A new transcript of Algebra basics in Algebra 101 couldn't be created. The earlier text was kept" |
| `TranscriptsWaiting`, 1 | "1 transcript in Algebra 101 is waiting for your review" |
| `TranscriptsWaiting`, several | "2 transcripts in Algebra 101 are waiting for your review" |
| `TranscriptAvailable`, 1 | "Transcript available in Algebra 101" |
| `TranscriptAvailable`, several | "3 new transcripts in Algebra 101" |

## Email

To people whose email notifications are on (011 FR-005), in their language, with the unsubscribe link (011 FR-006). The
subject is the in-app text, and the body adds only a link. One template per type, each in en, ro and ru, as subject,
text and HTML.

- `TranscriptReady`, `TranscriptFailed` and `TranscriptsWaiting` are queued in the same save as the notification.
- `TranscriptAvailable` is queued once, when the 5-minute window closes. The job sends nothing when the student no
  longer has an Active enrollment, or when `count` is 1 and that transcript isn't Confirmed any more.

## Frontend mapping

`src/features/notifications/`: the four names with their payload types (`types.ts`), texts (`notification-text.ts`),
targets (`notification-target.ts`) and icons (`notification-icons.ts`). When one arrives,
`NotificationsRealtimeProvider` refreshes the course's recordings and the transcript, so opening it while already on the
page shows the new state.
