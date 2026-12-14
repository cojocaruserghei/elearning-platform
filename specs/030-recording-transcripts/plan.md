# Implementation Plan: Recording Transcripts

**Branch**: `feature/recording_transcripts` | **Date**: 2026-12-15 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/030-recording-transcripts/spec.md`

## Summary

After a live class, its recording is turned into text on the operator's own machines. The course's teacher corrects and
confirms the text, and enrolled students then read it beside the video and can turn on subtitles.

The new part is a speech service in its own container (research R1, R2). The API stores one transcript per recording,
and a job that runs every minute sends waiting ones to the service and saves the results (R4, R5). Whether a class gets
a transcript is stored when it starts, which drives both the notice on joining and the creation (R7). Saving and
confirming send the changes with the version they are based on (R9). Access has its own service, because Admins may read
and withdraw but not edit (R10). Four notification types follow the existing publisher (R14). The frontend gets a
`transcripts` feature: a reading panel with search and subtitles, and a review page.

**The main risk is the speech engine**: nothing found says how fast the suitable models are without a graphics card, and
Romanian may be the weakest language. A spike measures this first. If it fails, the hardware or the speed in SC-001 and
SC-014 must be decided again before the rest is built.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend; Python 3 only
inside the new `speech` container

**Primary Dependencies**: existing: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, the 011
publisher, the 009 outbox, the 015 jobs, `IFileStorage` (012, 013); frontend: React 19, TanStack Query 5, React Router
7, hls.js, i18next. **New**, in the `speech` container only: faster-whisper (with a Whisper model, MIT license) and a
small HTTP server. No new NuGet or npm package

**Storage**: PostgreSQL 17: new tables `RecordingTranscripts` and `TranscriptPassages`, one new column on
`LiveClassrooms`; existing `Notifications` table. The sound is only on the `speech` container's memory disk, during an
attempt

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), integration tests against PostgreSQL
(`tests/EducationPlatform.IntegrationTests`), architecture tests; Vitest for the frontend; pytest inside `infra/speech`

**Target Platform**: Web API (Kestrel, orchestrated by Aspire AppHost) + browser SPA + one Linux container

**Project Type**: Web application (Clean Architecture backend + React SPA) with one supporting service

**Layers touched**: Domain (two entities, three enums, four enum values, one property), Application (use cases, access,
queue job, reminder, notifier, emails, changes to starting a class, recordings list, deletion and egress result),
Infrastructure (configurations, repository, migration, HTTP client, settings, health check, storage method, templates),
Api (five endpoints, three extended), Web, `infra/` and `compose.yaml`

**Schema change**: Yes: migration `AddRecordingTranscripts`

**Performance Goals**: one job takes at most the length of its recording on the documented hardware (SC-001, SC-014); a
4-hour transcript opens within 3 seconds (SC-011)

**Constraints**: sound and text stay on the operator's services (SC-009); text never in logs, notifications, emails or
job arguments (FR-028); live classes never wait for transcripts (SC-010)

**Scale/Scope**: up to 3 classes ending together; up to 4 hours and about 3,000 passages per transcript. 5 new endpoints
and 3 extended, 2 tables, 4 notification types, 4 jobs (2 recurring), 12 email template sets (4 types in 3 languages), 1
container, 1 frontend feature with 1 new page

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: entities in Domain; use cases, access, jobs, notifier and `ISpeechService` in Application; HTTP
  client, EF Core, settings and health check in Infrastructure; endpoints in Api. No new project reference.
- [x] **II. Domain**: both entities are sealed with a private constructor and `private set`, made by factories, changed
  through methods that get the time as an argument. Passages are an `IReadOnlyCollection` over a private list.
- [x] **III. Use cases**: one folder each with Command or Query, Handler, Validator, Result and Error; expected failures
  are `Result.Failure`; `TimeProvider` and `ICurrentUser` injected; saved through `IUnitOfWork`.
- [x] **IV. Endpoints**: one class per action in `Endpoints/Recordings/`, DTOs in `DTO/`, policy `AuthenticatedUser`,
  every `Error` value mapped, ownership checked in the handler.
- [x] **V. Persistence**: two `IEntityTypeConfiguration` classes, one repository behind an interface, migration
  `AddRecordingTranscripts`.
- [x] **VI. Tests**: research R20.
- [x] **VII. Frontend**: `src/features/transcripts/{api,hooks,components}`; HTTP through `api-client.ts` and TanStack
  Query hooks; the review page behind `RoleProtectedRoute`; text in en, ro and ru.
- [x] **VIII. Realtime and external services**: the speech service is wrapped in `Infrastructure/Speech`; live delivery
  through the existing `NotificationPushInterceptor`; email through the publisher and outbox. No hub or LiveKit change.
- [x] **Quality gates**: `dotnet format --verify-no-changes`, `dotnet build`, unit and architecture tests, `npm run
  lint`, `npm run build`, `npm test`.

**Result**: passes. One addition that the constitution doesn't mention, a Python container, is explained in Complexity
Tracking. Re-checked after Phase 1 design: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/030-recording-transcripts/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R20
├── data-model.md        # transcript, passage, states, settings, notifications
├── quickstart.md        # validation scenarios
├── contracts/
│   ├── transcripts-api.md
│   ├── transcripts-ui.md
│   ├── speech-service.md
│   └── notifications.md
├── checklists/
│   └── requirements.md
└── tasks.md             # /speckit-tasks output
```

