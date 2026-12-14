# Quickstart: Recording Transcripts (030)

How to check the feature end to end. Contracts: [transcripts-api.md](contracts/transcripts-api.md),
[transcripts-ui.md](contracts/transcripts-ui.md), [speech-service.md](contracts/speech-service.md),
[notifications.md](contracts/notifications.md).

## Prerequisites

- What recordings need (see [docs/session-recordings.md](../../docs/session-recordings.md)), Mailpit, the API and the
  web app running, and the migration `AddRecordingTranscripts` applied.
- The speech model downloaded once, as `docs/transcripts.md` (written with this feature) says. It is 1 to 3 GB.
- The speech service:

```powershell
docker compose --profile speech up -d speech
```

- `Transcripts:AutoCreate` is true, `Transcripts:Service:Url` is `http://localhost:9200`, and
  `Storage:S3:InternalServiceUrl` is `http://rustfs:9000`.
- People: Teacher T with a Published course, Teacher T2, Admin A, Students S1 and S2 enrolled, and Student S3 not
  enrolled. Use separate browsers or profiles.
- Test recordings from the spike (research R2), played into the microphone of a test class. Never real classes.

## Automated checks

From the repository root:

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
```

```powershell
dotnet build EducationPlatform.slnx
```

```powershell
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

```powershell
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`. From `infra/speech`: the service's
own tests.

## Scenarios

### S0. The spike (SC-002, SC-003, SC-013)

Run the measuring command on the test recordings for each model. Expected: a table per language with right words, right
languages, start times, and time divided by length. The numbers of research R2 are met, and the results are in
`docs/transcripts.md`. If not, stop and decide again.

### S1. A transcript is created (US1, SC-001)

1. T starts a class, S1 joins. Expected: both see the notice before Enter and again in the room, without extra clicks.
   The REC badge's explanation mentions the transcript. "Retry" or "Use this tab" shows the notice again.
2. Say "MARKER-T this is the first lesson" in English, then at least 10 seconds in Romanian and in Russian. Finish the
   class.
3. When the recording is Ready, T sees "Creating transcript" and can watch it. S1 is told about the recording only.
4. Within its length plus 15 minutes: T is notified, and it opens the review page with each passage in its own language,
   near the time it was said.
5. Set `AutoCreate` to false, start another class. Expected: no notice about a transcript, the old REC text, no
   transcript later. A class that was already live keeps its notice and gets its transcript.

### S2. Review and confirm (US2, SC-004)

1. Correct one passage, remove another, add one at 0:30, save, leave and come back. Expected: all three changes are
   there.
2. Change a passage and click a link, then Back, then close the tab. Expected: a warning each time.
3. Open the page in two windows and save in both. Expected: the second is refused with "Load the latest" and keeps its
   text.
4. Remove every passage. Expected: Confirm is off and says why.
5. Confirm with an unsaved change. Expected: the dialog, then Confirmed, with the change included.

### S3. Students read it (US3, SC-006, SC-011)

1. Before the confirmation, S1 opens the list and the recording. Expected: no Transcript tab, no mark, no subtitles
   button. Compare S1's answers from the API with those for a recording without a transcript: the same fields and
   values.
2. After it: S1 is notified within 5 seconds and gets one email after 5 minutes. The panel shows the corrected text.
3. Choose a passage. Expected: the video plays from it within 2 seconds, and the marked passage follows the video.
4. Turn on subtitles, also in full screen and with the keyboard alone. Expected: at most two lines, the same words.
   Reload: still on. In another browser: off.
5. Confirm transcripts of two classes within 5 minutes. Expected: one notification, "2 new transcripts in ...".

### S4. After confirming (US4, SC-007)

1. T corrects a passage. Expected: the button says that students will see it; S1 sees it after a reload, also in the
   subtitles; no notification.
2. A withdraws. Expected: S1 gets 404 for the transcript at once, the panel and subtitles are gone after a reload, and A
   has no Confirm.
3. T confirms again. Expected: S1 can read it and isn't notified.

### S5. Failures (US5, SC-010, SC-015)

| Do | Expected |
|----|----------|
| Stop the speech container, hold a class, wait | "Creating transcript"; no notification; one warning in the log; health check Degraded; the next class works |
| Start it again | One entry that it is back; the transcript starts within 10 minutes and is created |
| Restart it during a job | The job is sent again and succeeds |
| Remove one segment of a test recording from the storage, then create its transcript | After 3 attempts "Transcript failed" and one notification |
| Put it back and "Try again" | Waiting for review |
| Record a silent class | "No speech found", no notification |
| Create a waiting one again in Romanian | First a warning, then every passage in Romanian |
| Create a corrected one again while its segment is missing | The corrected text is kept, with a message and a notification |
| End three 1-hour classes together | All ready within 3 h 45 min, in the order they became Ready |

### S6. Search (US6)

Search a Romanian transcript for a word with diacritics, typed without them and in capitals. Expected: every place is
marked and counted, and Next and Previous go through them. A word that isn't there: "No matches".

### S7. Access (SC-005)

With the tokens of S1, S3, T, T2, A, a withdrawn student, and T after A moved the course to T2, call all five routes for
an unconfirmed and for a confirmed transcript. Expected: the Roles & Access table of the spec; 404 with the same body
for everyone who can't watch, and for S1 while it is unconfirmed; 401 without a token. Then move the course while T is
editing: T's save says "You no longer own this course", and T2 can confirm.

### S8. Archived course and deletion (SC-008)

1. Archive the course. Expected: S1 reads; T can only withdraw.
2. A deletes a recording. Expected: the dialog mentions the transcript. `RecordingTranscripts` and `TranscriptPassages`
   have no row for it. Deleting during a job stops the job.

### S9. Reminder

Set `TextCreatedAt` of two waiting transcripts of one course to 4 days ago and run the job `transcripts.remind`.
Expected: one notification and one email, "2 transcripts ... are waiting for your review". Run it again: nothing. A
withdrawn one and one in an Archived course: nothing, also after restoring the course.

### S10. Nothing leaks (SC-009, FR-026, FR-028)

1. Search the API and speech logs, Mailpit and `Notifications.PayloadJson` for `MARKER-T`. Expected: no match.
2. List the memory disk of the container after a job that worked, one that failed and one that was cancelled. Expected:
   empty.
3. Disconnect the machine from the internet and create a transcript. Expected: it works.

### S11. Languages and keyboard (SC-012)

Repeat S1 to S4 in ro and ru. Expected: no untranslated text, correct plurals, emails in the recipient's language.
Review, confirm, read, search and turn on subtitles with the keyboard alone, and once with a screen reader.
