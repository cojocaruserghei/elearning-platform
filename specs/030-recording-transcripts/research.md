# Research: Recording Transcripts (030)

Decisions for [plan.md](plan.md). R1 and R2 are the only ones that need something new: a speech service in its own
container. Everything else reuses what the app has. The choice of model in R2 is confirmed by a measurement before the
rest is built; every other Technical Context item is settled.

## R1. Speech runs in its own container, behind an Application interface

- **Decision**: a small HTTP service, `speech`, in its own container (`infra/speech/`), next to `egress` and `clamav`.
  The API gives it one job at a time and asks for the result later
  ([contracts/speech-service.md](contracts/speech-service.md)). The Application sees only `ISpeechService`; the HTTP
  client is in Infrastructure.
- **Rationale**:
  - A transcript takes about as long as the class and uses every processor core it gets. Inside the API process it would
    slow down live classes and chat (FR-002, SC-010). A container can have its own processor limit, or its own machine.
  - "The service is down" (FR-043) then has a clear meaning: it can't be reached.
  - No speech library enters the API, and the engine can be replaced without touching the app.
- **Alternatives considered**:
  - An outside speech service: refused by FR-025.
  - A .NET library inside the API (Whisper.net, sherpa-onnx): simplest to deploy, but competes with live classes.
  - The same library in a second .NET process: possible. R2 explains why the engine is a Python one.
  - A ready-made speech server image: those found offer one language per file, or give no control over R3.

## R2. Engine: faster-whisper, with the model chosen by a measurement