### Source Code (repository root)

```text
infra/speech/                                                        # NEW: Dockerfile, the service, its tests, measure script
compose.yaml                                                         # MODIFIED: service `speech` in profile `speech`
.env.example                                                         # MODIFIED: Transcripts__*, Storage__S3__InternalServiceUrl
docs/transcripts.md                                                  # NEW: running, model download, hardware, settings
docs/session-recordings.md                                           # MODIFIED: link, deletion removes the transcript

src/
├── EducationPlatform.AppHost/AppHost.cs                             # MODIFIED: external service `speech`
├── EducationPlatform.Domain/
│   ├── Entities/RecordingTranscript.cs, TranscriptPassage.cs        # NEW
│   ├── Entities/LiveClassroom.cs                                    # MODIFIED: TranscriptPlanned
│   ├── Enums/TranscriptStatus.cs, SpokenLanguage.cs, TranscriptProblem.cs   # NEW
│   └── Enums/NotificationType.cs                                    # MODIFIED: 16–19
├── EducationPlatform.Application/
│   ├── Recordings/Transcripts/                                      # NEW
│   │   ├── Interfaces/IRecordingTranscriptRepository.cs, ISpeechService.cs
│   │   ├── Models/TranscriptView.cs, TranscriptChanges.cs, SpeechJobRequest.cs, SpeechJobState.cs, SpeechResult.cs
│   │   ├── Services/TranscriptAccess.cs, TranscriptChangeApplier.cs, TranscriptLog.cs, TranscriptOptions.cs
│   │   ├── Jobs/ProcessTranscriptsJob.cs, RemindWaitingTranscriptsJob.cs, CancelSpeechJob/
│   │   └── UseCases/
│   │       ├── Commands/SaveTranscript/, ConfirmTranscript/, WithdrawTranscript/, CreateTranscriptAgain/
│   │       └── Queries/GetTranscript/
│   ├── Recordings/Services/EgressResultApplier.cs                   # MODIFIED: adds the transcript when planned
│   ├── Recordings/UseCases/Commands/DeleteRecording/                # MODIFIED: removes the transcript
│   ├── Recordings/UseCases/Queries/GetCourseRecordings/, GetRecording/   # MODIFIED: transcript fields by role
│   ├── Recordings/Interfaces/ISessionRecordingRepository.cs, Models/RecordingListItem.cs   # MODIFIED
│   ├── CourseSessions/UseCases/Commands/StartCourseSession/         # MODIFIED: TranscriptPlanned
│   ├── LiveClassrooms/UseCases/Queries/GetLiveClassroom/            # MODIFIED: transcriptPlanned while open
│   ├── Common/Interfaces/IFileStorage.cs                            # MODIFIED: GetServiceUrl
│   └── Notifications/
│       ├── Interfaces/ITranscriptNotifier.cs, Services/TranscriptNotifier.cs                # NEW
│       ├── Payloads/Transcript{Ready,Failed,sWaiting,Available}Payload.cs                   # NEW
│       ├── Emails/Transcript{Ready,Failed,sWaiting,Available}Email.cs                       # NEW
│       └── Jobs/SendTranscriptAvailableEmail/                                               # NEW
├── EducationPlatform.Infrastructure/
│   ├── Speech/SpeechServiceClient.cs, TranscriptSettings.cs, TranscriptSettingsValidator.cs,
│   │   TranscriptServiceCollectionExtensions.cs                     # NEW
│   ├── HealthChecks/SpeechServiceHealthCheck.cs                     # NEW
│   ├── Persistence/Configurations/RecordingTranscriptConfiguration.cs, TranscriptPassageConfiguration.cs   # NEW
│   ├── Persistence/Repositories/RecordingTranscriptRepository.cs    # NEW
│   ├── Persistence/Repositories/SessionRecordingRepository.cs, Configurations/LiveClassroomConfiguration.cs   # MODIFIED
│   ├── Persistence/Migrations/<timestamp>_AddRecordingTranscripts.cs   # NEW
│   ├── Storage/S3FileStorage.cs, the Azure storage class, StorageOptions.cs   # MODIFIED: GetServiceUrl
│   ├── Email/Templates/Transcript{Ready,Failed,sWaiting,Available}/ # NEW: {en,ro,ru}.{subject,txt,html}.liquid
│   └── DependencyInjection.cs, Notifications/NotificationServiceCollectionExtensions.cs   # MODIFIED
└── EducationPlatform.Api/Endpoints/
    ├── Recordings/GetTranscriptEndpoint.cs, SaveTranscriptEndpoint.cs, ConfirmTranscriptEndpoint.cs,
    │   WithdrawTranscriptEndpoint.cs, CreateTranscriptAgainEndpoint.cs, TranscriptProblems.cs, DTO/   # NEW
    ├── Recordings/GetCourseRecordingsEndpoint.cs, GetRecordingEndpoint.cs, DTO/RecordingResponses.cs   # MODIFIED
    └── LiveClassrooms/GetLiveClassroomEndpoint.cs, DTO/GetLiveClassroomResponse.cs   # MODIFIED

tests/
├── EducationPlatform.UnitTests/       # NEW: Domain, Application/Recordings/Transcripts, Notifications, Infrastructure/Speech,
│                                      #      Api/Endpoints/Recordings; MODIFIED: tests of every changed type above
└── EducationPlatform.IntegrationTests/Recordings/TranscriptRepositoryTests.cs, TranscriptConcurrencyTests.cs   # NEW

frontend/education-platform-web/src/
├── main.tsx                                                         # MODIFIED: createBrowserRouter (research R18)
├── App.tsx                                                          # MODIFIED: /recordings/:recordingId/transcript
├── features/transcripts/                                            # NEW
│   ├── api/transcripts-api.ts
│   ├── hooks/use-transcript.ts, use-transcript-mutations.ts, use-transcript-draft.ts, use-subtitles.ts
│   ├── components/TranscriptPanel.tsx, PassageList.tsx, TranscriptSearch.tsx, SubtitlesToggle.tsx
│   ├── components/PassageEditor.tsx, AddPassageForm.tsx, ConfirmTranscriptDialog.tsx, CreateAgainDialog.tsx,
│   │   WithdrawDialog.tsx, TranscriptStatusBadge.tsx, RecordingNotice.tsx
│   ├── transcript-search.ts, subtitle-cues.ts, passage-time.ts, transcript-errors.ts
│   └── types.ts
├── pages/TranscriptReviewPage.tsx                                   # NEW
├── pages/RecordingPage.tsx, WatchClassroomPage.tsx, ClassroomPage.tsx   # MODIFIED
├── features/recordings/{types.ts, components/RecordingPlayer.tsx, RecordingRow.tsx, RecordingsSection.tsx}   # MODIFIED
├── features/courses/components/CourseManagementView.tsx             # MODIFIED: number on the Recordings tab
├── features/classroom/{types.ts, components/PreJoin.tsx, RecBadge.tsx}   # MODIFIED
├── features/notifications/{types,notification-text,notification-target,notification-icons}.ts   # MODIFIED
└── i18n/locales/{en,ro,ru}/translation.json                         # MODIFIED
```

