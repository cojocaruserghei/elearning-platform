# Data Model: Recording Transcripts (030)

Migration `AddRecordingTranscripts` adds two tables and one column. Nothing is filled in for existing rows.

## RecordingTranscript (new, Domain)

The transcript of one recording, and its place in the queue while it is being created. Table `RecordingTranscripts`.

| Property | Type | Rule |
|----------|------|------|
| `Id` | GUID | Version 7, set by the app |
| `RecordingId` | GUID | FK to `SessionRecordings`, unique, delete cascades |
| `Status` | `TranscriptStatus` (int) | See the state table |
| `RequestedLanguage` | `SpokenLanguage?` (int) | The one language the teacher chose; null: recognized per passage |
| `Revision` | int, ≥ 1 | Grows with every change of text or state (research R9) |
| `CreatedAt` | timestamptz | When the row was made |
| `QueuedAt` | timestamptz | Place in the queue (research R4) |
| `Attempts` | int, 0–3 | Failed attempts of the current creation |
| `LostJobs` | int, 0–5 | Jobs the service forgot, in the current creation (research R5) |
| `NextAttemptAt` | timestamptz, null | Not before this time, after a failed attempt |
| `SpeechJobId` | GUID, null | The running job; null while waiting |
| `SpeechJobStartedAt` | timestamptz, null | Set exactly when `SpeechJobId` is |
| `LengthMs` | int, null, > 0 | The recording's length, added up from its playlist (research R12). Set with the first job, so it is there whenever a text is |
| `TextCreatedAt` | timestamptz, null | When the current text was created; null until there is one |
| `LastProblem` | `TranscriptProblem?` (int) | How the last creation ended, if it gave no text |
| `ChangedAt`, `ChangedById` | timestamptz, GUID, null | Last save by a teacher |
| `ConfirmedAt`, `ConfirmedById` | timestamptz, GUID, null | Set exactly when Confirmed |
| `FirstConfirmedAt` | timestamptz, null | Set once, never cleared: students were notified (FR-035) |
| `ReminderHandledAt` | timestamptz, null | Set once, never cleared: reminded, or skipped for good (FR-042) |
| `Passages` | `IReadOnlyCollection<TranscriptPassage>` | Over a private list |

`ChangedById` and `ConfirmedById` are FKs to the users table, delete restricted. The row version is `xmin`, as on
`SessionRecordings`.

**Constants**: `MaxAttempts = 3`, `MaxLostJobs = 5`, `MaxPassages = 10000` (a safety limit, far above a 4-hour class).

**Indexes**: unique `RecordingId`; (`QueuedAt`) where `Status` is Creating; (`TextCreatedAt`) where `Status` is
WaitingForReview and `FirstConfirmedAt` and `ReminderHandledAt` are null.

**Check constraints**: `Status` in 1–5; `ConfirmedAt` is set exactly when Confirmed; `SpeechJobId` only when Creating,
and together with `SpeechJobStartedAt`; `TextCreatedAt` and `LengthMs` are set when WaitingForReview or
Confirmed.

**Methods** (each takes the time; none reads the clock):

| Method | Does | Throws `InvalidOperationException` when |
|--------|------|------------------------------------------|
| `Queue(recordingId, at)` (static) | New, Creating | — (`ArgumentException` for an empty ID) |
| `StartJob(jobId, lengthMs, at)` | Sets the running job and `LengthMs` | Not Creating, or a job is running |
| `ReleaseJob()` | Back to waiting; nothing counted | No job is running |
| `LoseJob(at)` | Counts a lost job; the fifth ends as Failed | No job is running |
| `FailAttempt(at)` | Counts an attempt; waits 2, then 10 minutes; the third ends as Failed | No job is running |
| `FinishWithText(passages, at)` | Replaces all passages; WaitingForReview; clears `LastProblem` | No job is running; no passages |
| `FinishWithoutSpeech(at)` | Ends as NoSpeechFound | No job is running |
| `Apply(changes, userId, at)` | Changes, removes and adds passages | Not WaitingForReview or Confirmed; Confirmed and none left |
| `Confirm(userId, at)` | Confirmed; returns whether it is the first time | Not WaitingForReview, or no passage |
| `Withdraw()` | WaitingForReview; clears `ConfirmedAt` and `ConfirmedById` | Not Confirmed |
| `CreateAgain(language, at)` | Creating, at the end of the queue; counters to 0; passages kept | Creating or Confirmed |
| `HandleReminder(at)` | Sets `ReminderHandledAt` | Already set |

"Ends as Failed" and "ends as NoSpeechFound" mean: with an earlier text (`TextCreatedAt` is set), the status is
WaitingForReview and `LastProblem` says what happened; without one, the status is Failed or NoSpeechFound (BR-004).

The handlers check these rules first and return an error; the exceptions are the backstop.

## TranscriptStatus (new enum, Domain)

`Creating = 1`, `WaitingForReview = 2`, `Confirmed = 3`, `Failed = 4`, `NoSpeechFound = 5`. Stored as int.

| From | Event | To |
|------|-------|----|
| (none) | The recording becomes Ready and `TranscriptPlanned` is true | Creating |
| Creating | The service gave a text | WaitingForReview |
| Creating | No speech | NoSpeechFound, or WaitingForReview with the earlier text |
| Creating | Third failed attempt, or fifth lost job | Failed, or WaitingForReview with the earlier text |
| Failed, NoSpeechFound, WaitingForReview | The teacher creates it again | Creating |
| WaitingForReview | The teacher confirms | Confirmed |
| Confirmed | The teacher or an Admin withdraws | WaitingForReview |
| Any | The recording is deleted | (row and passages removed) |

