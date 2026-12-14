# Contract: Transcripts API (030)

Backend owns these shapes. All new routes start with `/api/recordings/{recordingId:guid}/transcript` and use the policy
`AuthenticatedUser`; the handler decides who is the teacher, an Admin or a student (research R10). Without a valid token
every route answers 401. Errors are `ProblemDetails` with a stable code in `extensions.error`.

**404 `NotFound`** is the answer on every route, with the same body, for: a missing or deleted recording, anyone who
can't watch it, a recording without a transcript, and a student when the transcript isn't Confirmed. The tables below
don't repeat it.

**403 `Forbidden`** is only for people who may read the transcript but not do the action: an Admin who saves, confirms
or creates again, and a student who does anything but read a Confirmed one.

Every answer with a transcript has `Cache-Control: no-store`.

## Shapes

### Transcript

```json
{
  "recordingId": "6f0c...",
  "languages": ["ro", "en"],
  "passages": [
    { "id": "0194...", "startMs": 12400, "endMs": 18900, "language": "ro", "text": "Bună ziua, începem cu ecuațiile." }
  ],
  "review": {
    "state": "WaitingForReview",
    "version": 3,
    "requestedLanguage": null,
    "lastProblem": null,
    "textCreatedAt": "2026-12-15T10:20:00Z",
    "changedAt": "2026-12-15T11:02:00Z",
    "confirmedAt": null,
    "wasConfirmedBefore": false,
    "canEdit": true,
    "canWithdraw": false,
    "canCreateAgain": true
  }
}
```

| Field | Notes |
|-------|-------|
| `languages` | Languages of the passages, the most used first |
| `passages` | In order of time. Empty while `Creating`, also when an earlier text is kept; and when `Failed` or `NoSpeechFound` |
| `review` | **null for students.** Set for the teacher and Admins |
| `state` | `Creating`, `WaitingForReview`, `Confirmed`, `Failed`, `NoSpeechFound` |
| `lastProblem` | `Failed` or `NoSpeechFound`: the last creation gave no text and, when waiting for review, the earlier text was kept |
| `canEdit`, `canWithdraw`, `canCreateAgain` | What this person may do now, with the role, course status and state taken into account |

### Changes

```json
{
  "version": 3,
  "changed": [{ "id": "0194...", "text": "Bună ziua, începem cu ecuațiile." }],
  "removed": ["0194..."],
  "added": [{ "startMs": 65000, "text": "Deschideți la pagina zece.", "language": null }]
}
```

The three lists are optional. An `id` may be in only one of them, once. `language` is `en`, `ro`, `ru`, or null for the
neighbor's.

## 1. Read

`GET /` (student with an Active enrollment, teacher, Admin)

Response **200** with the Transcript.

## 2. Save changes

`PUT /` (teacher), body: Changes

Response **200** with the Transcript as it is now. The state doesn't change. If it is Confirmed, students see the
changes at once. Nobody is notified.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | A text is empty or over 2,000 characters after trimming; negative time; unknown language; an ID twice; over 10,000 entries |
| 400 | `InvalidChanges` | An ID isn't a passage of this transcript; a language is needed and missing; more than 10,000 passages |
| 400 | `TimeOutsideRecording` | An added passage starts after the end of the recording |
| 409 | `ChangedSinceLoaded` | `version` isn't the current one, or someone saved in the same instant |
| 409 | `NotEditable` | Creating, Failed or NoSpeechFound |
| 409 | `NoPassagesLeft` | Confirmed, and the changes would leave no passage |
| 409 | `CourseArchived` | The course is Archived |

## 3. Confirm

`POST /confirm` (teacher), body: Changes (with empty lists when nothing is unsaved)

Response **200** with the Transcript, Confirmed. The changes and the confirmation are one save. The first time, students
are notified.

| Status | `error` | When |
|--------|---------|------|
| 400 | as for saving | |
| 409 | `NotWaitingForReview` | Any other state |
| 409 | `NoPassagesLeft` | No passage would be left |
| 409 | `ChangedSinceLoaded`, `CourseArchived` | As for saving |

## 4. Withdraw

`POST /withdraw` (teacher, Admin), no body

Response **200** with the Transcript, waiting for review. Works in an Archived course. If someone saved in the same
instant, the server tries again by itself.

| Status | `error` | When |
|--------|---------|------|
| 409 | `NotConfirmed` | Not Confirmed |
| 409 | `ChangedSinceLoaded` | It still changed on the second try |

## 5. Create again, or try again

`POST /create-again` (teacher)

```json
{ "version": 3, "language": "ro" }
```

`language` null: recognized per passage. The client asks first when there is a text, because it will be replaced.

Response **200** with the Transcript, Creating.

| Status | `error` | When |
|--------|---------|------|
| 400 | (validation) | Unknown language |
| 409 | `AlreadyBeingCreated` | Creating |
| 409 | `Confirmed` | Must be withdrawn first |
| 409 | `ChangedSinceLoaded`, `CourseArchived` | As for saving |

## 6. Recordings (EXISTING, extended)

`GET /api/courses/{courseId}/recordings` and `GET /api/recordings/{recordingId}`: each recording gains

| Field | Student | Teacher, Admin |
|-------|---------|----------------|
| `hasTranscript` | true only when Confirmed | the same |
| `transcriptState` | always null | the state, or null when there is none |

The course's list also gains `transcriptsWaitingForReview`: a number for the teacher and Admins, null for students.

A student's answer is the same, byte for byte, for a recording with an unconfirmed transcript and one without any.

## 7. Delete a recording (EXISTING, extended)

`DELETE /api/recordings/{recordingId}` (Admin) also removes the transcript. Statuses don't change.

## 8. Classroom (EXISTING, extended)

`GET /api/classrooms/{id}` gains `transcriptPlanned`: true when this class will get a transcript and is still open.
Always false for a closed one (research R11).

## Frontend mapping

`src/features/transcripts/types.ts` and `api/transcripts-api.ts` mirror sections 1 to 5. `features/recordings/types.ts`
and `features/classroom/types.ts` gain the fields of 6 and 8.