Vitest files sit next to the code they test.

**Structure Decision**: transcripts sit under `Recordings`, because they share the recording's access, lifetime and
page, as 029's questions sit under `Courses`. The frontend has its own feature folder, because its review page and
search are larger than the recordings feature itself.

## Points to Watch

- **`CourseContentAccess.ForChangeAsync` and `canManageCourse` let Admins edit.** Transcripts must not use them for
  changes.
- **029 isn't finished**: its notifications (14, 15), deleting and correcting aren't in the code. Both features change
  `NotificationType.cs`, the notification files of the frontend, `NotificationServiceCollectionExtensions.cs` and the
  three translation files. Finish one before starting the other there.
- **`LiveClassroom.Create`** is called in many tests. Give the new argument no default, so nothing sets it by accident.
- **hls.js** must keep playing when the subtitle track is added or removed. The track is added to the video element,
  outside the effect that loads the recording.
- **Storage addresses**: a link signed for `localhost` doesn't work inside a container. Test R12 early.
- **The quickstart needs real speech.** Use the spike's recordings, played into the microphone of a test class.

## Order of Work

0. **Spike** (research R2): measure the models, fix the model and the hardware, write them in `docs/transcripts.md`.
   **Stop here and ask the user if no model passes.**
1. **US1**: the speech container and its contract; queue job, planned flag, notices, "ready" notification, states in the
   recordings list, a review page to read only, deletion with the recording, and the 3-day reminder.