Students see only Confirmed (BR-002).

## TranscriptProblem (new enum, Domain)

`Failed = 1`, `NoSpeechFound = 2`.

## SpokenLanguage (new enum, Domain)

`English = 1`, `Romanian = 2`, `Russian = 3`. Written as `en`, `ro` and `ru` in the API and toward the speech service.

## TranscriptPassage (new, Domain)

Table `TranscriptPassages`. Created only by `RecordingTranscript`.

| Property | Type | Rule |
|----------|------|------|
| `Id` | GUID | Version 7, set by the app |
| `TranscriptId` | GUID | FK to `RecordingTranscripts`, delete cascades |
| `Sequence` | int, ≥ 1 | Grows; an added passage gets the highest plus 1. Unique with `TranscriptId` |
| `StartMs` | int, ≥ 0 | Time in the recording, at most `RecordingTranscript.LengthMs` |
| `EndMs` | int, null, ≥ `StartMs` | Null for a passage the teacher added |
| `Language` | `SpokenLanguage` (int) | Set when made, never changed |
| `Text` | varchar(2000) | 1 to 2,000 characters after trimming. Plain text: line breaks become spaces, control characters are removed |

**Order everywhere**: `StartMs`, then `Sequence`.

**End of an added passage** (worked out when reading): the start of the next passage that starts later, but at most 30
seconds after its own start, and at most the recording's length (FR-044).

**Language of an added passage**, when the teacher doesn't choose one: that of the passage before it, or of the one
after it if it is the first. If it is the only one, the request must name a language.

## LiveClassroom (existing, changed)

| Property | Type | Rule |
|----------|------|------|
| `TranscriptPlanned` | bool, default false | Set when the class starts, never changed (research R7) |

## Who can do what

`TranscriptAccess` (research R10) answers teacher, Admin, student or nobody. Nobody gets `NotFound`. So does everyone
when the recording has no transcript, and a student when it isn't Confirmed. After that, in this order:

| Operation | Checks |
|-----------|--------|
| Read | — |
| Save | Teacher, else `Forbidden`; not Archived, else `CourseArchived`; WaitingForReview or Confirmed, else `NotEditable`; same revision, else `ChangedSinceLoaded`; changes valid, else `InvalidChanges` or `TimeOutsideRecording`; a passage left if Confirmed, else `NoPassagesLeft` |
| Confirm | As Save, but only WaitingForReview, else `NotWaitingForReview`; a passage left, else `NoPassagesLeft` |
| Create again | Teacher, else `Forbidden`; not Archived, else `CourseArchived`; not Creating, else `AlreadyBeingCreated`; not Confirmed, else `Confirmed`; same revision, else `ChangedSinceLoaded` |
| Withdraw | Teacher or Admin, else `Forbidden`; Confirmed, else `NotConfirmed`. In any course status |

## Settings: section `Transcripts` (new)

| Setting | Default | Rule |
|---------|---------|------|
| `AutoCreate` | false | New classes get a transcript (research R19). Needs `Service:Url` |
| `MaxParallel` | 1 | 1–4. The service must allow at least as many |
| `Service:Url` | empty | Absolute http or https address |
| `Service:ApiKey` | empty | At least 32 characters; required outside Development when `Service:Url` is set. A secret |
| `Service:TimeoutSeconds` | 30 | 5–120, for one call |

And `Storage:S3:InternalServiceUrl` (new, default `ServiceUrl`): the storage address as the app's own containers see it.
The settings are checked at start, like `Recordings`.

## Notifications (existing table, new types)

| Value | `NotificationType` | Recipient | Combine key |
|-------|--------------------|-----------|-------------|
| 16 | `TranscriptReady` | The course's teacher | — |
| 17 | `TranscriptFailed` | The course's teacher | — |
| 18 | `TranscriptsWaiting` | The course's teacher | — |
| 19 | `TranscriptAvailable` | Active students | `transcript-available:{courseId}` |

Payloads are in [contracts/notifications.md](contracts/notifications.md). None contains text of a transcript.

## Jobs

| Job | When | Does |
|-----|------|------|
| `ProcessTranscriptsJob` | Every minute | Research R4, R5, R6. Saves each transcript by itself, so one failure doesn't stop the others |
| `RemindWaitingTranscriptsJob` | Daily, 07:00 UTC | Research R14. Saves per course |
| `CancelSpeechJob` (`JobId`) | When a recording is deleted while its transcript is being created | Asks the service to stop and forget the job; up to 5 attempts |
| `SendTranscriptAvailableEmailJob` (`NotificationId`, `UserId`) | When the 5-minute window closes | Checks access again, then queues the email |

## Deleting

- Deleting a recording (013) removes the transcript row in the same save, and the database removes its passages. Nothing
  of the text stays (SC-008). A running job is cancelled; a result that arrives anyway finds no row and is dropped.
- If the transcript changes in the same instant, the Admin gets the existing `ConcurrentChange` answer and can try
  again.
- Saved corrections overwrite the old text, and removed passages are deleted rows (FR-013).

## Activity records

Log events 30001 and up, with IDs only: queued, job started, text created, attempt failed, failed, no speech, job lost,
service down, service back, confirmed (who), withdrawn (who), created again (who), deleted with the recording (who),
reminder sent.
