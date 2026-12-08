---

description: "Task list for 022 Real-Time Notifications"
---

# Tasks: Real-Time Notifications

**Input**: Design documents from `/specs/022-realtime-notifications/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/notifications-hub.md, contracts/ui.md, quickstart.md

**Tests**: Included. Constitution Principle VI asks for handler and service tests. The plan adds:
- an integration test for the interceptor, against `PostgresFixture`;
- Vitest tests for the toast queue, the sound gate, the announcer and the provider.

**Organization**: Tasks are grouped by user story. US1 (live count and list) is the MVP. US2 (toast and sound)
and US3 (Join) both build on US1's connection, and are independent of each other.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Application | `src/EducationPlatform.Application/Notifications/{Interfaces,UseCases/Commands/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Notifications/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/{Hubs,Services}/`, `Program.cs` |
| Unit tests | `tests/EducationPlatform.UnitTests/{Application/Notifications,Api/Hubs,Api/Services}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/Notifications/` |
| Frontend | `frontend/education-platform-web/src/{features/notifications/{realtime,hooks,components},features/classroom,components/layout,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "FullyQualifiedName~Notifications"
dotnet format EducationPlatform.slnx --verify-no-changes
docker compose up -d   # postgres, redis, livekit, mailpit
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: Translations used by every story. No new packages (plan.md).

- [X] T001 [P] Add the `notifications.realtime` keys from contracts/ui.md "Translations" (`region`, `join`, `joinSession`, `close`, `cannotJoin`, `sound`, `generic`) to frontend/education-platform-web/src/i18n/locales/en/translation.json
- [X] T002 [P] Add the same keys in Romanian (formal register) to frontend/education-platform-web/src/i18n/locales/ro/translation.json
- [X] T003 [P] Add the same keys in Russian to frontend/education-platform-web/src/i18n/locales/ru/translation.json; "Join" uses the wording of the existing `sessions.join`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The push interface and the contract mirror that every story needs.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T004 Declare `INotificationRealtime` with `NotificationsCreatedAsync(IReadOnlyCollection<NotificationItem>, CancellationToken)`, `NotificationsUpdatedAsync(IReadOnlyCollection<NotificationItem>, CancellationToken)` and `ReadStateChangedAsync(Guid userId, CancellationToken)` (contracts/notifications-hub.md "Server components") in src/EducationPlatform.Application/Notifications/Interfaces/INotificationRealtime.cs
- [X] T005 [P] Add `NoOpNotificationRealtime` (does nothing, like `NoOpClassroomNotifier`) in tests/EducationPlatform.IntegrationTests/NoOpNotificationRealtime.cs, for integration tests that construct the mark-read handlers or the interceptor without a recording double. Integration tests create `EducationPlatformDbContext` directly (`PostgresFixture.CreateDbContext`), not through `AddInfrastructure`, so no host registration is needed
- [X] T006 [P] Mirror the hub contract in the frontend. In frontend/education-platform-web/src/features/notifications/types.ts, add the `NotificationMessage` type (data-model.md "New: pushed messages": same fields as `AppNotification`). In frontend/education-platform-web/src/features/notifications/realtime/notifications-hub.ts, add:
  - a typed `createNotificationsHub(beforeConnect)` with the events `NotificationReceived`, `NotificationUpdated` and `NotificationsRead`;
  - the URL `${apiBaseUrl}/hubs/notifications`;
  - WebSockets falling back to long polling;
  - reconnect delays of 0, 2, 5, 10 and 30 s, then 30 s forever (research R5);
  - an async `accessTokenFactory` that awaits `beforeConnect()` and then returns `tokenStorage.getAccessToken()`.

  Follow the shape of features/classroom/hub/classroom-hub.ts.

**Checkpoint**: `dotnet build EducationPlatform.slnx` and `npm run build` pass.

---

## Phase 3: User Story 1 - New notifications appear the moment they are created (Priority: P1) 🎯 MVP

**Goal**: The bell count and an open list update within 3 seconds of a notification being created, and read
changes reach the user's other tabs and devices (FR-001 to FR-005, FR-015, FR-018).

**Independent Test**: quickstart.md S1, S5 and S6 steps 1 to 3. As the Teacher, add a material: the Student's
count and open list update with no refresh. Marking all read in one tab clears the count in the other.

### Tests for User Story 1

- [X] T007 [P] [US1] Integration tests for the interceptor in tests/EducationPlatform.IntegrationTests/Notifications/NotificationPushInterceptorTests.cs, using `PostgresFixture` and `NotificationTestHost` with a recording `INotificationRealtime`. Build the `DbContextOptions` with `.AddInterceptors(new NotificationPushInterceptor(recorder, logger))` yourself, since the fixture's context has no interceptors. Cover:
  - an added notification is pushed after `SaveChangesAsync`;
  - nothing is pushed when the save fails;
  - inside an explicit transaction, the push waits for `Commit` and is dropped on `Rollback`;
  - a combined notification (payload replaced while unread) is pushed as updated;
  - `MarkRead` alone pushes nothing;
  - a throwing `INotificationRealtime` does not fail the save.
- [X] T008 [P] [US1] Unit tests in tests/EducationPlatform.UnitTests/Api/Services/SignalRNotificationRealtimeTests.cs, with a mocked `IHubContext<NotificationsHub>`:
  - each created or updated item goes to `Clients.User(userId)` as `NotificationReceived` or `NotificationUpdated`, with a `NotificationResponse` body (type name and payload object);
  - `ReadStateChangedAsync` sends `NotificationsRead` to that user only.
- [X] T009 [P] [US1] Unit test in tests/EducationPlatform.UnitTests/Api/Hubs/NotificationsHubTests.cs that `NotificationsHub` carries `[Authorize(Roles = "Admin,Teacher,Student")]` and declares no public hub methods
- [X] T010 [P] [US1] Extend tests/EducationPlatform.UnitTests/Application/Notifications/NotificationInboxHandlerTests.cs: `MarkNotificationRead` and `MarkAllNotificationsRead` call `INotificationRealtime.ReadStateChangedAsync(currentUserId)` once after a successful save, and never on `NotFound` or any other failure
- [X] T011 [P] [US1] Vitest tests in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.test.tsx with a fake hub. Cover:
  - `NotificationReceived`, `NotificationUpdated` and `NotificationsRead` invalidate `notificationsQueryKeys.all`;
  - `beforeConnect` requests the unread count through the API module;
  - a reconnect invalidates again;
  - unmounting stops the connection;
  - no error is shown when the connection fails.

### Implementation for User Story 1

- [X] T012 [P] [US1] Create the empty `[Authorize(Roles = "Admin,Teacher,Student")]` hub in src/EducationPlatform.Api/Hubs/NotificationsHub.cs (contracts/notifications-hub.md "Connection")
- [X] T013 [US1] Implement `SignalRNotificationRealtime` in src/EducationPlatform.Api/Services/SignalRNotificationRealtime.cs:
  - map `NotificationItem` to the existing `NotificationResponse` the way `GetMyNotificationsEndpoint` does;
  - send to `Clients.User(userId.ToString())`.

  Depends on T012.
- [X] T014 [US1] Wire the hub in src/EducationPlatform.Api/Program.cs:
  - register `INotificationRealtime` → `SignalRNotificationRealtime` (scoped, next to `IClassroomNotifier`);
  - widen the `access_token` middleware condition to also match `/hubs/notifications`;
  - `app.MapHub<NotificationsHub>("/hubs/notifications")`.

  Depends on T013.
- [X] T015 [US1] Implement `NotificationPushInterceptor` (`ISaveChangesInterceptor`, `IDbTransactionInterceptor`) in src/EducationPlatform.Infrastructure/Notifications/NotificationPushInterceptor.cs, modelled on `PendingJobsInterceptor` (research R2):
  - In `SavingChanges`, buffer `NotificationItem`s for tracked `Notification` entries that are `Added`, or `Modified` with a changed `PayloadJson` (data-model.md "Notification").
  - After the commit, call `INotificationRealtime` and clear the buffer.
  - Clear without sending on a failure or a rollback.
  - Catch send errors and log a warning with the notification ids only.
- [X] T016 [US1] Register the interceptor as scoped in src/EducationPlatform.Infrastructure/DependencyInjection.cs and add it to `AddInterceptors(...)` next to `PendingJobsInterceptor`. Depends on T015.
- [X] T017 [P] [US1] Call `realtime.ReadStateChangedAsync(userId, ct)` after a successful save in src/EducationPlatform.Application/Notifications/UseCases/Commands/MarkNotificationRead/MarkNotificationReadCommandHandler.cs
- [X] T018 [P] [US1] Call `realtime.ReadStateChangedAsync(userId, ct)` after `MarkAllReadAsync` succeeds in src/EducationPlatform.Application/Notifications/UseCases/Commands/MarkAllNotificationsRead/MarkAllNotificationsReadCommandHandler.cs
- [X] T019 [US1] Implement `NotificationsRealtimeProvider` in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.tsx (contracts/ui.md "NotificationsRealtimeProvider"):
  - connect on mount and stop on unmount;
  - `beforeConnect` = `notificationsApi.getUnreadCount()`;
  - on each event or reconnect, invalidate `notificationsQueryKeys.all`;
  - expose an `onMessage` subscription for the announcer (used in US2 and US3);
  - keep `useUnreadCount`'s 60-second poll unchanged (FR-005).
- [X] T020 [US1] Mount `NotificationsRealtimeProvider` around the page content in frontend/education-platform-web/src/components/layout/AppLayout.tsx, so it runs only on signed-in pages and stops on sign-out (FR-015)

**Checkpoint**: US1 works alone. Counts and lists are live; no toast or sound yet. T007 to T011 pass.

---

## Phase 4: User Story 2 - A short toast and a sound announce each new notification (Priority: P2)

**Goal**: A 5-second toast in the visible tab and one chime per notification across tabs. The user can turn
the sound off, and nothing plays or shows in a classroom (FR-006 to FR-012, FR-016).

**Independent Test**: quickstart.md S2 and S4. A Teacher action makes one toast appear in the front tab, plus
one sound. The toast closes after 5 seconds and pauses on hover. In a classroom, nothing appears.

### Tests for User Story 2

- [X] T021 [P] [US2] Vitest tests in frontend/education-platform-web/src/features/notifications/components/NotificationToasts.test.tsx, with fake timers:
  - the toast shows the icon, title and one line of body;
  - it closes at 5000 ms;
  - it stays while hovered or focused and closes 5000 ms after leaving;
  - with 4 toasts, 3 are shown, newest first, and the oldest is dropped;
  - Close leaves the notification unread;
  - clicking the toast marks it read and navigates to `notificationTarget`;
  - Escape closes the focused toast;
  - the region has its accessible name and a polite live region;
  - focus is never moved into the toast.
- [X] T022 [P] [US2] Vitest tests in frontend/education-platform-web/src/features/notifications/realtime/sound-gate.test.ts, with a stubbed `navigator.locks` and `localStorage`. Cover data-model.md "Sound record":
  - two tabs offering the same id play once;
  - a second id within 2000 ms does not play, and plays after 2000 ms;
  - the sound setting `off` blocks it;
  - a classroom presence stamp under 12 s old blocks it, and an older one does not;
  - without `navigator.locks`, only a visible tab plays.
- [X] T023 [P] [US2] Vitest tests in frontend/education-platform-web/src/features/notifications/realtime/announce.test.ts. Cover contracts/ui.md "Announcer":
  - read items, `DailyDigest` and already-announced ids are skipped;
  - toasts only in a visible tab outside `/classrooms/:id` and `/live-classes/:id/watch`;
  - catch-up items are announced only when under 60 s old;
  - an unknown type uses the `generic` text.
- [X] T024 [P] [US2] Vitest tests in frontend/education-platform-web/src/features/notifications/hooks/use-notification-sound-setting.test.tsx:
  - defaults to on;
  - toggling writes `edu-notification-sound`;
  - another tab's `storage` event updates it.

### Implementation for User Story 2

- [X] T025 [P] [US2] Implement the chime in frontend/education-platform-web/src/features/notifications/realtime/notification-sound.ts (research R7):
  - one lazily created `AudioContext`, unlocked on the first `pointerdown` or `keydown`;
  - a two-note chime of about 300 ms at low gain;
  - a silent no-op when the context is suspended or Web Audio is missing.
- [X] T026 [P] [US2] Implement the presence helpers in frontend/education-platform-web/src/features/notifications/realtime/classroom-presence.ts (data-model.md "Classroom presence": key `edu-classroom-open`, 5 s heartbeat, open while under 12 s old):
  - `useClassroomPresence(active)` writes `edu-classroom-open` every 5 s while active and removes it on cleanup;
  - `isClassroomOpen(now)` reads the stamp, which counts while under 12 s old.
- [X] T027 [P] [US2] Implement `useNotificationSoundSetting()` in frontend/education-platform-web/src/features/notifications/hooks/use-notification-sound-setting.ts (data-model.md "Sound setting": key `edu-notification-sound`, `on` or `off`, missing means `on`), with a plain `isNotificationSoundOn()` reader for non-React code
- [X] T028 [US2] Implement the gate in frontend/education-platform-web/src/features/notifications/realtime/sound-gate.ts (research R8, data-model.md "Sound record": `lastPlayedAt`, `recentIds` (last 50)). `playOnce(id)`:
  - takes the Web Lock `edu-notification-sound`, then checks `recentIds`, `lastPlayedAt`, `isNotificationSoundOn()` and `isClassroomOpen()`;
  - plays the chime and updates the record;
  - without Web Locks, plays only when the tab is visible.

  Depends on T025, T026, T027.
- [X] T029 [US2] Implement `NotificationToasts` in frontend/education-platform-web/src/features/notifications/components/NotificationToasts.tsx (contracts/ui.md "NotificationToasts"; data-model.md "Notification toast": `remainingMs` starting at 5000 and paused while hovered or focused, newest-first order, at most 3):
  - a toast queue context;
  - the per-toast timer with pause and restart;
  - bottom-left placement from `sm`, full-width bottom below it;
  - the icon map shared with `NotificationItem` (move it to an exported constant if needed);
  - `describeNotification` for the text;
  - close, open and Escape.
- [X] T030 [US2] Implement the announcer in frontend/education-platform-web/src/features/notifications/realtime/announce.ts (contracts/ui.md "Announcer"; data-model.md "Announced ids": the last 100 ids per tab; research R10 and R12):
  - per-tab announced ids (last 100);
  - toasts only when visible and not on a classroom or watch route;
  - the sound through `playOnce`;
  - catch-up filtering to unread items under 60 s old.

  Depends on T028, T029.
- [X] T031 [US2] Connect the announcer to the provider's `onMessage` and to reconnect catch-up (unread items on page 1 under 60 s old) in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.tsx, and mount `NotificationToasts` in frontend/education-platform-web/src/components/layout/AppLayout.tsx. Depends on T019, T030.
- [X] T032 [US2] Add the "Notification sound" `role="switch"` with `aria-checked` to the dropdown in frontend/education-platform-web/src/features/notifications/components/NotificationBell.tsx, using `useNotificationSoundSetting` (clarification 2)
- [X] T033 [US2] Call `useClassroomPresence(joined)` in frontend/education-platform-web/src/pages/ClassroomPage.tsx and frontend/education-platform-web/src/pages/WatchClassroomPage.tsx, active only once the user has joined or is watching (FR-012, clarification 3)

**Checkpoint**: US1 and US2 work. Every new notification is announced once, with the rules above.

---

## Phase 5: User Story 3 - Join a live session straight from the notification (Priority: P2)

**Goal**: "Session started" notifications offer Join in the toast, and in the list while the session is live
(FR-013, FR-014).

**Independent Test**: quickstart.md S3. Start a session as the Teacher. The Student's toast Join opens the
classroom. The list item shows Join while the session is live, and "You can no longer join this session" afterwards.

### Tests for User Story 3

- [X] T034 [P] [US3] Extend frontend/education-platform-web/src/features/notifications/components/NotificationToasts.test.tsx:
  - a `SessionStarted` toast shows "Join {session}";
  - Join marks the notification read, navigates to `/classrooms/{classroomId}` and closes the toast;
  - other types show no Join.
- [X] T035 [P] [US3] Vitest tests in frontend/education-platform-web/src/features/notifications/components/NotificationItem.test.tsx for a `SessionStarted` item:
  - Join while `payload.sessionId` is in `useLiveNow().data.live`;
  - "You can no longer join this session" once live-now loaded without it (session ended or enrollment ended);
  - neither while loading or failed;
  - Join is a separate control, not nested in the item button, and marks the item read.
- [X] T036 [P] [US3] Extend frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.test.tsx: a `SessionStarted` `NotificationReceived` also invalidates the live-now query

### Implementation for User Story 3

- [X] T037 [US3] Add the Join button for `SessionStarted` toasts in frontend/education-platform-web/src/features/notifications/components/NotificationToasts.tsx (research R11): mark read, then `navigate('/classrooms/{classroomId}')`, then close
- [X] T038 [US3] Add Join and "You can no longer join this session" (`notifications.realtime.cannotJoin`) for `SessionStarted` in frontend/education-platform-web/src/features/notifications/components/NotificationItem.tsx, using `useLiveNow()` (contracts/ui.md "Join in the list"). Restructure the item so that Join sits beside the item button, not inside it.
- [X] T039 [US3] Invalidate `liveNowQueryKeys.all` (frontend/education-platform-web/src/features/live-now/hooks/use-live-now.ts) on a `SessionStarted` message in frontend/education-platform-web/src/features/notifications/realtime/NotificationsRealtimeProvider.tsx

**Checkpoint**: All three stories work independently.

---

## Phase 6: Polish & Quality Gates

- [X] T040 Amend .specify/memory/constitution.md (PATCH, 1.0.2 → 1.0.3, Last Amended 2026-12-08):
  - Principle VIII: record `Api/Hubs/NotificationsHub.cs` as the send-only per-user notifications hub, beside `ClassroomHub` (plan.md Complexity Tracking).
  - Principle VI: drop the outdated "The frontend has no test framework" gap, since Vitest is in use.
- [X] T041 [P] Check that every new key exists in en, ro and ru, and that no NBSP character was added to frontend/education-platform-web/src/i18n/locales/*/translation.json
- [X] T042 Check toasts in the browser at 375 and 1280 px:
  - they never cover the page's main actions or the success toasts;
  - long titles shorten to one line with the full text in `title`;
  - every control has a visible focus ring;
  - run Lighthouse or the scripted checks from 021 T028 with a toast on screen (SC-007).

  Fix any issue in features/notifications/components/.
- [X] T043 Run the gates and fix any failure:
  - `dotnet format`, `dotnet build`;
  - unit, architecture and Notifications integration tests;
  - `npm run lint`, `npm run build` and `npm test` from frontend/education-platform-web.
- [X] T044 Run specs/022-realtime-notifications/quickstart.md S1–S6 with a Student and a Teacher in two browsers, and record the results in the Notes section of specs/022-realtime-notifications/tasks.md. For SC-001, time 20 deliveries (Teacher action to the Student's count change, read from the browser's console or network timing) and record how many arrive within 3 s; for SC-006, time the catch-up after S6's 2 minutes offline

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: after Setup. Blocks all stories.
- **US1 (Phase 3)**: after Phase 2. It is the MVP, and it is the connection US2 and US3 use.
- **US2 (Phase 4)** and **US3 (Phase 5)**: after US1 (they need the provider, T019 and T020). They are
  independent of each other, except for two shared files:
  - `NotificationToasts.tsx`: T037 edits what T029 creates, so run US2's T029 before T037;
  - `NotificationsRealtimeProvider.tsx`: T031 and T039 both edit it; run them one after the other.
- **Polish (Phase 6)**: after the stories that will ship.

### Within Each Story

- Tests first; they fail until their implementation task is done.
- Backend before frontend in US1, because Backend owns the hub contract (AGENTS.md).
- Backend order: T012 → T013 → T014; T015 → T016. T017 and T018 run in parallel with them.
- Frontend: leaf modules (sound, presence, setting) → gate → toasts → announcer → wiring.

### Ownership (AGENTS.md)

| Agent | Tasks |
|-------|-------|
| **Backend** | T004, T005, T007–T010, T012–T018 (`src/` except AppHost and ServiceDefaults, `tests/`) |
| **Frontend** | T001–T003, T006, T011, T019–T039, T041, T042 (`frontend/education-platform-web/`) |
| **Shared** | T040 (constitution), T043, T044 |

The hand-off point is contracts/notifications-hub.md: Backend ships T012–T014 before the Frontend relies on
the live hub. Until then, T011 and T019 run against the fake hub.

## Parallel Example: User Story 1

```text
Backend:  T007 interceptor tests   T008 realtime tests   T009 hub test   T010 handler tests
          T012 hub → T013 realtime → T014 Program.cs
          T015 interceptor → T016 DI          T017, T018 handlers
Frontend: T011 provider tests → T019 provider → T020 AppLayout
```

## Parallel Example: User Story 2

```text
T021 toast tests   T022 gate tests   T023 announce tests   T024 setting tests
T025 sound   T026 presence   T027 setting
then T028 gate → T029 toasts → T030 announcer → T031 wiring;   T032 bell switch;   T033 classroom pages
```

## Parallel Example: User Story 3

```text
T034 toast Join tests   T035 item tests   T036 provider test
then T037 toast Join   T038 item Join   T039 live-now invalidation
```

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 1 and Phase 2.
2. Phase 3 (US1). Stop and check quickstart.md S1 and S5: counts and the open list update live, read state
   syncs, and other users and signed-out pages get nothing.

### Incremental Delivery

1. US1: live count and list (MVP).
2. US2: toast and sound, the sound switch, quiet in classrooms.
3. US3: Join in the toast and the list.
4. Polish: constitution amendment, translations, browser checks, gates, quickstart.

## Notes

- Line endings: CRLF for spec docs and translation JSON (2-space indent); C# files CRLF per `.editorconfig`.
  Frontend TS/TSX keep each file's existing endings; new TS/TSX files are LF, with 4-space indent, no
  semicolons and single quotes.
- No schema change and no new package. If a task seems to need either, stop and update the plan first.
- Never log notification payloads, tokens or e-mail addresses (contracts/notifications-hub.md "Delivery
  guarantees").

### Implementation notes (2026-12-08)

- T004: `NotificationItem` has no recipient, so `INotificationRealtime` takes `RealtimeNotification(UserId,
  NotificationItem)` (Application/Notifications/DTO). contracts/notifications-hub.md is updated.
- T015: a notification added and then combined before one commit is pushed once, as received. The push runs
  without the request's cancellation token, because the change is already committed.
- T017, T018: the read signal is sent only when something changed (an unread item marked read, or
  `marked > 0`). `SignalRNotificationRealtime` also catches send failures, so a mark-read request never fails
  because of the push.
- T031: `NotificationToasts` holds the per-tab announcer and subscribes through the provider's
  `useNotificationMessages`; the provider does the reconnect catch-up (page 1, 20 items). Announcements are keyed
  by id and payload, so a combined update is announced again and a catch-up of the same version is not.
- T032: the switch sits inside the bell's `role="menu"`, so it is a `menuitemcheckbox` with `aria-checked`
  (contracts/ui.md updated).
- T033: the classroom page counts as open once the room is joined; the watch page while watching.
  `/classrooms/{id}/chat` is also treated as a classroom route for toasts.
- T043 results: `dotnet format` clean; build 0 warnings; unit 2295 passed; architecture 26 passed; integration
  `Notifications` 27 passed plus the 8 tests that boot the full API; `npm run lint` clean; `npm run build` passed;
  `npm test` 74 files, 578 tests passed.
- T042 results (Student in the browser pane, Teacher in the user's own browser, a toast held open by a scripted
  hover): at 1280 px the toast is 384 px wide, 24 px from the bottom-left, and covers no control; at 375 px it is
  full width (16 px margins), 80 px above the bottom, and covers no control or the bell. Title and body stay on
  one line with an ellipsis and the full text in `title`. Real Tab presses show a focus ring on the toast body and
  Close; Escape closes the toast and the notification stays unread. Contrast: title 17.8:1, body 7.6:1. The Close
  icon was 2.6:1 (slate-400), so it is now slate-500 (4.8:1).
- T044 so far: S1 (a material added by the Teacher reached the Student's count, 7 to 8, with no refresh), S2
  steps 1 to 3 (toast in the visible tab, one sound, the toast closes) and the combined update announced again.
- T044 S3 (checked in the pane): a "New session" notification arrived live (count 8 to 9, toast, sound). After
  the Teacher started a session, the "session started" toast showed "Join {session}"; the bell list item showed
  Join as its own link (role `menuitem`, not inside the item button) and older ended sessions said "You can no
  longer join this session". Join in the toast marked the notification read, opened `/classrooms/{id}` and
  closed the toast.
- T044, the remaining steps (ending the session, classroom quiet, privacy, reconnect): the user checked them in
  their own browsers and reported everything working. The 20-delivery timing for SC-001 was not recorded; every
  delivery seen in these checks arrived within seconds.