2. **US2**: editing, save, confirm, adding passages, warning on leaving.
3. **US3**: the student's panel, subtitles, "available" notification, the student's list mark.
4. **US4**: changing after confirmation and withdraw. The feature can be turned on after this step.
5. **US5**: try again, create again, failure states, the operator's view of the service.
6. **US6**: search.

The migration covers all stories, so there is one. Access checks are part of the first slice that reads a transcript.

## Agent Hand-off

- **Platform** owns `infra/speech`, [contracts/speech-service.md](contracts/speech-service.md), compose and
  `docs/transcripts.md`. It starts with the spike. Everything else, here and below, waits for the spike's result.
- **Backend** owns [contracts/transcripts-api.md](contracts/transcripts-api.md), the payloads in
  [contracts/notifications.md](contracts/notifications.md), the migration, and all `src/` and `tests/` work. It needs
  only a fake of the speech service.
- **Frontend** builds [contracts/transcripts-ui.md](contracts/transcripts-ui.md) after the backend DTOs are in place.

## Complexity Tracking

| Addition | Why it is needed | Simpler alternative, and why not |
|----------|------------------|----------------------------------|
| A container in Python, a language new to the repository | The engine that can both be told a language and choose among three, with word times, is a Python library (research R2, R3). It stays in `infra/speech` behind an HTTP contract; no `src/` project uses it | Whisper.net in a .NET process keeps one language, but choosing among three languages was not confirmed for it. It is the fallback, with the same contract |
| A table-based queue with a job every minute | An attempt lasts up to hours and must survive restarts and a service that is down for days (FR-006, FR-043) | One Hangfire job per transcript would hold a worker for hours and count as lost after 30 minutes |
