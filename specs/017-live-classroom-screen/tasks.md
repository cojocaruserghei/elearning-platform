# Tasks: Live Classroom Screen

**Input**: Design documents from `/specs/017-live-classroom-screen/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: Included. The constitution (VI) expects unit tests for new and changed handlers, validators and
hub methods, and research R11 lists the frontend tests.

**Organization**: One phase per user story. Phases follow the plan's delivery order: US1 and US2 (P1),
then US4 before US3 (both P2, US4 first because students must be able to join before sharing is worth
testing), then US5 (P3).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an unfinished task)
- **[Story]**: The user story the task belongs to (US1–US5)

## Path Conventions

- Backend: `src/EducationPlatform.{Domain,Application,Infrastructure,Api}/`, tests in `tests/EducationPlatform.UnitTests/`
- Frontend: `frontend/education-platform-web/src/` (written `web/` below)
- New .cs files: run `dotnet format whitespace EducationPlatform.slnx` after creating them (CRLF)
- Frontend style: 4-space indent, no semicolons, single quotes
- Never log join tokens, LiveKit URLs, hub access tokens or message contents (plan Constraints)

## Commands

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: Add the SignalR client and confirm the baseline builds.

- [X] T001 Add `@microsoft/signalr` 8 to `dependencies` in `frontend/education-platform-web/package.json` and update `package-lock.json` with `npm install` (research R1; plan Complexity Tracking)
- [X] T002 Run the backend and frontend commands above on the unchanged tree and note any failure that existed before 017 in `specs/017-live-classroom-screen/tasks.md` under Notes

---

## Phase 2: Foundational (blocking prerequisites)

**Purpose**: The classroom client pieces every story uses: types, HTTP calls, hub connection, event
reducer, route and page shell.

**⚠️ CRITICAL**: No user story work starts until this phase is complete.

- [X] T003 [P] Create `web/features/classroom/types.ts` with `JoinClassroomResponse`, `ClassroomDetails`, `ClassroomChatMessage` (with optional `sharedMaterial`), `SharedMaterialCard`, `ClassroomParticipant`, `RaisedHand` and `ClassroomConnectionState` matching contracts/classroom-hub.md and contracts/sessions-and-chat-api.md
- [X] T004 [P] Create `web/features/classroom/api/classroom-api.ts` with `joinClassroom(classroomId)` (`POST /api/classrooms/{id}/join`), `getClassroom(classroomId)` and `getClassroomMessages(classroomId, page, pageSize)` through `web/lib/api-client.ts`; never log the access token (contracts/sessions-and-chat-api.md)
- [X] T005 [P] Create `web/features/classroom/hub/classroom-hub.ts`: builds a `HubConnection` to `${VITE_API_BASE_URL}/hubs/classrooms/{classroomId}` with `accessTokenFactory` from the existing auth token source, automatic reconnect (0, 2, 5, 10, 10 s… up to 30 s), typed `on*` subscriptions for every server event and typed invokers for `SendMessage`, `ShareMaterial`, `RaiseHand`, `LowerHand`, `LowerParticipantHand`, `AllowParticipant`, `RemoveParticipant` (contracts/classroom-hub.md; research R1)
- [X] T006 [P] Create the pure reducer `web/features/classroom/hub/classroom-state.ts` that folds hub events into `{ messages, participants, raisedHands, allowedIds, isRecording, closed, removed, connection }`: history replaces messages (deduplicated by id), `MessageReceived` appends in order, `SharedMaterialUpdated` updates matching cards, `ParticipantRemoved` for the current user sets `removed`, `ClassroomClosed` sets `closed` (contracts/classroom-hub.md; research R8)
- [X] T007 [P] Write `web/features/classroom/hub/classroom-state.test.ts` covering each event in T006, duplicate messages after reconnect, and removal of the current user versus another participant
- [X] T008 Create `web/features/classroom/hooks/use-classroom-connection.ts`: starts the hub from T005 once the join succeeded, dispatches events into the T006 reducer, exposes connection state (Connecting, Reconnecting, Connected, Lost) and a `retry()`, and stops the connection on unmount (research R8)
- [X] T009 Create the page shell `web/pages/ClassroomPage.tsx` reading `:classroomId`, loading `getClassroom` with TanStack Query, and rendering `ClassroomStatus` for loading, no access (403), closed or removed (409) states; add the signed-in route `/classrooms/:classroomId` in `web/App.tsx` (contracts/classroom-ui.md Routes; research R3)
- [X] T010 [P] Create `web/features/classroom/components/ClassroomStatus.tsx` with the states Connecting, Reconnecting…, Connection lost (Retry), This session has ended (Back to course), You were removed (Back to course), You joined from another tab, No access (contracts/classroom-ui.md States)
- [X] T011 Change `classroomPath` in `web/features/schedule/classroom-link.ts` to return `/classrooms/{classroomId}` and update `web/features/schedule/classroom-link.test.ts` (research R3)

**Checkpoint**: `/classrooms/<id>` loads the header data and shows the right status for closed or forbidden classrooms; reducer tests pass.

---

## Phase 3: User Story 1 - Teacher joins the session they started and goes live (Priority: P1) 🎯 MVP

**Goal**: After starting a session the teacher sees Join session, previews devices, enters the room and
publishes camera, microphone and screen share, with a REC badge, Leave and Finish.

**Independent Test**: quickstart S1. Start a session as teacher1, choose Join session, enter with camera
on, share the screen, leave and rejoin; a second user joining through the API sees the tracks.

### Tests for User Story 1

- [X] T012 [P] [US1] Add tests to `tests/EducationPlatform.UnitTests/Application/CourseSessions/GetCourseSessionsQueryHandlerTests.cs` asserting `ClassroomId` is null before start and set for Live and Completed sessions
- [X] T013 [P] [US1] Write `web/features/classroom/tile-order.test.ts`: screen share first, then the teacher, then others by join time; pages of 9 tiles (contracts/classroom-ui.md In the room)

### Implementation for User Story 1

- [X] T014 [US1] Add `ClassroomId` to the course session list read model and fill it from the session's classroom (open or closed) in `src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetCourseSessions/` and `src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs` per data-model.md `Course session list item.ClassroomId`
- [X] T015 [US1] Add `classroomId` to `src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/GetCourseSessionsResponse.cs` and map it in `GetCourseSessionsEndpoint.cs` (contracts/sessions-and-chat-api.md)
- [X] T016 [P] [US1] Add `classroomId: string | null` to the session type in `web/features/course-sessions/types.ts`
- [X] T017 [P] [US1] Create `web/features/classroom/tile-order.ts` used by the video grid (passes T013)
- [X] T018 [P] [US1] Create `web/features/classroom/hooks/use-device-preview.ts`: lists cameras and microphones, opens a local preview track, reports a microphone level, and maps `NotAllowedError`, `NotReadableError` and `NotFoundError` to access refused, device busy and no device (research R2)
- [X] T019 [US1] Create `web/features/classroom/components/PreJoin.tsx` with camera preview, microphone meter, device pickers, camera and microphone toggles, the three device messages and "Enter classroom"; entering stays possible without devices (FR-003; contracts/classroom-ui.md Pre-join)
- [X] T020 [P] [US1] Create `web/features/classroom/hooks/use-livekit-room.ts`: connects a `livekit-client` `Room` (`adaptiveStream` and `dynacast` on, simulcast for the camera) with `serverUrl` and `accessToken` from the join response, subscribes to video only for tiles on the current page (SC-004; research R2), publishes the chosen devices when `canPublishMedia`, toggles camera, microphone and screen share, exposes remote tracks and active speakers, handles `AudioPlaybackStatusChanged` ("Turn on sound"), reconnects, and disconnects on leave or unmount (FR-004, FR-005, FR-008; research R2)
- [X] T021 [P] [US1] Create `web/features/classroom/components/TrackTile.tsx` (video or avatar, name label, muted indicator) and `web/features/classroom/components/VideoGrid.tsx` (ordered by `tile-order.ts`, up to 9 tiles with paging)
- [X] T022 [P] [US1] Create `web/features/classroom/components/RecBadge.tsx` driven by `isRecording` from the classroom details and `RecordingStateChanged` (FR-006)
- [X] T023 [US1] Create `web/features/classroom/components/ControlBar.tsx` with camera, microphone and screen share buttons, Leave, and on narrow screens the chat and participants toggles (contracts/classroom-ui.md Control bar)
- [X] T024 [US1] Assemble the room in `web/pages/ClassroomPage.tsx`: pre-join, then join call, LiveKit room and hub connection; header with course and session titles, running time, REC badge, participant count, Leave; Finish session for the teacher with the 016 warning dialog, calling the existing complete endpoint and ignoring a repeat response from a tab that already finished it (FR-006, FR-007)
- [X] T025 [US1] Handle two tabs in `web/pages/ClassroomPage.tsx`: when LiveKit disconnects with `DuplicateIdentity`, stop the hub connection too and show "You joined from another tab" with a "Use this tab" action that joins again and restarts both connections (research R8)
- [X] T026 [US1] Show Join session on Live sessions with a `classroomId` in `web/features/course-sessions/components/SessionsTab.tsx`, linking to `classroomPath(classroomId)`; refresh after Start so the button appears without reloading (FR-001, FR-002; contracts/classroom-ui.md Entry points)
- [X] T027 [US1] Redirect Admins who are not the course's teacher from `/classrooms/:classroomId` to `/live-classes/:classroomId/watch` in `web/pages/ClassroomPage.tsx` when 016's route exists; otherwise show No access (contracts/classroom-ui.md Routes)

**Checkpoint**: quickstart S1 passes; the teacher is live and another participant sees and hears them.

---

## Phase 4: User Story 2 - Chat in real time (Priority: P1)

**Goal**: Everyone in the room chats in real time; earlier messages load on entry; the chat turns
read-only when the session ends; View chat shows a finished session's messages.

**Independent Test**: quickstart S2 and S6. Exchange messages between two users, send a 2,001-character
message, reload, drop the API for 10 s, finish the session, then open View chat.

### Tests for User Story 2

- [X] T028 [P] [US2] Add tests to `tests/EducationPlatform.UnitTests/Application/CourseSessions/GetCourseSessionsQueryHandlerTests.cs` asserting `HasChat` is true only when the classroom has a message

### Implementation for User Story 2

- [X] T029 [US2] Add `HasChat` to the course session list read model in `src/EducationPlatform.Application/CourseSessions/UseCases/Queries/GetCourseSessions/` and compute it with an `EXISTS` on `ClassroomMessages` in `src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseSessionRepository.cs` per data-model.md `Course session list item.HasChat`
- [X] T030 [US2] Add `hasChat` to `src/EducationPlatform.Api/Endpoints/CourseSessions/DTO/GetCourseSessionsResponse.cs` and map it in `GetCourseSessionsEndpoint.cs`; add `hasChat: boolean` to `web/features/course-sessions/types.ts`
- [X] T031 [US2] Create `web/features/classroom/components/ChatPanel.tsx`: messages with sender and time, a "New messages" marker when scrolled up, an input with a 2,000-character counter that refuses empty or longer text and keeps it, sending through `SendMessage` and keeping the text when the hub returns an error, read-only once `closed` (FR-009, FR-010, FR-011; contracts/classroom-ui.md Chat panel)
- [X] T032 [US2] Add the chat panel to `web/pages/ClassroomPage.tsx` beside the stage (a toggled drawer on narrow screens); on reconnect the hub resends history and the reducer merges it (FR-008, SC-006)
- [X] T033 [US2] Create the read-only `web/pages/SessionChatPage.tsx` for `/classrooms/:classroomId/chat`: course and session titles and date, messages paged oldest first through `getClassroomMessages`, no input; register the route in `web/App.tsx` (FR-011a; research R7; contracts/classroom-ui.md Session chat page)
- [X] T034 [US2] Show View chat on Completed sessions with a `classroomId` and `hasChat` in `web/features/course-sessions/components/SessionsTab.tsx` (contracts/sessions-and-chat-api.md)

**Checkpoint**: quickstart S2 and S6 steps 1 and 3 pass for the teacher (student steps follow in US4).

---

## Phase 5: User Story 4 - Students join the live session (Priority: P2)

**Goal**: Actively enrolled students are told the session is live, join from the course page or
Schedule, see and hear the teacher, raise a hand, and publish only while allowed; withdrawn or removed
students lose access at once.

**Independent Test**: quickstart S3 and S6 step 2. Start a session, check student1's bell, join as
student1 and student3, raise a hand, allow and stop, withdraw student2 during the session.

### Tests for User Story 4

- [X] T035 [P] [US4] Add tests to `tests/EducationPlatform.UnitTests/Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs`: one `SessionStarted` request to Active enrollments only, in-app only, dedup key `session-started:<sessionId>`, payload with `classroomId`; none when there are no students (contracts/session-started-notification.md)
- [X] T036 [P] [US4] Add tests to `tests/EducationPlatform.UnitTests/Application/Enrollments/WithdrawEnrollmentCommandHandlerTests.cs` and `RemoveStudentFromCourseCommandHandlerTests.cs` asserting that for each Open classroom of the course the student gets a hub eviction (`IClassroomEvictionChannel.PublishAsync`) and is removed from the LiveKit room (`ILiveKitRoomService.RemoveParticipantAsync`), that nothing happens when no classroom is open, and that a student not in the room causes no error (research R6)
- [X] T037 [P] [US4] Add cases to `web/features/notifications/notification-text.test.ts` and `notification-target.test.ts` for `SessionStarted` (text with session and course titles; target `/classrooms/{classroomId}`)

### Implementation for User Story 4

- [X] T038 [US4] Add `SessionStarted = 10` to `src/EducationPlatform.Domain/Enums/NotificationType.cs` per data-model.md `NotificationType.SessionStarted`, and mark it in-app only wherever the notification channels are mapped
- [X] T039 [US4] Publish the `SessionStarted` `NotificationRequest` to Active enrollments in the same save in `src/EducationPlatform.Application/CourseSessions/UseCases/Commands/StartCourseSession/StartCourseSessionCommandHandler.cs` (FR-016a; contracts/session-started-notification.md)
- [X] T040 [US4] Add `GetOpenByCourseIdAsync(courseId)` to `src/EducationPlatform.Application/LiveClassrooms/Interfaces/ILiveClassroomRepository.cs` and implement it in `src/EducationPlatform.Infrastructure/Persistence/Repositories/LiveClassroomRepository.cs`; then, after saving, in `src/EducationPlatform.Application/Enrollments/UseCases/Commands/WithdrawEnrollment/WithdrawEnrollmentCommandHandler.cs` and `RemoveStudentFromCourse/RemoveStudentFromCourseCommandHandler.cs`, for each Open classroom publish the eviction through `IClassroomEvictionChannel` and remove the student from the LiveKit room through `ILiveKitRoomService.RemoveParticipantAsync`, treating "not in the room" as success (passes T036; research R6)
- [X] T041 [P] [US4] Add `SessionStarted` text to `web/features/notifications/notification-text.ts` and its target to `web/features/notifications/notification-target.ts` (passes T037)
- [X] T042 [P] [US4] Show Join session (Live with `classroomId`) and View chat (Completed with `classroomId` and `hasChat`) for Active students in `web/features/courses/components/CourseStudentView.tsx` (FR-016; contracts/classroom-ui.md Entry points)
- [X] T043 [US4] Make publishing follow permission in `web/features/classroom/hooks/use-livekit-room.ts` and `ControlBar.tsx`: students start with toggles disabled and "Ask the teacher to allow you"; on `ParticipantAllowed` for the current user enable them; when the permission is withdrawn (`MediaPermissionsUpdated` without the user) unpublish all tracks (FR-017)
- [X] T044 [US4] Add the raise and lower hand button for students in `web/features/classroom/components/ControlBar.tsx` using `RaiseHand` and `LowerHand`, reflecting `RaisedHandsUpdated` (US4 acceptance scenarios)
- [X] T045 [US4] Show "You were removed" and stop LiveKit and the hub when the current user gets `ParticipantRemoved` or the join returns 409 after removal, in `web/pages/ClassroomPage.tsx` (research R6, R8)

**Checkpoint**: quickstart S3 passes; students see Join only on their courses and never publish without permission.

---

## Phase 6: User Story 3 - Share documents in the session (Priority: P2)

**Goal**: The teacher shares a new upload or a Clean course material from the chat; everyone sees a card
that turns openable when the scan is Clean; uploads become course materials.

**Independent Test**: quickstart S4. Upload a PDF, pick an existing material, upload EICAR, try a 30 MB
file, and look for a share button as student1.

### Tests for User Story 3

- [X] T046 [P] [US3] Add tests to `tests/EducationPlatform.UnitTests/Domain/Entities/ClassroomMessageTests.cs`: material only with empty content succeeds; content only succeeds; neither throws `ArgumentException`; content over 2,000 characters still throws
- [X] T047 [P] [US3] Write `tests/EducationPlatform.UnitTests/Application/LiveClassrooms/ShareClassroomMaterialCommandValidatorTests.cs` (empty ids, content over 2,000 characters)
- [X] T048 [P] [US3] Write `tests/EducationPlatform.UnitTests/Application/LiveClassrooms/ShareClassroomMaterialCommandHandlerTests.cs`: not the course's teacher, classroom closed, material missing, other course, Rejected, Pending uploaded by someone else or over 10 minutes ago, and success for Clean and recent own Pending (contracts/classroom-hub.md ShareMaterial rules)
- [X] T049 [P] [US3] Add tests to `tests/EducationPlatform.UnitTests/Application/Courses/Materials/ScanCourseMaterialJobHandlerTests.cs` asserting `SharedMaterialUpdatedAsync` is called for each Open classroom that shared the material, and not when none did
- [X] T050 [P] [US3] Add `ShareMaterial` tests to `tests/EducationPlatform.UnitTests/Api/Hubs/ClassroomHubTests.cs`: success broadcasts `MessageReceived` to the group; each error maps to its `HubException` message
- [X] T051 [P] [US3] Write `web/features/classroom/share-validation.test.ts` for allowed types and the 25 MB limit

### Implementation for User Story 3

- [X] T052 [US3] Add `SharedMaterialId` and the "text or material" invariant to `src/EducationPlatform.Domain/Entities/ClassroomMessage.cs` (`Create` gains an optional `sharedMaterialId`) per data-model.md `ClassroomMessage.Content` and `ClassroomMessage.SharedMaterialId`
- [X] T053 [US3] Map the FK to `CourseMaterial` with `ON DELETE SET NULL` and an index on `shared_material_id` in `src/EducationPlatform.Infrastructure/Persistence/Configurations/ClassroomMessageConfiguration.cs` per data-model.md `ClassroomMessage.SharedMaterialId`
- [X] T054 [US3] Generate the migration `AddClassroomMessageSharedMaterial` in `src/EducationPlatform.Infrastructure/Persistence/Migrations/` with `dotnet ef migrations add` and check it adds only the nullable column, FK and index (data-model.md Migration)
- [X] T055 [P] [US3] Create `src/EducationPlatform.Application/LiveClassrooms/DTO/SharedMaterialCard.cs` per data-model.md `SharedMaterialCard.Id`, `SharedMaterialCard.FileName`, `SharedMaterialCard.ContentType`, `SharedMaterialCard.SizeBytes` and `SharedMaterialCard.ScanStatus`, and add `SharedMaterial` (nullable) to `src/EducationPlatform.Application/LiveClassrooms/DTO/ClassroomChatMessage.cs`
- [X] T056 [US3] Load the material card with messages (history, paging and new messages) and add a query for Open classrooms that shared a material in `src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomMessageRepository.cs` and `src/EducationPlatform.Infrastructure/Persistence/Repositories/ClassroomMessageRepository.cs`
- [X] T057 [US3] Create `src/EducationPlatform.Application/LiveClassrooms/UseCases/Commands/ShareClassroomMaterial/` with `ShareClassroomMaterialCommand`, `ShareClassroomMaterialCommandHandler`, `ShareClassroomMaterialCommandValidator`, `ShareClassroomMaterialResult` and `ShareClassroomMaterialError`, applying the rules in contracts/classroom-hub.md, using `TimeProvider` for the 10-minute window and `ICurrentUser` for the caller, and saving a `ClassroomMessage` with the material (passes T047, T048)
- [X] T058 [US3] Add `ShareMaterial(materialId, content?)` to `src/EducationPlatform.Api/Hubs/ClassroomHub.cs`: send the command, map each error to its `HubException` message, broadcast `MessageReceived` on success (passes T050)
- [X] T059 [US3] Add `SharedMaterialUpdatedAsync(classroomId, materialId, scanStatus)` to `src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomNotifier.cs` and implement it in `src/EducationPlatform.Api/Services/SignalRClassroomNotifier.cs` as the `SharedMaterialUpdated` event
- [X] T060 [US3] Call the notifier for each Open classroom sharing the material after the scan result in `src/EducationPlatform.Application/Courses/Materials/Jobs/ScanCourseMaterialJobHandler.cs` (passes T049; research R4)
- [X] T061 [P] [US3] Add the `sharedMaterial` shape to `web/features/classroom/types.ts` and `ShareMaterial` and `SharedMaterialUpdated` to `web/features/classroom/hub/classroom-hub.ts` if not already typed in T005
- [X] T062 [P] [US3] Create `web/features/classroom/share-validation.ts` with the 012 allowed types and the 25 MB limit (passes T051; FR-013)
- [X] T063 [P] [US3] Create `web/features/classroom/components/AttachmentCard.tsx`: file name, type icon and size (`web/lib/format-bytes.ts`); "Checking…" for Pending, Open/Download through the 012 download endpoint for Clean, "Rejected" without a link, "File no longer available" when `sharedMaterial` is null on a material message (contracts/classroom-ui.md Attachment card)
- [X] T064 [US3] Create `web/features/classroom/hooks/use-share-document.ts`: upload with progress through the existing 012 materials upload (`POST /api/courses/{courseId}/materials`), then `ShareMaterial`; or share a chosen Clean material; report hub errors (FR-012, FR-012a)
- [X] T065 [US3] Create `web/features/classroom/components/ShareDocumentDialog.tsx` with tabs Upload file and Course materials (Clean only, with search), optional message text, type and size checked before upload (contracts/classroom-ui.md Share document dialog)
- [X] T066 [US3] Show the paperclip only for the course's teacher in `web/features/classroom/components/ChatPanel.tsx`, render `AttachmentCard` in chat messages, and tell the teacher when a shared upload turns Rejected (FR-014, US3 acceptance scenarios)
- [X] T067 [US3] Render `AttachmentCard` for material messages in `web/pages/SessionChatPage.tsx` (FR-015)

**Checkpoint**: quickstart S4 passes; shared uploads are in the course's Materials.

---

## Phase 7: User Story 5 - Teacher manages the room (Priority: P3)

**Goal**: The teacher sees a live participant list with hands and publishing state and can allow or stop,
lower a hand, and remove a student.

**Independent Test**: quickstart S5. Open Participants, allow and stop a student, lower a hand, remove
student1 and check their rejoin is refused.

- [X] T068 [US5] Create `web/features/classroom/components/ParticipantList.tsx` for moderators: name, hand marker, publishing state; Allow/Stop (`AllowParticipant`), Lower hand (`LowerParticipantHand`), Remove (`RemoveParticipant`) with a confirmation dialog; hide Admin observers (FR-018; contracts/classroom-ui.md Participants panel)
- [X] T069 [US5] Add the participants panel and its narrow-screen toggle to `web/pages/ClassroomPage.tsx` and `web/features/classroom/components/ControlBar.tsx`, shown only when the join response has `isModerator`
- [X] T070 [US5] Show a toast with the hub error message when a moderation call fails, in `web/features/classroom/components/ParticipantList.tsx`

**Checkpoint**: quickstart S5 passes.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [X] T071 [P] Add every new key (`classroom.*`, `sessions.join`, `sessions.viewChat`, `notifications.sessionStarted`) to `web/i18n/locales/en/translation.json`, `ro/translation.json` and `ru/translation.json` (CRLF) (FR-019, SC-007; contracts/classroom-ui.md Translation keys)
- [X] T072 [P] Check keyboard access and labels for the control bar, chat input, share dialog and participant actions, and the phone layout (stage, then chat and participants as drawers) in `web/features/classroom/components/` (FR-020; research R10)
- [X] T073 Confirm no join token, LiveKit URL, hub token or message content is written to logs in the changed backend files under `src/` and in `web/features/classroom/` (plan Constraints)
- [X] T074 Run `dotnet format whitespace EducationPlatform.slnx` for the new .cs files, then every command in Commands; fix failures
- [ ] T075 Run quickstart S1–S7 with the browser pane (sign-ins by the user), then S1 and S2 in Firefox and Safari (FR-020; Safari needs a Mac or iOS device, otherwise record it as not checked), and record results in `specs/017-live-classroom-screen/tasks.md` under Notes; stop the api and web previews afterwards

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: none.
- **Foundational (Phase 2)**: after Setup; blocks every story.
- **US1 (Phase 3)**: after Foundational.
- **US2 (Phase 4)**: after Foundational; T032 needs the room from T024.
- **US4 (Phase 5)**: after US1 (Join buttons and room) and US2 (chat panel for students).
- **US3 (Phase 6)**: after US2 (chat panel, View chat page); backend T046–T060 can start after Foundational.
- **US5 (Phase 7)**: after US1; uses hub methods that already exist.
- **Polish (Phase 8)**: after the stories you ship.

### Within each story

- Tests first, and they fail before the implementation.
- Domain, then configuration and migration, then use case, then hub or endpoint, then frontend.
- T014 before T015; T052 before T053 before T054; T057 before T058; T059 before T060.

### Parallel opportunities

- Phase 2: T003, T004, T005, T006, T007, T010 together.
- US1: T012, T013, T016, T017, T018, T020, T021, T022 together.
- US4: T035, T036, T037, then T041 and T042, alongside the backend T038–T040.
- US3: all tests T046–T051 together; T055, T061, T062, T063 together; backend and frontend halves in parallel.
- US5 can run alongside US3 once US1 is done.

---

## Parallel Example: User Story 3

```text
Task: "T046 ClassroomMessage invariant tests in tests/.../Domain/Entities/ClassroomMessageTests.cs"
Task: "T047 ShareClassroomMaterialCommandValidatorTests"
Task: "T048 ShareClassroomMaterialCommandHandlerTests"
Task: "T049 ScanCourseMaterialJobHandlerTests additions"
Task: "T050 ClassroomHubTests ShareMaterial"
Task: "T051 web/features/classroom/share-validation.test.ts"
```

## Parallel Example: User Story 1

```text
Task: "T018 use-device-preview.ts"
Task: "T020 use-livekit-room.ts"
Task: "T021 TrackTile.tsx and VideoGrid.tsx"
Task: "T022 RecBadge.tsx"
```

---

## Implementation Strategy

### MVP first (US1 + US2)

1. Phase 1 and Phase 2.
2. US1: the teacher goes live (quickstart S1).
3. US2: chat and View chat (quickstart S2, S6).
4. **Stop and validate**: a teacher can run a live session with chat.

### Incremental delivery

1. MVP above.
2. US4: students join, notification, permissions, eviction (S3).
3. US3: documents (S4).
4. US5: moderation (S5).
5. Polish: translations, accessibility, quality gates, S7.

### Cross-feature notes

- 016's view-only watch screen reuses `VideoGrid`, `TrackTile`, `ChatPanel` (read-only) and `AttachmentCard` (research R9).
- The 016 chat-polling fix (last page from `totalCount`) is already in 016's documents (research R7).

## Notes

- [P] tasks touch different files and do not depend on unfinished tasks.
- Commit only when the user asks.
- Baseline and quickstart results go here (T002, T075).
- Baseline (T002): 016's final green state: 2,014 unit, 26 architecture and 12 more backend tests;
  365 frontend tests.
- T072: the control bar is a labelled `toolbar` of native buttons with `aria-label` and `aria-pressed`;
  chat input, share dialog and participant actions have labels; no clickable `div`s. Narrow screens show
  the stage with chat and participants as drawers.
- T073: no join token, LiveKit URL, hub token or message content is logged in the changed files.
- Deviations from the design docs:
  - Hub moderator methods are `AllowMedia`/`RevokeMedia` (existing names).
  - Classroom details gain `courseId`, `isModerator` and `isCourseTeacher`.
  - The session's classroom summary is read through `ICourseSessionRepository.GetClassroomSummariesAsync`.
  - The SessionStarted dedup key includes the user id, because the dedup index is unique across users.
  - Eviction on withdraw/removal goes through an `ICourseClassroomEvictor` service.
  - The rejected scan status is `Infected` (data-model.md says Rejected).
  - `ShareMaterial` has an extra `MaterialNotReady` error for a Pending file the caller may not share.
  - Eviction aborts the hub connection, so the page shows "connection lost", then "no access" on retry.
- T075 quickstart, 2026-12-06 (browser pane as teacher1, the user's Chrome as student1), stopped early by the user:
  - Passed: S1.1, S1.3 (own tile, REC), S1.6 (devices blocked, Enter still works), S2.1, S2.2, S2.3,
    S3.1 (bell to Active students only, no email), S3.2, S3.4, S3.5, S3.6, S4.1, S4.2, S4.5, S5.1,
    S6.2 and S6.3 (as a student), S7 (room in ro and ru, no raw keys).
  - Not run: S1.2 and S1.4 (the pane blocks camera and screen), S1.5, S2.4, S3.3, S3.7, S4.3, S4.4,
    S5.2, S6.1; Firefox and Safari not checked.
  - Found and fixed: the local database lacked the 017 migration (applied with `dotnet ef database update`);
    the read-only chat page showed a server error as "no access" (now "connection lost" with retry).
  - Follow-up: after about 45 minutes in the room the teacher's sign-in was no longer accepted (401). The
    room stayed connected and Finish only said "An unexpected error occurred" instead of asking to sign in.
  - The test session "QS 017 live room" in Recordings QA 013 was left live.
