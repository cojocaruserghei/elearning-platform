---

description: "Task list for 030: recording transcripts"
---

# Tasks: Recording Transcripts

**Input**: Design documents from `/specs/030-recording-transcripts/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Constitution Principle VI and research R20: unit tests for entities, services, jobs, handlers, validators and
endpoints (success path + each `Error` value), integration tests for the repository and simultaneous changes, Vitest for
the frontend, pytest for the speech service.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1 to US6)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Speech service | `infra/speech/` |
| Domain | `src/EducationPlatform.Domain/{Entities,Enums}/` |
| Application | `src/EducationPlatform.Application/Recordings/Transcripts/{Interfaces,Models,Services,Jobs,UseCases/{Commands,Queries}/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/{Persistence/{Configurations,Repositories,Migrations},Speech,HealthChecks,Storage}/` |
| Api | `src/EducationPlatform.Api/Endpoints/Recordings/` (+ `DTO/`) |
| Unit tests | `tests/EducationPlatform.UnitTests/{Domain/Entities,Application/Recordings/Transcripts,Infrastructure/Speech,Api/Endpoints/Recordings}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/Recordings/` |
| Frontend | `frontend/education-platform-web/src/{features/transcripts/{api,hooks,components},pages,i18n/locales/{en,ro,ru}}/` |

A use case task creates Command or Query, Handler, Validator, Result and Error in its folder. An endpoint task creates
the endpoint and its DTOs and maps every `Error` value. Checks run in the order of data-model.md "Who can do what".

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddRecordingTranscripts --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
docker compose --profile speech up -d speech
docker compose --profile speech run --rm speech pytest
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup and the Speech Trial

**Purpose**: A green baseline, and proof that a speech model is good and fast enough before anything is built on it
(research R2)

**⚠️ GATE**: No later phase starts before T011 is decided

- [ ] T001 Start the local stack from the Aspire AppHost (src/EducationPlatform.AppHost) and confirm the `education-platform-db` user secret is set for `dotnet ef`
- [ ] T002 Confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit and integration tests, and `npm run build` and `npm test` in frontend/education-platform-web
- [ ] T003 Check in specs/029-student-questions/tasks.md whether its US5 and US6 are finished. If not, ask the user which feature goes first: both change `NotificationType.cs`, the notification files and the translation files
- [ ] T004 [P] Create the speech image in infra/speech/Dockerfile and infra/speech/requirements.txt: faster-whisper, a small HTTP server and pytest with fixed versions, a normal user, library downloads and usage reports off (research R13); and the service `speech` in compose.yaml with its profile, model volume and memory disk, so the trial can run in it
- [ ] T005 [P] Tests without a model: cutting at pauses, choosing only among en, ro and ru, short pieces taking the neighbor's language, joining, passage limits, dropping doubtful and repeated text, a chosen language skipping recognition; in infra/speech/tests/test_passages.py
- [ ] T006 Create the steps of research R3 in infra/speech/app/passages.py and the model calls behind a small interface in infra/speech/app/engine.py (depends on T004, T005)
- [ ] T007 [P] Create the operator's command that downloads a named model into the volume, the only step that uses the internet, in infra/speech/app/download_model.py (depends on T004)
- [ ] T008 Create the measuring command in infra/speech/app/measure.py: it reads recordings with their correct text and reports per language the right words, right languages, start times, time divided by length, and memory (research R2; depends on T006)
- [ ] T009 **Ask the user** before downloading the candidate models with infra/speech/app/download_model.py (name, source, size), and for the test recordings of research R2: read aloud by people who agreed, or openly licensed, and kept outside the repository
- [ ] T010 Run infra/speech/app/measure.py with `large-v3-turbo`, then with `large-v3` if turbo doesn't pass, and write the results, the chosen model and the hardware it needs in docs/transcripts.md (depends on T007, T008, T009)
- [ ] T011 Compare docs/transcripts.md with the limits of research R2. If no model passes, **STOP and ask the user**: better hardware, a slower target in SC-001 and SC-014, or another model. Record the result in specs/030-recording-transcripts/research.md (R2) (depends on T010)

**Checkpoint**: the model and the hardware are fixed and written down

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The tables, the repository, the access check and the settings. They cover every story, so there is one
migration.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

### Tests

- [ ] T012 [P] Entity tests: every method and refusal of data-model.md "RecordingTranscript", every row of "TranscriptStatus", ending with and without an earlier text, the waits between attempts, the last lost job, `Revision` growing, `FirstConfirmedAt` and `ReminderHandledAt` never cleared; in tests/EducationPlatform.UnitTests/Domain/Entities/RecordingTranscriptTests.cs
- [ ] T013 [P] Passage tests: text limits, trimming, line breaks and control characters, the order, the end of an added passage, the neighbor's language; in tests/EducationPlatform.UnitTests/Domain/Entities/TranscriptPassageTests.cs
- [ ] T014 [P] Access tests for each person of SC-005 and for an Admin who owns the course with the Teacher role; a student gets `NotFound` in every state but Confirmed; a recording without a transcript; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/TranscriptAccessTests.cs
- [ ] T015 [P] Settings tests for every rule of data-model.md "Settings" in tests/EducationPlatform.UnitTests/Infrastructure/Speech/TranscriptSettingsValidatorTests.cs

### Implementation

- [ ] T016 [P] Add `TranscriptStatus`, `TranscriptProblem` and `SpokenLanguage` with the values in data-model.md, in src/EducationPlatform.Domain/Enums/TranscriptStatus.cs, src/EducationPlatform.Domain/Enums/TranscriptProblem.cs and src/EducationPlatform.Domain/Enums/SpokenLanguage.cs
- [ ] T017 Create `TranscriptPassage` (made only by `RecordingTranscript`) per data-model.md `TranscriptPassage.Id`, data-model.md `TranscriptPassage.TranscriptId`, data-model.md `TranscriptPassage.Sequence`, data-model.md `TranscriptPassage.StartMs`, data-model.md `TranscriptPassage.EndMs`, data-model.md `TranscriptPassage.Language` and data-model.md `TranscriptPassage.Text`, in src/EducationPlatform.Domain/Entities/TranscriptPassage.cs (depends on T016, T013)
- [ ] T018 Create `RecordingTranscript` with the constants and methods of data-model.md "RecordingTranscript", per data-model.md `RecordingTranscript.Id`, data-model.md `RecordingTranscript.RecordingId`, data-model.md `RecordingTranscript.Status`, data-model.md `RecordingTranscript.RequestedLanguage`, data-model.md `RecordingTranscript.Revision`, data-model.md `RecordingTranscript.CreatedAt`, data-model.md `RecordingTranscript.QueuedAt`, data-model.md `RecordingTranscript.Attempts`, data-model.md `RecordingTranscript.LostJobs`, data-model.md `RecordingTranscript.NextAttemptAt`, data-model.md `RecordingTranscript.SpeechJobId`, data-model.md `RecordingTranscript.SpeechJobStartedAt`, data-model.md `RecordingTranscript.LengthMs`, data-model.md `RecordingTranscript.TextCreatedAt`, data-model.md `RecordingTranscript.LastProblem`, data-model.md `RecordingTranscript.ChangedAt`, data-model.md `RecordingTranscript.ChangedById`, data-model.md `RecordingTranscript.ConfirmedAt`, data-model.md `RecordingTranscript.ConfirmedById`, data-model.md `RecordingTranscript.FirstConfirmedAt`, data-model.md `RecordingTranscript.ReminderHandledAt` and data-model.md `RecordingTranscript.Passages`, in src/EducationPlatform.Domain/Entities/RecordingTranscript.cs (depends on T017, T012)
- [ ] T019 Add data-model.md `LiveClassroom.TranscriptPlanned` as an argument of `Create` without a default, in src/EducationPlatform.Domain/Entities/LiveClassroom.cs, and pass it in every caller under src/ and tests/ (the start handler passes false until T044); extend tests/EducationPlatform.UnitTests/Domain/Entities/LiveClassroomTests.cs
- [ ] T020 Add `RecordingTranscriptConfiguration` and `TranscriptPassageConfiguration` (keys, indexes, checks, row version, delete rules per data-model.md) in src/EducationPlatform.Infrastructure/Persistence/Configurations/RecordingTranscriptConfiguration.cs and src/EducationPlatform.Infrastructure/Persistence/Configurations/TranscriptPassageConfiguration.cs, the new column in src/EducationPlatform.Infrastructure/Persistence/Configurations/LiveClassroomConfiguration.cs, and two `DbSet`s in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs (depends on T018, T019)
- [ ] T021 Create the migration `AddRecordingTranscripts` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ and check that it only adds the two tables and the column, false for existing rows (depends on T020)
- [ ] T022 Declare `IRecordingTranscriptRepository` in src/EducationPlatform.Application/Recordings/Transcripts/Interfaces/IRecordingTranscriptRepository.cs: add, remove, get by recording with or without passages, running jobs, the next waiting ones in queue order, due reminders with their course (depends on T018)
- [ ] T023 Implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/RecordingTranscriptRepository.cs and register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T020, T022)
- [ ] T024 Integration tests: mapping, passage order, one transcript per recording, both cascades, the queue order with `NextAttemptAt`, due reminders; in tests/EducationPlatform.IntegrationTests/Recordings/TranscriptRepositoryTests.cs (depends on T021, T023)
- [ ] T025 Create `TranscriptAccess` on top of `RecordingReadAccess` (teacher, Admin, student or nobody; research R10) in src/EducationPlatform.Application/Recordings/Transcripts/Services/TranscriptAccess.cs (depends on T014, T022)
- [ ] T026 Create `TranscriptSettings` and its validator per data-model.md `Transcripts.AutoCreate`, data-model.md `Transcripts.MaxParallel`, data-model.md `Transcripts.Service:Url`, data-model.md `Transcripts.Service:ApiKey` and data-model.md `Transcripts.Service:TimeoutSeconds` in src/EducationPlatform.Infrastructure/Speech/TranscriptSettings.cs and src/EducationPlatform.Infrastructure/Speech/TranscriptSettingsValidator.cs, `TranscriptOptions` in src/EducationPlatform.Application/Recordings/Transcripts/Services/TranscriptOptions.cs, and the registration, with `TranscriptAccess`, in src/EducationPlatform.Infrastructure/Speech/TranscriptServiceCollectionExtensions.cs, called from src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T015, T023, T025)
- [ ] T027 [P] Add `TranscriptLog` with the events of data-model.md "Activity records", IDs only, in src/EducationPlatform.Application/Recordings/Transcripts/Services/TranscriptLog.cs
- [ ] T028 Add the read model `TranscriptView` in src/EducationPlatform.Application/Recordings/Transcripts/Models/TranscriptView.cs, the shared `TranscriptResponse` in src/EducationPlatform.Api/Endpoints/Recordings/DTO/TranscriptResponses.cs, and `TranscriptProblems` (one shared `NotFound` body) in src/EducationPlatform.Api/Endpoints/Recordings/TranscriptProblems.cs, per contracts/transcripts-api.md "Shapes" (depends on T016)
- [ ] T029 [P] Add the four types with the numbers of data-model.md "Notifications" in src/EducationPlatform.Domain/Enums/NotificationType.cs, leaving 14 and 15 to 029

**Checkpoint**: the solution builds; unit, architecture and integration tests pass; the migration applies

---

## Phase 3: User Story 1 - A transcript is created after the class (Priority: P1) 🎯 MVP

**Goal**: A class that started with the feature on gets a transcript. Everyone is told when joining. The teacher is
notified and can read it.

**Independent Test**: quickstart S1, S8 step 2 and S9.

### Speech service for User Story 1

- [ ] T030 [P] [US1] Contract tests with a fake engine: every status and state of contracts/speech-service.md, the key, the same job sent twice, no free slot, forgetting a job, results dropped after their time, the sound gone after success, failure and stop; in infra/speech/tests/test_service.py
- [ ] T031 [P] [US1] Create the download of segments and the sound file on the memory disk, with times from the segments' own time stamps (research R12), in infra/speech/app/sound.py
- [ ] T032 [US1] Create the HTTP service with its job list, limits and logs without text in infra/speech/app/service.py (contracts/speech-service.md; depends on T030, T031)
- [ ] T033 [US1] Complete the service `speech` in compose.yaml (port, key, limits; contracts/speech-service.md "Container"), the new variables to .env.example, and the external service to src/EducationPlatform.AppHost/AppHost.cs (depends on T032)

### Tests for User Story 1

- [ ] T034 [P] [US1] Client tests against a fake server for every answer of contracts/speech-service.md: what counts as "can't be reached", a full service, an unknown job, every broken promise, no links or text in logs; in tests/EducationPlatform.UnitTests/Infrastructure/Speech/SpeechServiceClientTests.cs
- [ ] T035 [P] [US1] Queue job tests: every row of the table in research R5, queue order, `MaxParallel`, one failing transcript doesn't stop the others, the length taken from the playlist (also when `DurationSeconds` is 0) and later times set to it, a result for a deleted recording is dropped, the teacher at that moment is notified; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ProcessTranscriptsJobTests.cs
- [ ] T036 [P] [US1] Extend the tests for starting a class (`AutoCreate` on and off), reading a classroom (true only while open), the recording result (a transcript only when planned and Ready; the existing notification unchanged) and deleting (transcript removed, running job cancelled) in tests/EducationPlatform.UnitTests/Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/LiveClassrooms/ClassroomQueryHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/Recordings/EgressResultApplierTests.cs and tests/EducationPlatform.UnitTests/Application/Recordings/DeleteRecordingCommandHandlerTests.cs; test the cancel job (asks the service to forget, tries again while it can't be reached) in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/CancelSpeechJobHandlerTests.cs
- [ ] T037 [P] [US1] Query and endpoint tests: the teacher and an Admin in every state, no passages while Creating, a student only when Confirmed and with `review` null, the same 404 body, `Cache-Control: no-store`; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/GetTranscriptQueryHandlerTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/GetTranscriptEndpointTests.cs
- [ ] T038 [P] [US1] Extend the recording query and endpoint tests: state and waiting number for staff; the same student answer for an unconfirmed transcript and for none; in tests/EducationPlatform.UnitTests/Application/Recordings/RecordingQueryHandlerTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/RecordingReaderEndpointTests.cs
- [ ] T039 [P] [US1] Reminder tests: due after 3 days, one per course with a count, never twice, also after creating again; skipped for good when the course is Archived or its teacher deactivated; no reminder for a withdrawn transcript; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/RemindWaitingTranscriptsJobTests.cs
- [ ] T040 [P] [US1] Notifier, payload and email template tests for `TranscriptReady` and `TranscriptsWaiting` in tests/EducationPlatform.UnitTests/Application/Notifications/TranscriptNotifierTests.cs and tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs

### Implementation for User Story 1

- [ ] T041 [P] [US1] Add `GetServiceUrl` to src/EducationPlatform.Application/Common/Interfaces/IFileStorage.cs and implement it with `Storage:S3:InternalServiceUrl` (data-model.md "Settings") in src/EducationPlatform.Infrastructure/Storage/S3FileStorage.cs, src/EducationPlatform.Infrastructure/Storage/AzureBlobFileStorage.cs, src/EducationPlatform.Infrastructure/Storage/StorageOptions.cs and src/EducationPlatform.Infrastructure/Storage/StorageOptionsValidator.cs; update the fake in tests/EducationPlatform.IntegrationTests/Courses/MaterialAccessTests.cs; check early that a link works inside the container (research R12)
- [ ] T042 [P] [US1] Declare `ISpeechService` (is it there, send, ask, forget) with its models in src/EducationPlatform.Application/Recordings/Transcripts/Interfaces/ISpeechService.cs, src/EducationPlatform.Application/Recordings/Transcripts/Models/SpeechJobRequest.cs, src/EducationPlatform.Application/Recordings/Transcripts/Models/SpeechJobState.cs and src/EducationPlatform.Application/Recordings/Transcripts/Models/SpeechResult.cs
- [ ] T043 [US1] Implement it in src/EducationPlatform.Infrastructure/Speech/SpeechServiceClient.cs, checking the promises of contracts/speech-service.md, and register it in src/EducationPlatform.Infrastructure/Speech/TranscriptServiceCollectionExtensions.cs (depends on T034, T042)
- [ ] T044 [P] [US1] Set `TranscriptPlanned` from `TranscriptOptions` in src/EducationPlatform.Application/CourseSessions/UseCases/Commands/StartCourseSession/StartCourseSessionCommandHandler.cs (depends on T036)
- [ ] T045 [P] [US1] Return `transcriptPlanned` only while the classroom is open in src/EducationPlatform.Application/LiveClassrooms/UseCases/Queries/GetLiveClassroom/, src/EducationPlatform.Api/Endpoints/LiveClassrooms/GetLiveClassroomEndpoint.cs and src/EducationPlatform.Api/Endpoints/LiveClassrooms/DTO/GetLiveClassroomResponse.cs (contracts/transcripts-api.md §8; depends on T036)
- [ ] T046 [P] [US1] Add the transcript in the same save when the recording becomes Ready and the class was planned, in src/EducationPlatform.Application/Recordings/Services/EgressResultApplier.cs (research R7; depends on T036)
- [ ] T047 [P] [US1] Add payloads and email models in src/EducationPlatform.Application/Notifications/Payloads/TranscriptReadyPayload.cs, src/EducationPlatform.Application/Notifications/Payloads/TranscriptsWaitingPayload.cs, src/EducationPlatform.Application/Notifications/Emails/TranscriptReadyEmail.cs and src/EducationPlatform.Application/Notifications/Emails/TranscriptsWaitingEmail.cs, and templates in three languages in src/EducationPlatform.Infrastructure/Email/Templates/TranscriptReady/ and src/EducationPlatform.Infrastructure/Email/Templates/TranscriptsWaiting/ (contracts/notifications.md)
- [ ] T048 [US1] Create `ITranscriptNotifier` and `TranscriptNotifier` in src/EducationPlatform.Application/Notifications/Interfaces/ITranscriptNotifier.cs and src/EducationPlatform.Application/Notifications/Services/TranscriptNotifier.cs, and register them in src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs (depends on T040, T047)
- [ ] T049 [US1] Create `ProcessTranscriptsJob` (research R4, R5) in src/EducationPlatform.Application/Recordings/Transcripts/Jobs/ProcessTranscriptsJob.cs and register it in src/EducationPlatform.Infrastructure/Speech/TranscriptServiceCollectionExtensions.cs (depends on T035, T041, T043, T048)
- [ ] T050 [US1] Remove the transcript in the same save and cancel a running job (data-model.md "Deleting") in src/EducationPlatform.Application/Recordings/UseCases/Commands/DeleteRecording/ and src/EducationPlatform.Application/Recordings/Transcripts/Jobs/CancelSpeechJob/, and register the job in src/EducationPlatform.Infrastructure/Speech/TranscriptServiceCollectionExtensions.cs (depends on T036, T043, T049)
- [ ] T051 [US1] Create `RemindWaitingTranscriptsJob` (research R14) in src/EducationPlatform.Application/Recordings/Transcripts/Jobs/RemindWaitingTranscriptsJob.cs and register it in src/EducationPlatform.Infrastructure/Speech/TranscriptServiceCollectionExtensions.cs (depends on T039, T048, T050)
- [ ] T052 [P] [US1] Create the `GetTranscript` query in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Queries/GetTranscript/ and its endpoint in src/EducationPlatform.Api/Endpoints/Recordings/GetTranscriptEndpoint.cs (contracts/transcripts-api.md §1; depends on T037)
- [ ] T053 [P] [US1] Add `hasTranscript`, `transcriptState` and `transcriptsWaitingForReview` by role in src/EducationPlatform.Application/Recordings/Models/RecordingListItem.cs, src/EducationPlatform.Application/Recordings/Interfaces/ISessionRecordingRepository.cs, src/EducationPlatform.Application/Recordings/UseCases/Queries/GetCourseRecordings/, src/EducationPlatform.Application/Recordings/UseCases/Queries/GetRecording/, src/EducationPlatform.Infrastructure/Persistence/Repositories/SessionRecordingRepository.cs, src/EducationPlatform.Api/Endpoints/Recordings/GetCourseRecordingsEndpoint.cs, src/EducationPlatform.Api/Endpoints/Recordings/GetRecordingEndpoint.cs and src/EducationPlatform.Api/Endpoints/Recordings/DTO/RecordingResponses.cs (contracts/transcripts-api.md §6; depends on T038)

### Frontend for User Story 1

- [ ] T054 [US1] Add the types of contracts/transcripts-api.md in frontend/education-platform-web/src/features/transcripts/types.ts, the read call in frontend/education-platform-web/src/features/transcripts/api/transcripts-api.ts and the query hook with its keys in frontend/education-platform-web/src/features/transcripts/hooks/use-transcript.ts; add the new fields in frontend/education-platform-web/src/features/recordings/types.ts and frontend/education-platform-web/src/features/classroom/types.ts (after T052, T053, T045)
- [ ] T055 [US1] Create `RecordingNotice` with its test in frontend/education-platform-web/src/features/transcripts/components/RecordingNotice.tsx, show it in frontend/education-platform-web/src/features/classroom/components/PreJoin.tsx, frontend/education-platform-web/src/pages/ClassroomPage.tsx and frontend/education-platform-web/src/pages/WatchClassroomPage.tsx, and choose the text of frontend/education-platform-web/src/features/classroom/components/RecBadge.tsx (contracts/transcripts-ui.md "Notices"; depends on T054)
- [ ] T056 [US1] Create `TranscriptStatusBadge` in frontend/education-platform-web/src/features/transcripts/components/TranscriptStatusBadge.tsx; show state and link to staff only in frontend/education-platform-web/src/features/recordings/components/RecordingRow.tsx and frontend/education-platform-web/src/pages/RecordingPage.tsx; add the transcript line to the delete dialog in frontend/education-platform-web/src/features/recordings/components/RecordingsSection.tsx (depends on T054)
- [ ] T057 [P] [US1] Create `PassageList` (time buttons, `lang` on each passage, quick with 3,000 passages) with its test in frontend/education-platform-web/src/features/transcripts/components/PassageList.tsx (research R17; after T054)
- [ ] T058 [P] [US1] Let a page jump to a time and follow the position, in frontend/education-platform-web/src/features/recordings/components/RecordingPlayer.tsx with tests in frontend/education-platform-web/src/features/recordings/components/RecordingPlayer.test.tsx
- [ ] T059 [US1] Create `TranscriptReviewPage` to read only, with the states Creating and Waiting for review, in frontend/education-platform-web/src/pages/TranscriptReviewPage.tsx, and its route for Teacher and Admin in frontend/education-platform-web/src/App.tsx (depends on T057, T058, T056)
- [ ] T060 [P] [US1] Add `TranscriptReady` and `TranscriptsWaiting` with tests in frontend/education-platform-web/src/features/notifications/{types,notification-text,notification-target,notification-icons}.ts, and refresh recordings and transcripts when a transcript notification arrives, in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.tsx (contracts/notifications.md)
- [ ] T061 [US1] Add the keys of this story and the new enroll text to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T055, T056, T059, T060)

**Checkpoint**: quickstart S1, S8 step 2 and S9 pass. Students see nothing of it but the notices

---

## Phase 4: User Story 2 - The teacher reviews, corrects and confirms (Priority: P1) 🎯 MVP

**Goal**: The teacher corrects, adds and removes passages, saves, and confirms.

**Independent Test**: quickstart S2.

### Tests for User Story 2

- [ ] T062 [P] [US2] Tests for applying changes: an ID twice or unknown, a time after the end, the neighbor's language and a missing one, the passage limit, removing the last one; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/TranscriptChangeApplierTests.cs
- [ ] T063 [P] [US2] `SaveTranscript` handler, validator and endpoint tests (success and every error of contracts/transcripts-api.md §2; an Admin gets `Forbidden`) in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/SaveTranscriptCommandHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/SaveTranscriptCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/SaveTranscriptEndpointTests.cs
- [ ] T064 [P] [US2] `ConfirmTranscript` handler, validator and endpoint tests (changes and confirmation in one save; every error of §3; who and when recorded, without text) in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ConfirmTranscriptCommandHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ConfirmTranscriptCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/ConfirmTranscriptEndpointTests.cs
- [ ] T065 [P] [US2] Integration tests: two saves at once, a save against a delete, a confirmation against a delete, each with exactly one winner; in tests/EducationPlatform.IntegrationTests/Recordings/TranscriptConcurrencyTests.cs
- [ ] T066 [P] [US2] Draft tests: corrected, removed, undone and added passages, the body they make, a background refresh keeps the draft; in frontend/education-platform-web/src/features/transcripts/hooks/use-transcript-draft.test.ts

### Implementation for User Story 2

- [ ] T067 [US2] Create `TranscriptChanges` and `TranscriptChangeApplier`, shared by both commands, in src/EducationPlatform.Application/Recordings/Transcripts/Models/TranscriptChanges.cs and src/EducationPlatform.Application/Recordings/Transcripts/Services/TranscriptChangeApplier.cs (research R9; depends on T062)
- [ ] T068 [P] [US2] Create the `SaveTranscript` use case in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Commands/SaveTranscript/ and its endpoint in src/EducationPlatform.Api/Endpoints/Recordings/SaveTranscriptEndpoint.cs (contracts/transcripts-api.md §2; depends on T067, T063)
- [ ] T069 [P] [US2] Create the `ConfirmTranscript` use case in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Commands/ConfirmTranscript/ and its endpoint in src/EducationPlatform.Api/Endpoints/Recordings/ConfirmTranscriptEndpoint.cs (contracts/transcripts-api.md §3; depends on T067, T064)

### Frontend for User Story 2

- [ ] T070 [P] [US2] Change frontend/education-platform-web/src/main.tsx from `BrowserRouter` to `createBrowserRouter` with the whole `App` as its one route (research R18); check sign-in, Back, `?tab=` links and the existing tests
- [ ] T071 [P] [US2] Create reading and writing of `m:ss` and `h:mm:ss` in frontend/education-platform-web/src/features/transcripts/passage-time.ts with its test; reuse frontend/education-platform-web/src/features/questions/recording-time.ts where it fits
- [ ] T072 [US2] Add the save and confirm calls in frontend/education-platform-web/src/features/transcripts/api/transcripts-api.ts, the mutations in frontend/education-platform-web/src/features/transcripts/hooks/use-transcript-mutations.ts and the error texts in frontend/education-platform-web/src/features/transcripts/transcript-errors.ts (contracts/transcripts-ui.md "Failures"; after T068, T069)
- [ ] T073 [US2] Create the draft hook in frontend/education-platform-web/src/features/transcripts/hooks/use-transcript-draft.ts (depends on T066, T071)
- [ ] T074 [US2] Create `PassageEditor` and `AddPassageForm` with tests in frontend/education-platform-web/src/features/transcripts/components/PassageEditor.tsx and frontend/education-platform-web/src/features/transcripts/components/AddPassageForm.tsx (depends on T073)
- [ ] T075 [P] [US2] Create `ConfirmTranscriptDialog` in frontend/education-platform-web/src/features/transcripts/components/ConfirmTranscriptDialog.tsx
- [ ] T076 [US2] Add editing, adding, Save, Confirm, "Load the latest" and the warning on leaving to frontend/education-platform-web/src/pages/TranscriptReviewPage.tsx, and show a Confirmed transcript to read only with its state, with tests by role, state and course status in frontend/education-platform-web/src/pages/TranscriptReviewPage.test.tsx (contracts/transcripts-ui.md "Review page"; depends on T070, T072, T074, T075)
- [ ] T077 [P] [US2] Show the number waiting for review on the Recordings tab, hidden at 0, in frontend/education-platform-web/src/features/courses/components/CourseManagementView.tsx with its test in frontend/education-platform-web/src/features/courses/components/CourseManagementView.test.tsx
- [ ] T078 [US2] Add the keys of this story to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T076, T077)

**Checkpoint**: quickstart S2 passes. Keep `Transcripts:AutoCreate` off for real classes: nothing can be
withdrawn yet

---

## Phase 5: User Story 3 - Enrolled students read the confirmed transcript (Priority: P1) 🎯 MVP

**Goal**: Students are notified, read the text beside the video, jump by passage, and turn on subtitles.

**Independent Test**: quickstart S3, and S7 for the routes that exist.

### Tests for User Story 3

- [ ] T079 [P] [US3] Table test: each person of SC-005 calls every transcript operation in every state and reads the recordings list and details; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/TranscriptPrivacyTests.cs
- [ ] T080 [P] [US3] Tests for `TranscriptAvailable`: only the first confirmation, also after creating again, combining per course, no transcript text; its email job: no longer enrolled, withdrawn again, preference off; in tests/EducationPlatform.UnitTests/Application/Notifications/TranscriptNotifierTests.cs, tests/EducationPlatform.UnitTests/Application/Notifications/SendTranscriptAvailableEmailJobHandlerTests.cs and tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs
- [ ] T081 [P] [US3] Subtitle tests for every rule of contracts/transcripts-ui.md "Subtitle parts", with an added passage inside another and two that start together; in frontend/education-platform-web/src/features/transcripts/subtitle-cues.test.ts

### Implementation for User Story 3

- [ ] T082 [P] [US3] Add the payload, email model and templates in src/EducationPlatform.Application/Notifications/Payloads/TranscriptAvailablePayload.cs, src/EducationPlatform.Application/Notifications/Emails/TranscriptAvailableEmail.cs and src/EducationPlatform.Infrastructure/Email/Templates/TranscriptAvailable/
- [ ] T083 [US3] Create `SendTranscriptAvailableEmailJob` in src/EducationPlatform.Application/Notifications/Jobs/SendTranscriptAvailableEmail/, add the type to src/EducationPlatform.Application/Notifications/Services/TranscriptNotifier.cs, and register the job in src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs (depends on T080, T082)
- [ ] T084 [US3] Notify students on the first confirmation, in the same save, in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Commands/ConfirmTranscript/ConfirmTranscriptCommandHandler.cs; extend tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ConfirmTranscriptCommandHandlerTests.cs (depends on T083)

### Frontend for User Story 3

- [ ] T085 [P] [US3] Create the subtitle parts in frontend/education-platform-web/src/features/transcripts/subtitle-cues.ts (depends on T081)
- [ ] T086 [US3] Create `use-subtitles` in frontend/education-platform-web/src/features/transcripts/hooks/use-subtitles.ts and the switch in frontend/education-platform-web/src/features/transcripts/components/SubtitlesToggle.tsx, with tests; expose the video element in frontend/education-platform-web/src/features/recordings/components/RecordingPlayer.tsx without loading the recording again (research R16; depends on T085)
- [ ] T087 [P] [US3] Create `TranscriptPanel` (note, marked passage, staying in view, "Back to the current passage") with its test in frontend/education-platform-web/src/features/transcripts/components/TranscriptPanel.tsx
- [ ] T088 [US3] Add the Transcript and Chat tabs, `?panel=`, subtitles and the small-screen layout to frontend/education-platform-web/src/pages/RecordingPage.tsx; test in frontend/education-platform-web/src/pages/RecordingPage.test.tsx that a student without a confirmed transcript sees and requests nothing new (depends on T086, T087)
- [ ] T089 [P] [US3] Show "Transcript" to students on recordings that have one in frontend/education-platform-web/src/features/recordings/components/RecordingRow.tsx, with tests in frontend/education-platform-web/src/features/recordings/components/RecordingsSection.test.tsx
- [ ] T090 [P] [US3] Add `TranscriptAvailable` with tests in frontend/education-platform-web/src/features/notifications/{types,notification-text,notification-target,notification-icons}.ts
- [ ] T091 [US3] Add the keys of this story to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T088, T089, T090)

**Checkpoint**: quickstart S3 passes, and S7 for reading, saving and confirming

---

## Phase 6: User Story 4 - Changing a confirmed transcript (Priority: P2)

**Goal**: The teacher corrects a confirmed transcript. The teacher or an Admin hides it.

**Independent Test**: quickstart S4 and S8 step 1.

### Tests for User Story 4

- [ ] T092 [P] [US4] `WithdrawTranscript` handler and endpoint tests (teacher, Admin, student; Archived course allowed; every error of contracts/transcripts-api.md §4; the second try; who recorded) in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/WithdrawTranscriptCommandHandlerTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/WithdrawTranscriptEndpointTests.cs; add it to tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/TranscriptPrivacyTests.cs
- [ ] T093 [P] [US4] Extend the save and confirm tests: correcting a Confirmed transcript notifies nobody and can't remove the last passage; confirming again after a withdrawal notifies nobody; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/SaveTranscriptCommandHandlerTests.cs and tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ConfirmTranscriptCommandHandlerTests.cs, and fix what they find

### Implementation for User Story 4

- [ ] T094 [US4] Create the `WithdrawTranscript` use case in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Commands/WithdrawTranscript/ and its endpoint in src/EducationPlatform.Api/Endpoints/Recordings/WithdrawTranscriptEndpoint.cs (contracts/transcripts-api.md §4; depends on T092)
- [ ] T095 [US4] Add the call and mutation in frontend/education-platform-web/src/features/transcripts/api/transcripts-api.ts and frontend/education-platform-web/src/features/transcripts/hooks/use-transcript-mutations.ts, and `WithdrawDialog` in frontend/education-platform-web/src/features/transcripts/components/WithdrawDialog.tsx (after T094)
- [ ] T096 [US4] Add the actions of the Confirmed state to frontend/education-platform-web/src/pages/TranscriptReviewPage.tsx ("Save changes for students", Withdraw, and the view with Withdraw only for an Admin and in an Archived course); extend frontend/education-platform-web/src/pages/TranscriptReviewPage.test.tsx (depends on T095)
- [ ] T097 [US4] Add the keys of this story to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T096)

**Checkpoint**: quickstart S4 and S8 pass. The feature can be turned on from here

---

## Phase 7: User Story 5 - When the transcript can't be created or is wrong (Priority: P2)

**Goal**: The teacher sees a failure and creates the transcript again, in a chosen language if needed. The operator sees
when the service is down.

**Independent Test**: quickstart S5.

### Tests for User Story 5

- [ ] T098 [P] [US5] `CreateTranscriptAgain` handler, validator and endpoint tests (every error of contracts/transcripts-api.md §5; the earlier text is kept until a new one exists) in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/CreateTranscriptAgainCommandHandlerTests.cs, tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/CreateTranscriptAgainCommandValidatorTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Recordings/CreateTranscriptAgainEndpointTests.cs; add it to tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/TranscriptPrivacyTests.cs
- [ ] T099 [P] [US5] Extend the tests of the queue job and the notifier: one `TranscriptFailed`, with and without an earlier text; none for no speech or while the service is down; going down and coming back recorded once each; in tests/EducationPlatform.UnitTests/Application/Recordings/Transcripts/ProcessTranscriptsJobTests.cs, tests/EducationPlatform.UnitTests/Application/Notifications/TranscriptNotifierTests.cs and tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs
- [ ] T100 [P] [US5] Health check tests (ready, loading, no answer, registered only with an address) in tests/EducationPlatform.UnitTests/Infrastructure/Speech/SpeechServiceHealthCheckTests.cs

### Implementation for User Story 5

- [ ] T101 [P] [US5] Create the `CreateTranscriptAgain` use case in src/EducationPlatform.Application/Recordings/Transcripts/UseCases/Commands/CreateTranscriptAgain/ and its endpoint in src/EducationPlatform.Api/Endpoints/Recordings/CreateTranscriptAgainEndpoint.cs (contracts/transcripts-api.md §5; depends on T098)
- [ ] T102 [P] [US5] Add the payload, email model and templates in src/EducationPlatform.Application/Notifications/Payloads/TranscriptFailedPayload.cs, src/EducationPlatform.Application/Notifications/Emails/TranscriptFailedEmail.cs and src/EducationPlatform.Infrastructure/Email/Templates/TranscriptFailed/, and the type in src/EducationPlatform.Application/Notifications/Services/TranscriptNotifier.cs
- [ ] T103 [US5] Notify on the last failure, and record the service going down and coming back, in src/EducationPlatform.Application/Recordings/Transcripts/Jobs/ProcessTranscriptsJob.cs (research R6, R14; depends on T099, T102)
- [ ] T104 [P] [US5] Create the health check `speech` in src/EducationPlatform.Infrastructure/HealthChecks/SpeechServiceHealthCheck.cs and register it in src/EducationPlatform.Infrastructure/DependencyInjection.cs (research R6; depends on T100)

### Frontend for User Story 5

- [ ] T105 [US5] Add the call and mutation in frontend/education-platform-web/src/features/transcripts/api/transcripts-api.ts and frontend/education-platform-web/src/features/transcripts/hooks/use-transcript-mutations.ts, and `CreateAgainDialog` with the language choice and the warning in frontend/education-platform-web/src/features/transcripts/components/CreateAgainDialog.tsx (after T101)
- [ ] T106 [US5] Add Failed, No speech found, Create again and the message after a failed new attempt to frontend/education-platform-web/src/pages/TranscriptReviewPage.tsx, and "Try again" to frontend/education-platform-web/src/features/recordings/components/RecordingRow.tsx; extend frontend/education-platform-web/src/pages/TranscriptReviewPage.test.tsx (depends on T105)
- [ ] T107 [P] [US5] Add `TranscriptFailed` with tests in frontend/education-platform-web/src/features/notifications/{types,notification-text,notification-target,notification-icons}.ts
- [ ] T108 [US5] Add the keys of this story to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T106, T107)

**Checkpoint**: quickstart S5 passes

---

## Phase 8: User Story 6 - Finding words in a transcript (Priority: P3)

**Goal**: A reader finds a word and steps through its places.

**Independent Test**: quickstart S6.

### Tests for User Story 6

- [ ] T109 [US6] Search tests: letter case, Romanian diacritics in both ways of writing them, Russian letters, positions mapped back to the original text, no match; in frontend/education-platform-web/src/features/transcripts/transcript-search.test.ts

### Implementation for User Story 6

- [ ] T110 [US6] Create the search in frontend/education-platform-web/src/features/transcripts/transcript-search.ts (research R17; depends on T109)
- [ ] T111 [US6] Create `TranscriptSearch` with its test in frontend/education-platform-web/src/features/transcripts/components/TranscriptSearch.tsx and mark matches in frontend/education-platform-web/src/features/transcripts/components/PassageList.tsx (contracts/transcripts-ui.md "Search"; depends on T110)
- [ ] T112 [US6] Use it in frontend/education-platform-web/src/features/transcripts/components/TranscriptPanel.tsx and, on the text as edited, in frontend/education-platform-web/src/pages/TranscriptReviewPage.tsx (depends on T111)
- [ ] T113 [US6] Add the keys of this story to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (after T112)

**Checkpoint**: quickstart S6 passes; all user stories work

---

## Phase 9: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution

- [ ] T114 `dotnet format EducationPlatform.slnx --verify-no-changes` (pre-commit gate)
- [ ] T115 `dotnet build EducationPlatform.slnx`, unit tests and integration tests (pre-push gate)
- [ ] T116 Architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj`
- [ ] T117 [P] `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web
- [ ] T118 [P] Run the tests in infra/speech/tests/ in the speech container
- [ ] T119 [P] Check that every new key exists in en, ro and ru with its plural forms in frontend/education-platform-web/src/i18n/locales/
- [ ] T120 [P] Finish docs/transcripts.md (starting, model download, settings, key, hardware, limiting its network in production, turning it on and off, changing the model) and link it from docs/session-recordings.md, with the deletion rule
- [ ] T121 [P] Point to 030 in the earlier specs it changes: specs/013-session-recordings/spec.md (transcripts were out of scope), specs/017-live-classroom-screen/spec.md (notice on joining), specs/007-course-management-ui/spec.md and specs/021-student-course-view/spec.md (Recordings tab)
- [ ] T122 Run `graphify update .` to bring graphify-out/ up to date
- [ ] T123 Measure with the real service: a 4-hour recording (SC-001, SC-011), and three 1-hour recordings together while a live class runs (SC-010, SC-014); add the numbers to docs/transcripts.md
- [ ] T124 Run specs/030-recording-transcripts/quickstart.md S1 to S11 against the running stack, including all five routes (S7), the search for the marker text (S10) and the screen reader check (S11)
- [ ] T125 **Ask the user** before turning on `Transcripts:AutoCreate` for real classes, after T123 and T124 passed on that hardware, as docs/transcripts.md describes

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup and the Speech Trial (Phase 1)**: no dependencies. T011 BLOCKS everything after it
- **Foundational (Phase 2)**: depends on Phase 1; BLOCKS all user stories
- **US1 (Phase 3)**: depends on Foundational
- **US2 (Phase 4)**: depends on US1 (its page and its transcripts)
- **US3 (Phase 5)**: depends on US2 (only a confirmed transcript is readable)
- **US4 (Phase 6)**: its backend needs only US2; checking what students see needs US3
- **US5 (Phase 7)**: depends on US1; its frontend comes after US4, because both change the review page
- **US6 (Phase 8)**: depends on US2 (the review page) and US3 (the panel)
- **Polish (Phase 9)**: depends on all stories

```text
Setup + trial → Foundational → US1 → US2 → US3 → US4 → can be turned on
                                │           │     └──→ US5 frontend
                                │           └──→ US6
                                └──→ US5 backend
```

These files are changed by several stories, so their tasks go one story after another: `TranscriptReviewPage.tsx`,
`transcripts-api.ts`, `use-transcript-mutations.ts`, `TranscriptNotifier.cs`, `ProcessTranscriptsJob.cs`,
`TranscriptServiceCollectionExtensions.cs`, the four notification files and the three translation files.

### Within Each User Story

- Tests written first and failing before implementation
- Speech service → Domain → Application → Infrastructure → Api endpoint → Frontend

### Parallel Opportunities

- Phase 1: T004 with T005; then T007 beside T006
- Phase 2: T012 to T015; then T027 and T029 beside the entities
- US1: the speech service (T030 to T033) beside the backend; T034 to T040; then the marked
  ones from T041 to T053; then T057, T058 and T060
- US2: T062 to T066; T068 with T069; T070, T071, T075 and T077
- US3: T079 to T081; then T082, T085, T087, T089 and T090
- US4: T092 with T093
- US5: T098 to T100; then T101, T102, T104 and T107
- US6: goes in order

### Parallel Example: User Story 1

```text
Task: "T031 Download segments and make the sound file"
Task: "T042 Declare ISpeechService"
Task: "T052 Create the GetTranscript query"
Task: "T053 Add transcript fields to the recordings list"
```

### Parallel Example: User Story 2

```text
Task: "T068 Create the SaveTranscript use case"
Task: "T069 Create the ConfirmTranscript use case"
Task: "T070 Change main.tsx to createBrowserRouter"
```

### Parallel Example: User Story 5

```text
Task: "T101 Create the CreateTranscriptAgain use case"
Task: "T102 Add the payload and email of TranscriptFailed"
Task: "T104 Create the health check"
```

---

## Implementation Strategy

### MVP First (User Stories 1 to 3)

1. Phase 1: the trial. **STOP** if no model passes
2. Phase 2: Foundational
3. Phases 3 to 5: created, reviewed, read by students
4. **STOP and VALIDATE**: quickstart S1, S2, S3 and S7

US1 alone gives the teacher a text to read; the request needs all three. Real classes get transcripts only after US4,
because hiding a transcript must work before the first student reads one.

### Incremental Delivery

1. US1 → the teacher gets a transcript
2. US2 → corrected and confirmed
3. US3 → students read it, with subtitles (MVP)
4. US4 → corrections afterwards and withdrawing
5. US5 → failures and creating again
6. US6 → search
7. Polish, then turning it on

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Backend owns the contract: the DTOs and endpoints of a story land before its frontend calls
- Work on a `feature/recording_transcripts` branch
- Avoid: `CourseContentAccess.ForChangeAsync` or `canManageCourse` for transcripts (they let Admins edit), transcript
  text in logs, notifications or job arguments, real classes as test material, business logic in endpoints, throwing for
  expected failures, reading the clock directly