- **Decision**: [faster-whisper](https://github.com/SYSTRAN/faster-whisper) with a multilingual Whisper model, 8-bit
  weights on a processor, 16-bit on a graphics card. Candidates: `large-v3-turbo` first, `large-v3` if turbo isn't
  accurate enough. The first work of this feature is a **spike** that measures both and fixes the model and the
  hardware.
- **What was checked** (2026-12-15):

| | Whisper large-v3 / turbo | NVIDIA Parakeet TDT 0.6B v3 |
|---|---|---|
| License | [MIT](https://huggingface.co/openai/whisper-large-v3-turbo) | [CC BY 4.0](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3) |
| Languages | 99, with en, ro, ru | 25, with en, ro, ru |
| One language can be required (FR-007) | Yes | [No](https://huggingface.co/istupakov/parakeet-tdt-0.6b-v3-onnx) |
| Says how likely each language is (FR-004) | Yes, for all languages | No |
| Wrong words, Romanian | 8.24% for large-v3 on FLEURS, in [one person's report](https://huggingface.co/greenadntan/md-asr-v0-report); 20.72% for turbo on Common Voice, in [a fine-tuning card](https://huggingface.co/TransferRapid/whisper-large-v3-turbo_ro) | 12.44% on FLEURS |
| Wrong words, Russian | 7.4% for large-v3 on Common Voice, in [a paper](https://arxiv.org/pdf/2503.20212) | 5.51% on FLEURS |
| Wrong words, English | Not collected | 4.85% on FLEURS |

  The numbers come from different test sets and rules, so they don't rank the models. They show that 85% right (SC-002)
  is within reach, and that **Romanian with turbo is the weak point**.
- **Rationale**: FR-007 needs a model that can be told the language, and FR-004 needs one that can choose among three.
  Only Whisper does both. faster-whisper needs no FFmpeg on the system, finds speech by itself, and gives word times.
- **Speed is not known yet.** The project's own table has a much smaller model (`small`, 8-bit) at 1 min 42 s for 13
  minutes of sound on 8 threads of a desktop processor. Nothing was found for turbo or large-v3 on a processor, and both
  are several times heavier. SC-014 needs three 1-hour classes in 3 h 45 min one after another, so a job must take at
  most the length of the recording, with the 15 minutes for everything around it.
- **The spike** (task 1, before any other work):
  1. Material: about 10 minutes of clear speech in each of en, ro and ru, and one recording that switches language every
     10 to 60 seconds. It is read aloud by people who agreed to it, or openly licensed. Never real classes, and never in
     the repository.
  2. Measure for each model: right words per language, right language per passage, start times, time divided by length,
     and memory.
  3. Pass: at least 85% right words (SC-002), 90% right language (SC-013), 95% of starts within 2 seconds (SC-003), and
     at most 0.9 times the recording's length on the documented hardware.
  4. If no model passes on a processor, the operator needs a graphics card for this service, or the speed in SC-001 and
     SC-014 goes back to the user. If none reaches 85% in Romanian, try a model trained further for Romanian, for the
     passages recognized as Romanian.
- **Downloads**: the models are about 1 to 3 GB and come from the internet once. Downloading them for the spike needs
  the user's permission at that moment. After that the service runs without internet (R13).
- **Alternatives considered**: Parakeet (smaller, and better in Russian on paper, but fails FR-007; worth a new look if
  Whisper is too slow); whisper.cpp or Whisper.net (the same models, in C++ or C#; kept as the fallback if a Python
  container is unwanted, because the contract in R1 stays the same).

## R3. One language per passage

- **Decision**, inside the service, when no language was chosen:
  1. Find the parts with speech, and cut them at pauses into pieces of at most 15 seconds.
  2. For each piece, ask the model how likely every language is and take the best of en, ro and ru. All others are
     ignored.
  3. A piece shorter than 3 seconds takes the language of its neighbor, unless the model is very sure.
  4. Join neighbors with the same language into stretches of at most 30 seconds, and write each stretch with that
     language required.
  5. Make passages at the ends of sentences, at most 15 seconds and 500 characters each, with the times of their first
     and last word.
- **Rationale**: faster-whisper has an option to detect the language again and again, but it takes the best of all 99
  languages, per stretch of up to 30 seconds. Romanian can then come out as another Romance language, and a change
  inside the stretch is lost. SC-013 asks for changes every 10 seconds.
- **When the teacher chose a language**: steps 2 and 3 are skipped (FR-007).
- **Never translate**: only the "transcribe" task is used (FR-004).
- **Invented text**: these models can write sentences in silence. Parts without speech are never sent to the model, the
  earlier text isn't given as a hint, and a passage that the model itself marks as doubtful or that repeats itself is
  dropped. If nothing is left, the result is "no speech".

## R4. The queue is the transcript table, moved by one recurring job

- **Decision**: a transcript in the state Creating is the queue entry. `ProcessTranscriptsJob` runs every minute, never
  at the same time as itself (015), and does only short calls:
  1. Ask the service whether it is there. If not: record it (R6) and stop. Nothing else changes.
  2. For each running job: ask for its state. Save the result, or note the failure.
  3. While fewer than `MaxParallel` are running: take the next waiting one, oldest `QueuedAt` first, and send it.
- **Rationale**: everything that must survive a restart is in PostgreSQL. A Hangfire worker isn't held for hours: there
  are four per API, and a job counts as lost after 30 minutes. One minute of waiting is small next to the 15 in SC-001.
- **`QueuedAt`** is when the recording became Ready, or when the teacher asked to create it again. A second or third
  attempt keeps its place but waits 2, then 10 minutes, and the next one goes first meanwhile.
- **Alternatives considered**: one long Hangfire job per transcript (above); a Redis list or a message broker (a second
  place for the truth); the service reading the database (gives it access to everything).

## R5. Attempts, lost jobs and jobs that never end

| What happened | Counts as an attempt | Then |
|---|---|---|
| The service can't be reached, refuses the key, is loading or is full | No | Stay in the queue |
| The file storage can't be reached | No | Stay in the queue |
| The service answers that the job failed | Yes | Next attempt, or Failed after 3 (FR-006) |
| The playlist or a segment is missing | Yes | Same |
| The result breaks the contract | Yes | Same |
| The job runs longer than 3 times the recording plus 30 minutes | Yes | Cancel it, then the same |
| The service doesn't know the job any more (it was restarted) | No, at most 5 times; then it is Failed | Send it again |

- **Rationale**: FR-006 and FR-043. The limit of 5 in the last row is for a recording that crashes the service every
  time. Without it that one would stay at the head of the queue forever.
- A wrong key looks like "can't be reached", because one wrong setting would otherwise fail every transcript. Its record
  for the operator says what is wrong.

## R6. The operator sees when the service is down

- **Decision**: one warning when it stops answering and one entry when it is back, written by `ProcessTranscriptsJob`;
  and a health check `speech`, Degraded and not Unhealthy, like `clamav`. The check is registered only when a service
  address is set.
- **Known limit**: what was seen last is kept in memory. With several API servers, or after a restart, the same change
  can be recorded more than once.

## R7. Whether a class gets a transcript is stored when it starts

- **Decision**: `LiveClassroom.TranscriptPlanned`, set in `StartCourseSession` from the setting
  `Transcripts:AutoCreate`. The column is false for every row that exists at the release.
  - `GET /api/classrooms/{id}` returns it while the classroom is open, for the notice (R15).
  - When the recording becomes Ready, `EgressResultApplier` adds the transcript in the same save if the flag is set. It
    is the one place where the webhook and the sweep both end.
- **Rationale**: one stored value drives the notice and the creation, so they can't disagree (Platform Work). It also
  gives FR-001 and FR-008 without a release date in the settings: classes that were already live have false.
- **FR-002**: the recording, the transcript row and the "Recording available" notification are one save to one database.
  There is no call to the speech service in it.
- **Alternatives considered**: a flag on `SessionRecording` (that row is created by a job seconds after the start, so
  the first people in would see no notice); a date in the settings (wrong for classes live at that moment, and for
  switching the feature off and on).

## R8. Two tables; a new text replaces the old one only when it exists

- **Decision**: `RecordingTranscript` (state, queue, marks) and `TranscriptPassage`, a child collection as Principle II
  describes. See [data-model.md](data-model.md).
- A row for a passage, not one JSON column: single passages are changed and removed by ID, and lengths and times are
  checked by the database.
- **Creating again** keeps the earlier passages until the new text arrives. If the attempt ends as Failed or No speech
  found, the transcript goes back to Waiting for review and remembers why (BR-004). While it is being created, the
  earlier text isn't sent to anyone and can't be edited.
- **Order**: by start time, then by `Sequence`, a number that only grows. An added passage therefore comes after the
  others with the same time (FR-044), and nothing is renumbered.
- **Size**: 4 hours are at most about 3,000 passages and a few hundred kilobytes. They are read and returned in one go,
  which search and subtitles need anyway.

## R9. Saving sends the changes, with the version they are based on

- **Decision**: one body, `changes`, for saving and for confirming: changed, removed and added passages, plus `version`.
  The transcript has a `Revision` that grows with every change of text or state.
  - A different `Revision` gives 409 `ChangedSinceLoaded` (FR-015).
  - The existing row version (`xmin`) catches two saves in the same instant, because every save changes the transcript's
    row.
- The answer is the whole transcript as it is now, with the IDs of added passages.
- **Rationale**: sending only changes keeps a 4-hour transcript's save small. Confirming with the same body makes
  "confirm includes the changes on the page" (FR-014) one save.
- **Deleting the recording** removes the transcript row in the same save as the recording's change, so a save or a
  confirmation that meets it fails on the row version and is answered with 404 (BR-006).
- **Alternatives considered**: saving every passage by itself while typing (students would see half-finished corrections
  of a confirmed transcript); a row lock as in 029 (its messages are inserts, which a row version doesn't cover; here it
  does).

## R10. Access has its own service

- **Decision**: `TranscriptAccess` first asks `RecordingReadAccess` (013), so reading a transcript is exactly as allowed
  as watching the recording (FR-019). Then it decides who the caller is:
  - **Teacher**: has the Teacher role and `course.TeacherId` is their ID, also if they are an Admin too.
  - **Admin**: otherwise, has the Admin role.
  - **Student**: everyone else who may watch.
- A student who asks about a transcript that isn't Confirmed gets the same 404 as for none, from every operation
  (FR-020).
- **Rationale**: `CourseContentAccess.ForChangeAsync` (012) treats Admins like the teacher, and FR-031 doesn't. 029 made
  its own access service for the same reason.
- `CourseArchived` is checked after the role, and not for withdrawing (FR-032).

## R11. The classroom never tells that a transcript exists

- `transcriptPlanned` is returned only while the classroom is open. Afterwards it is always false, so a student can't
  use it to learn that a transcript waits for review (FR-020).
- The recordings list and the recording's details give `hasTranscript` to everyone, true only when Confirmed, and
  `transcriptState` only to the teacher and Admins. For students it is always null.
- Transcript answers carry `Cache-Control: no-store`, so nothing between the API and the reader keeps a withdrawn text
  (SC-007).

## R12. The service gets the sound through signed links

- **Decision**: the API reads the stored playlist and sends the service the list of segments, each as a link that works
  for 2 hours. The service downloads them, keeps only the sound as one mono 16 kHz file on a memory disk, and deletes it
  when the attempt ends (FR-026). The memory disk is also empty after every restart.
- **A new storage method is needed**: `IFileStorage.GetServiceUrl(key, lifetime)`. Today's links are signed for the
  address that browsers use, which a container often can't reach. The new setting `Storage:S3:InternalServiceUrl` holds
  the address inside the container network, as `Recordings:EgressStorageEndpoint` does for egress. Empty means
  `ServiceUrl`.
- **Cost**: the segments hold video and sound together, so the whole video travels once inside the operator's network.
  For 4 hours that is several gigabytes, and the spike measures how long it takes. The sound itself is about 115 MB per
  hour.
- **Times**: taken from the time stamps in the segments, minus the first one, so gaps don't move the text (SC-003).
- **Length**: added up from the segment lengths in the playlist, and kept on the transcript. `DurationSeconds` of the
  recording is rounded to whole seconds, and is 0 when egress didn't report it, so it can't decide which times are valid.
- **Alternatives considered**: storage keys for the service, as egress has (it could then read every file of the
  platform); a second, sound-only file from egress (a second recording process per class, which 013 found expensive);
  sending the sound through the API (gigabytes through the process that serves live classes).

## R13. Nothing leaves the operator's services

- The model is downloaded once by an explicit command into a volume. The service starts with the libraries' offline
  switches on, and fails to start if the model is missing. It never downloads by itself.
- It calls nobody except the storage links it was given. In production its outgoing network is limited to the storage.
- It logs job IDs, lengths and durations, never text (FR-028). The API's HTTP logging for this client leaves bodies and
  links out.
- A shared key protects it, because its answers contain what was said. It is required outside Development.

## R14. Four notification types

- **Decision**: `TranscriptReady = 16`, `TranscriptFailed = 17`, `TranscriptsWaiting = 18`, `TranscriptAvailable = 19`,
  raised by a new `ITranscriptNotifier` through `INotificationPublisher` in the same save as the change
  ([contracts/notifications.md](contracts/notifications.md)). 14 and 15 belong to 029, whose notifications aren't in the
  code yet.
- **Available** is combined per course with the 5-minute window and its email is sent when the window closes, as for
  025. The job checks first that the student is still enrolled and the transcript still Confirmed.
- **Ready and Failed** are emailed at once.
- **When a new attempt fails and the earlier text is kept**, the teacher also gets `TranscriptFailed`, with a text that
  says so. BR-004 says such an attempt "ends as Failed", and the teacher was promised news.
- **Reminder**: `RemindWaitingTranscriptsJob`, every day at 07:00 UTC like the digest. It takes transcripts that wait
  for review, were never confirmed, and whose text is at least 3 days old. Each is marked as handled, also when its
  course is Archived or the teacher deactivated, so it never comes later (FR-042). One notification per course.

## R15. The notice when joining

- **Decision**: one component, shown in three places when `transcriptPlanned` is true: on the pre-join screen, described
  by the Enter button; at the top of the room each time the room opens, as a status message that screen readers read,
  with a way to close it; and on the Admin's watch page (016).
- **Rationale**: the pre-join screen comes before anyone can speak, but "Retry" and "Use this tab" go straight to the
  room. With both, everyone sees it each time (FR-039). No click is needed and nothing is stored.
- The explanation of the REC badge uses the new text only when a transcript is planned. The enroll step,
  which is also where an invitation is accepted, always uses it, because it speaks about all later classes (FR-027).

## R16. Subtitles are a text track made in the browser

- **Decision**: the page makes a text track from the transcript it already has and adds it to the video. The browser's
  own player then shows its subtitles button, also in full screen and for the keyboard (FR-040). A second switch under
  the video does the same. The choice is kept in `localStorage`, and the track starts switched off.
- Each passage is cut into parts of at most two lines of 37 characters, and its time is divided by length (FR-041).
- **Rationale**: no second copy of the text on the server, so a withdrawal or a correction applies on the next load, and
  there is no subtitle address to download (FR-023). hls.js 1.7.4, the installed version, changes only the tracks it
  made itself.
- **Alternatives considered**: a subtitle endpoint (a file to download, and a second place to check access); drawing
  the text over the video (hidden in the browser's full screen).

## R17. The reading panel and the review page

- The panel and Chat become two tabs beside the video. On small screens the video stays at the top.
- 3,000 passages are all on the page, with the browser skipping the drawing of those out of view. Copying and screen
  readers then keep working, which a list that removes rows would break.
- In the review page a passage is text until it is chosen for editing, so there is one text box and not 3,000.
- **Search** runs in the browser: both sides in lower case and without diacritics, with the positions mapped back to the
  original for marking.
- Each passage carries its language, so a screen reader speaks it in that language (FR-038).

## R18. Warning before leaving with unsaved changes

- **Decision**: `main.tsx` changes from `BrowserRouter` to React Router's `createBrowserRouter`, with the whole existing
  `App` as its one route. The review page can then use `useBlocker` with the app's dialog, plus the browser's own
  warning for closing the tab.
- **Rationale**: FR-012 includes links inside the app and Back. Today nothing in the app guards those (007 notes that).
  The routes in `App.tsx` don't change.
- **Alternatives considered**: catching clicks on links (misses Back and navigation from code).

## R19. Off until the operator turns it on

- **Decision**: `Transcripts:AutoCreate` is false by default. The `speech` container is in a compose profile of the same
  name, so `docker compose up -d` doesn't start it.
- **Rationale**: it is heavy, and it needs the model first. Turned on without a service, every class would announce a
  transcript and wait for it. "Released" in the spec therefore means the moment the operator turns it on.
- Turning it off later stops only new classes. Planned and waiting transcripts are still created, and "Try again" works.

## R20. Testing

- **Unit**: the entity (every state change and refused one), access for each kind of person in SC-005, every handler,
  validator and endpoint, the job with a fake service (each row of R5), the notifier, both email and reminder jobs, the
  list fields for students.
- **Integration** (PostgreSQL, existing fixture): mapping, order, cascade, two saves at once, save against delete,
  confirm against delete, the queue order, the reminder query.
- **Contract**: the HTTP client against a fake server for every answer in the contract.
- **Speech service**: its own small tests for cutting, choosing the language and making passages, without a model. The
  spike's measurement stays as a script the operator can run again after changing the model.
- **Frontend** (Vitest): drafts and the body they produce, adding at a time, search with diacritics, subtitle parts, the
  panel, the review page by role and state, the notice, notification texts and targets.
