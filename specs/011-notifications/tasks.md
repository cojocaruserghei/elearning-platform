---

description: "Task list for 011 Notifications"
---

# Tasks: Notifications

**Input**: Design documents from `specs/011-notifications/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/notifications-api.md](./contracts/notifications-api.md),
[contracts/notification-publisher.md](./contracts/notification-publisher.md),
[contracts/configuration.md](./contracts/configuration.md), [quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new behavior.
- SC-002 ("a test runs the digest twice") asks for a test by name.
- The same-save guarantee (FR-004), the one-digest-per-day index (FR-003) and the rate limit can only
  be shown by integration tests.

**Organization**: Tasks are grouped by user story in the spec's priority order: US1 (P1), US2 (P1),
US3 (P1), US4 (P2). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US4)
- Short forms below: `domain/` is `src/EducationPlatform.Domain/`, `app/` is
  `src/EducationPlatform.Application/`, `infra/` is `src/EducationPlatform.Infrastructure/`, `api/` is
  `src/EducationPlatform.Api/`, `web/` is `frontend/education-platform-web/src/`, `unit/` is
  `tests/EducationPlatform.UnitTests/`, `integ/` is `tests/EducationPlatform.IntegrationTests/`. Every
  task still names the full path.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```

---

## Phase 1: Setup

**Purpose**: A green baseline. 011 adds no packages (plan.md Technical Context).

- [X] T001 Run the build, unit and architecture tests for `EducationPlatform.slnx` and record the test
  counts as the baseline
- [X] T002 [P] Run `npm run lint`, `npm run test` and `npm run build` in
  `frontend/education-platform-web/package.json` and record the result as the frontend baseline

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The entities, tables, settings, unsubscribe tokens, recipient lookup and the publisher.
Every story depends on these.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests for the foundation

> Write these first; they fail until the matching implementation task is done.

- [X] T003 [P] Write `tests/EducationPlatform.UnitTests/Domain/Entities/NotificationTests.cs`: `Create`
  refuses the inputs data-model.md lists for `Notification.UserId`, `Notification.Type`,
  `Notification.PayloadJson`, `Notification.CombineKey` and `Notification.DedupKey` (boundaries at
  the maximum and one over); `MarkRead` sets `Notification.ReadAt` once and is idempotent;
  `ReplacePayload` works on an unread notification and is refused on a read one
- [X] T004 [P] Write `tests/EducationPlatform.UnitTests/Domain/Entities/NotificationPreferencesTests.cs`:
  `Create` and `SetEmailNotifications` set `NotificationPreferences.EmailNotificationsEnabled` and
  `NotificationPreferences.UpdatedAt`, and `UpdatedAt` moves even when the value doesn't change
  (data-model.md); an empty `NotificationPreferences.UserId` is refused
- [X] T005 [P] Write `tests/EducationPlatform.UnitTests/Infrastructure/Notifications/UnsubscribeTokenSignerTests.cs`
  (research R9): sign then verify returns the user ID; a changed character, a truncated token, a
  token without `.`, bad base64url, a wrong version byte and an unknown key ID all return null; the
  highest key ID signs; a token signed with an older configured key still verifies
- [X] T006 [P] Write `tests/EducationPlatform.UnitTests/Infrastructure/Notifications/NotificationSettingsValidatorTests.cs`
  for every rule in contracts/configuration.md: missing or relative `ApiPublicBaseUrl`, no keys,
  duplicate or out-of-range `Id`, a secret shorter than 32 bytes or not base64, `Retention` under one
  day, `Digest:BatchSize` outside 1–500, the development secret refused outside Development and
  accepted in Development; a test that `ValidateOnStart` fails in Production with the committed
  `api/appsettings.json`; and a test that the committed `appsettings*.json` files hold no key other
  than the published development key
- [X] T007 [P] Write `tests/EducationPlatform.UnitTests/Infrastructure/Notifications/SignedUnsubscribeLinksTests.cs`:
  `For(userId)` returns `OneClickUrl` on `Notifications:ApiPublicBaseUrl` +
  `/api/notifications/unsubscribe?token=` and `PageUrl` on `Email:PublicBaseUrl` + `/unsubscribe?token=`,
  with the token URL-encoded; `Verify` delegates to the signer (research R10)
- [X] T008 [P] Write `tests/EducationPlatform.UnitTests/Application/Notifications/NotificationPublisherTests.cs`
  with fakes for the repositories, `IRecipientDirectory`, `IEmailOutbox` and `IUnsubscribeLinks`: one
  test per guarantee 2–7 in contracts/notification-publisher.md (inactive or unknown recipients
  skipped; duplicates collapsed; email only with `Email` set and the preference on; `UnsubscribeUrl`
  and `UnsubscribePageUrl` both passed in `EmailOptions`; the recipient's language, English when
  null; combining within 5 minutes of the first `CreatedAt`, a new row at minute 6, a read
  notification never changed); the payload serialized camelCase; nothing saved by the publisher
  itself (guarantee 1 is the caller's save)
- [X] T009 [P] Extend `tests/EducationPlatform.UnitTests/Infrastructure/Email/EfEmailOutboxTests.cs` and
  `tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailProcessorTests.cs` for the 009 change in
  data-model.md: `OutgoingEmail.UnsubscribePageUrl` is stored from `EmailOptions.UnsubscribePageUrl`,
  refused without `UnsubscribeUrl` or when not absolute; the footer link uses it, falling back to
  `UnsubscribeUrl`; the `List-Unsubscribe` header keeps `UnsubscribeUrl`

### Implementation for the foundation

- [X] T010 [P] Create `src/EducationPlatform.Domain/Enums/NotificationType.cs` with the nine values and
  numbers of data-model.md `NotificationType` (never renumbered)
- [X] T011 [P] Create `src/EducationPlatform.Domain/Entities/Notification.cs` with fields
  `Notification.Id`, `Notification.UserId`, `Notification.Type`, `Notification.PayloadJson`,
  `Notification.CombineKey`, `Notification.DedupKey`, `Notification.CreatedAt` and `Notification.ReadAt`
  as data-model.md defines them, plus `Create`, `MarkRead` and `ReplacePayload` and public constants
  for the maximum lengths (makes T003 pass)
- [X] T012 [P] Create `src/EducationPlatform.Domain/Entities/NotificationPreferences.cs` with
  `NotificationPreferences.UserId`, `NotificationPreferences.EmailNotificationsEnabled` and
  `NotificationPreferences.UpdatedAt` per data-model.md, plus `Create` and `SetEmailNotifications`
  (makes T004 pass)
- [X] T013 [P] Create the six payload records in `src/EducationPlatform.Application/Notifications/Payloads/`
  (`SessionChangedPayload.cs`, `DailyDigestPayload.cs` with its item record, `MaterialAddedPayload.cs`,
  `CourseContentPayload.cs`, `RecordingAvailablePayload.cs`, `InvitationReceivedPayload.cs`) with the
  members of data-model.md "Payloads"; each record that holds free text gets a static factory that
  cuts it to the length data-model.md shows (`SessionChangedPayload.description`,
  `SessionChangedPayload.reason`, `MaterialAddedPayload.latestTitle`, `CourseContentPayload.itemTitle`,
  `InvitationReceivedPayload.invitedByName`)
- [X] T014 [P] Create `src/EducationPlatform.Application/Notifications/Recipient.cs` (data-model.md
  `Recipient`) and `src/EducationPlatform.Application/Notifications/NotificationRequest.cs`
  (contracts/notification-publisher.md)
- [X] T015 [P] Create the interfaces in `src/EducationPlatform.Application/Notifications/Interfaces/`:
  `INotificationPublisher.cs`, `INotificationRepository.cs` (add, find open combinable, page for
  user, unread count, find own by ID, mark all read, existing dedup keys), `INotificationPreferencesRepository.cs`
  (get, add), `IRecipientDirectory.cs` (one call for a set of user IDs, research R3) and
  `IUnsubscribeLinks.cs` with the `UnsubscribeLinks(Uri OneClickUrl, Uri PageUrl)` record
- [X] T016 Add `UnsubscribePageUrl` (optional, default null) to
  `src/EducationPlatform.Application/Common/Email/EmailOptions.cs`, keeping existing callers compiling
- [X] T017 Add `OutgoingEmail.UnsubscribePageUrl` (data-model.md) to
  `src/EducationPlatform.Infrastructure/Email/OutgoingEmail.cs` and its column to
  `src/EducationPlatform.Infrastructure/Persistence/Configurations/OutgoingEmailConfiguration.cs`
- [X] T018 Copy `EmailOptions.UnsubscribePageUrl` into the row in
  `src/EducationPlatform.Infrastructure/Email/EfEmailOutbox.cs`, and pass it to the layout as the
  footer URL (falling back to `UnsubscribeUrl`) in
  `src/EducationPlatform.Infrastructure/Email/EmailProcessor.cs`; the header stays on `UnsubscribeUrl`
  (makes T009 pass)
- [X] T019 [P] Create `src/EducationPlatform.Infrastructure/Persistence/Configurations/NotificationConfiguration.cs`
  (table `Notifications`; `Notification.Type` as int; `Notification.PayloadJson` as `jsonb`; the
  lengths of `Notification.CombineKey` and `Notification.DedupKey`; foreign key on
  `Notification.UserId` to `AspNetUsers` with cascade delete; the four indexes of data-model.md, with
  their names and filters) and
  `src/EducationPlatform.Infrastructure/Persistence/Configurations/NotificationPreferencesConfiguration.cs`
  (`NotificationPreferences.UserId` as primary and foreign key with cascade delete)
- [X] T020 Add the `Notifications` and `NotificationPreferences` DbSets to
  `src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs`, after `OutgoingEmails`
- [X] T021 Generate migration `AddNotifications` in
  `src/EducationPlatform.Infrastructure/Persistence/Migrations/` and check that it creates both tables,
  the cascade foreign keys and the four named indexes with their filters
- [X] T022 Generate migration `AddUnsubscribePageUrl` in
  `src/EducationPlatform.Infrastructure/Persistence/Migrations/` adding the nullable
  `OutgoingEmails.UnsubscribePageUrl` column, and nothing else
- [X] T023 [P] Create `src/EducationPlatform.Infrastructure/Notifications/NotificationRepository.cs` and
  `src/EducationPlatform.Infrastructure/Notifications/NotificationPreferencesRepository.cs` implementing
  T015's interfaces; every read filters on the caller's user ID; the list orders by `CreatedAt` then
  `Id`, both descending; mark-all uses `ExecuteUpdate`
- [X] T024 [P] Create `src/EducationPlatform.Infrastructure/Notifications/RecipientDirectory.cs`: one
  query joining users and preferences, active users only, a missing preferences row meaning enabled,
  `PreferredLanguage` null until 014 (research R3)
- [X] T025 [P] Create `src/EducationPlatform.Infrastructure/Notifications/NotificationSettings.cs` and
  `src/EducationPlatform.Infrastructure/Notifications/NotificationSettingsValidator.cs` per
  contracts/configuration.md; the validator takes `IHostEnvironment` like 009's
  `EmailSettingsValidator` (makes T006 pass, apart from the committed-settings tests that need T030)
- [X] T026 [P] Create `src/EducationPlatform.Infrastructure/Notifications/UnsubscribeTokenSigner.cs`
  per research R9 (HMAC-SHA256, versioned key IDs, `CryptographicOperations.FixedTimeEquals`, no
  expiry; never logs a token) (makes T005 pass)
- [X] T027 Create `src/EducationPlatform.Infrastructure/Notifications/SignedUnsubscribeLinks.cs` implementing
  `IUnsubscribeLinks` (named so it doesn't clash with the Application `UnsubscribeLinks` record) with the signer, `NotificationSettings` and 009's `EmailSettings.PublicBaseUrl`
  (makes T007 pass)
- [X] T028 Create `src/EducationPlatform.Application/Notifications/Services/NotificationPublisher.cs` per
  contracts/notification-publisher.md and research R1, R3, R4, R7: dedupe IDs, load recipients once,
  combine or add `Notification` rows through the repository, queue each wanted email with
  `IEmailOutbox.Enqueue` and `EmailOptions(Language, UnsubscribeUrl, UnsubscribePageUrl)`, never call
  `SaveChangesAsync` (makes T008 pass)
- [X] T029 Create `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs`
  with `AddNotifications(configuration)` (settings with `ValidateOnStart`, repositories, directory,
  signer, links, publisher) and call it from `src/EducationPlatform.Infrastructure/DependencyInjection.cs`
  after `AddEmailDelivery`
- [X] T030 Add the `Notifications` section to `src/EducationPlatform.Api/appsettings.json` (defaults for
  `Retention` and `Digest:BatchSize` only, no keys) and to
  `src/EducationPlatform.Api/appsettings.Development.json` (`ApiPublicBaseUrl` and the one published
  development key, per contracts/configuration.md)
- [X] T031 Write `tests/EducationPlatform.IntegrationTests/Notifications/NotificationPersistenceTests.cs`
  on the PostgreSQL fixture: both migrations apply; a second row with the same `Notification.DedupKey`
  fails on `IX_Notifications_DedupKey`; deleting a user deletes their notifications and preferences;
  a publish followed by a failing save leaves no notification and no outgoing email (FR-004)

**Checkpoint**: The build is green, T003–T009 and T031 pass, and the publisher can be called from any
use case.

---

## Phase 3: User Story 1 - In-app notifications (Priority: P1) 🎯 MVP

**Goal**: A signed-in user sees an unread count on the bell, opens the latest notifications, marks
them read one by one or all at once, and pages through them on `/notifications`.

**Independent Test**: Insert notifications for a user (T035 does it in the database); the bell shows
the count within 60 seconds, the dropdown and page list them newest first, and marking read updates
the count (quickstart §3 steps 2–4, §4, §7).

### Tests for User Story 1

- [X] T032 [P] [US1] Write handler tests in
  `tests/EducationPlatform.UnitTests/Application/Notifications/NotificationInboxHandlerTests.cs` for the
  four inbox handlers: paging, `totalPages`, own only, payload passed through as JSON; the unread count;
  mark read (204 path, already read is success, another user's ID is `NotFound`); mark all read
- [X] T033 [P] [US1] Write `tests/EducationPlatform.UnitTests/Application/Notifications/GetMyNotificationsQueryValidatorTests.cs`:
  `pageNumber` ≥ 1 and `pageSize` 1–50 (contracts/notifications-api.md)
- [X] T034 [P] [US1] Write `tests/EducationPlatform.UnitTests/Api/Endpoints/Notifications/NotificationInboxEndpointsTests.cs`:
  each endpoint maps `NotFound` to 404 and success to 200 or 204, and `type` is the enum name
- [X] T035 [P] [US1] Write `tests/EducationPlatform.IntegrationTests/Notifications/NotificationRepositoryTests.cs`:
  order newest first with the `Id` tie-break, exact unread count, mark all touches only the caller's
  unread rows, find by ID never returns another user's row
- [X] T036 [P] [US1] Write `frontend/education-platform-web/src/features/notifications/notification-text.test.ts`
  (each of the nine types gives its text from the payload, an unknown type gives the generic text and
  never throws, `99+` above 99) and `frontend/education-platform-web/src/features/notifications/notification-target.test.ts`
  (each type's target route per research R5, unknown type gives no target)

### Implementation for User Story 1

- [X] T037 [P] [US1] Create the `GetMyNotifications` use case (Query, Handler, Validator, Result) in
  `src/EducationPlatform.Application/Notifications/UseCases/Queries/GetMyNotifications/` (makes T032's
  list tests and T033 pass)
- [X] T038 [P] [US1] Create the `GetUnreadCount` use case in
  `src/EducationPlatform.Application/Notifications/UseCases/Queries/GetUnreadCount/`
- [X] T039 [P] [US1] Create the `MarkNotificationRead` use case (Command, Handler, Validator, Result,
  Error `NotFound`) in `src/EducationPlatform.Application/Notifications/UseCases/Commands/MarkNotificationRead/`,
  calling `Notification.MarkRead` with `TimeProvider`
- [X] T040 [P] [US1] Create the `MarkAllNotificationsRead` use case in
  `src/EducationPlatform.Application/Notifications/UseCases/Commands/MarkAllNotificationsRead/`
- [X] T041 [US1] Create the four endpoints and their DTOs in `src/EducationPlatform.Api/Endpoints/Notifications/`
  and `src/EducationPlatform.Api/Endpoints/Notifications/DTO/` (`GET /api/me/notifications`,
  `GET /api/me/notifications/unread-count`, `POST /api/me/notifications/{id}/read`,
  `POST /api/me/notifications/read-all`), policy `AuthenticatedUser`, shapes exactly as
  contracts/notifications-api.md (makes T034 pass)
- [X] T042 [P] [US1] Create `frontend/education-platform-web/src/features/notifications/types.ts` (the
  response shapes and the nine payload types) and
  `frontend/education-platform-web/src/features/notifications/api/notifications-api.ts` (the four inbox
  calls through `src/lib/api-client.ts`)
- [X] T043 [P] [US1] Create `frontend/education-platform-web/src/features/notifications/notification-text.ts`
  and `frontend/education-platform-web/src/features/notifications/notification-target.ts` for all nine
  types, using `src/lib/date-time.ts` for times (makes T036 pass)
- [X] T044 [US1] Create the hooks in `frontend/education-platform-web/src/features/notifications/hooks/`:
  `use-unread-count.ts` (`refetchInterval` 60 s, `refetchIntervalInBackground` false, research R12),
  `use-notifications.ts` (paged list) and `use-notification-mutations.ts` (mark read, read all; both
  invalidate the count and the list)
- [X] T045 [US1] Create `NotificationItem.tsx`, `NotificationList.tsx` and `NotificationBell.tsx` in
  `frontend/education-platform-web/src/features/notifications/components/`: the bell shows the count
  (`99+`), the dropdown loads page 1 with `pageSize=20` on open without marking anything read, a click
  marks the item read and opens its target, "Mark all as read" and "See all" links; payload text is
  rendered as plain text, never HTML (research R4)
- [X] T046 [US1] Replace the static bell in
  `frontend/education-platform-web/src/components/layout/AppHeader.tsx` with `NotificationBell`, keeping
  `aria-label={t('common.notifications')}`
- [X] T047 [US1] Create `frontend/education-platform-web/src/pages/NotificationsPage.tsx` (paged list,
  mark all read, empty state) and add the `/notifications` route in
  `frontend/education-platform-web/src/App.tsx`
- [X] T048 [US1] Add the `notifications.*` keys used by T043–T047 to
  `frontend/education-platform-web/src/i18n/locales/en/translation.json`,
  `frontend/education-platform-web/src/i18n/locales/ro/translation.json` and
  `frontend/education-platform-web/src/i18n/locales/ru/translation.json`

**Checkpoint**: US1 works with notifications inserted by hand; nothing raises them yet.

---

## Phase 4: User Story 2 - Morning digest (Priority: P1)

**Goal**: At 07:00 UTC each teacher and Active student with sessions today gets one `DailyDigest`
notification, and an email if they want it; a second run the same day adds nothing.

**Independent Test**: Create sessions today after 07:00 UTC, run `SendDailyDigestsCommand` twice;
each user gets exactly one notification and at most one email (SC-002, quickstart §5).

### Tests for User Story 2

- [X] T049 [P] [US2] Write `tests/EducationPlatform.UnitTests/Application/Notifications/SendDailyDigestsCommandHandlerTests.cs`:
  the window of data-model.md "Digest window" from `TimeProvider` (a run at 00:30 UTC covers the new
  day); teaching and attending split per user; users with neither skipped; `Notification.DedupKey`
  shaped `digest:{userId}:{yyyy-MM-dd}`; users whose key already exists skipped; saves in chunks of
  `Digest:BatchSize`; on a unique violation of `IX_Notifications_DedupKey` the chunk is retried one
  user at a time and the duplicate skipped (research R6)
- [X] T050 [US2] Extend `tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs`
  so a sample model for `DailyDigestEmail` has items in both lists, and the template renders in en, ro
  and ru with both sections and times labeled UTC (research R14)
- [X] T051 [P] [US2] Write `tests/EducationPlatform.IntegrationTests/Notifications/DailyDigestTests.cs` on
  PostgreSQL: **the SC-002 test** runs the digest twice and finds one notification and one outgoing
  email per user; sessions before 07:00, tomorrow, Cancelled, Completed or in an Archived course are
  left out; a Withdrawn student gets nothing; two runs started together still leave one row per user

### Implementation for User Story 2

- [X] T052 [P] [US2] Create `src/EducationPlatform.Application/Notifications/Interfaces/IDailyDigestQuery.cs`
  and `src/EducationPlatform.Infrastructure/Notifications/DailyDigestQuery.cs`: one query returning,
  per user, the sessions they teach and attend in the window, with course and session titles
- [X] T053 [P] [US2] Create `src/EducationPlatform.Application/Notifications/Emails/DailyDigestEmail.cs`
  (`DailyDigestEmail(RecipientName, Date, Teaching, Attending)` and `DigestEmailItem`, research R14)
- [X] T054 [P] [US2] Create the templates
  `src/EducationPlatform.Infrastructure/Email/Templates/DailyDigest/{en,ro,ru}.{subject,html,txt}.liquid`
  (nine files; times as `HH:mm UTC`; a link to the dashboard) (makes T050 pass)
- [X] T055 [US2] Create the `SendDailyDigests` use case (Command, Handler, Result) in
  `src/EducationPlatform.Application/Notifications/UseCases/Commands/SendDailyDigests/`, publishing
  `DailyDigest` through `INotificationPublisher` with the dedup key and the email factory, saving per
  chunk as research R6 describes (makes T049 pass)
- [X] T056 [US2] Create `src/EducationPlatform.Infrastructure/Notifications/DailyDigestJob.cs` (an
  `IRecurringJob` sending `SendDailyDigestsCommand`) and register it in
  `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs` as
  `notifications.daily-digest` with cron `0 7 * * *`; register `IDailyDigestQuery` there too (makes
  T051 pass)

**Checkpoint**: US1 and US2 work; the bell shows digests.

---

## Phase 5: User Story 3 - Session change notifications (Priority: P1)

**Goal**: Creating, rescheduling or cancelling a session notifies the course's Active students in the
same save, with an email for those who want it, carrying the description or the reason.

**Independent Test**: As the teacher, create, reschedule and cancel a session; the Active student gets
three notifications and three emails, the teacher and a removed student get none (quickstart §3 steps
5–6).

### Tests for User Story 3

- [X] T057 [P] [US3] Write `tests/EducationPlatform.UnitTests/Application/Notifications/SessionChangeNotifierTests.cs`:
  each method publishes its type to `GetActiveStudentIdsAsync`'s result with a `SessionChangedPayload`
  (description cut for create, previous times and reason for reschedule, reason for cancel) and an
  email factory; no students means no publish call
- [X] T058 [P] [US3] Extend `tests/EducationPlatform.UnitTests/Application/CourseSessions/CreateCourseSessionCommandHandlerTests.cs`,
  `tests/EducationPlatform.UnitTests/Application/CourseSessions/RescheduleCourseSessionCommandHandlerTests.cs`
  and `tests/EducationPlatform.UnitTests/Application/CourseSessions/CancelCourseSessionCommandHandlerTests.cs`:
  the notifier is called once before `SaveChangesAsync` with the right arguments (reschedule passes the
  previous start and end), and not at all on any failure result
- [X] T059 [US3] Extend `tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs`
  with sample models for `SessionScheduledEmail`, `SessionRescheduledEmail` and
  `SessionCancelledEmail` (after T050, same file)
- [X] T060 [P] [US3] Write `tests/EducationPlatform.IntegrationTests/Notifications/SessionChangeNotificationTests.cs`
  on PostgreSQL: through the real handlers and publisher, a create gives one `SessionScheduled` row and
  one outgoing email per Active student, none for a Withdrawn student, the teacher or a deactivated
  user, and no email for a student who turned email off; an outgoing email has both unsubscribe URLs
- [X] T061 [P] [US3] Write `tests/EducationPlatform.IntegrationTests/Notifications/NotificationCombiningTests.cs`
  on PostgreSQL with a `MaterialAdded` request and a `CombineKey` (research R7): a second publish within
  5 minutes updates `count` and `latestTitle` in the same row; one at minute 6 adds a row; a read row is
  never changed

### Implementation for User Story 3

- [X] T062 [P] [US3] Add `GetActiveStudentIdsAsync(courseId, ct)` to
  `src/EducationPlatform.Application/Enrollments/Interfaces/IEnrollmentRepository.cs` and implement it in
  `src/EducationPlatform.Infrastructure/Persistence/Repositories/EnrollmentRepository.cs` (Active only)
- [X] T063 [P] [US3] Create `src/EducationPlatform.Application/Notifications/Interfaces/ISessionChangeNotifier.cs`
  per contracts/notification-publisher.md
- [X] T064 [P] [US3] Create `SessionScheduledEmail.cs`, `SessionRescheduledEmail.cs` and
  `SessionCancelledEmail.cs` in `src/EducationPlatform.Application/Notifications/Emails/`
- [X] T065 [P] [US3] Create the templates
  `src/EducationPlatform.Infrastructure/Email/Templates/{SessionScheduled,SessionRescheduled,SessionCancelled}/{en,ro,ru}.{subject,html,txt}.liquid`
  (27 files; times as `HH:mm UTC`; a link to the course's Sessions tab) (makes T059 pass)
- [X] T066 [US3] Create `src/EducationPlatform.Application/Notifications/Services/SessionChangeNotifier.cs`
  building the payloads with T013's factories and calling `INotificationPublisher`, and register it in
  `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs` (makes
  T057 pass)
- [X] T067 [US3] Inject `ISessionChangeNotifier` into the handlers in
  `src/EducationPlatform.Application/CourseSessions/UseCases/Commands/CreateCourseSession/`,
  `src/EducationPlatform.Application/CourseSessions/UseCases/Commands/RescheduleCourseSession/` and
  `src/EducationPlatform.Application/CourseSessions/UseCases/Commands/CancelCourseSession/` and call it
  right before `SaveChangesAsync` (reschedule captures the previous times before changing the session);
  the archive cascade is left alone (research R2) (makes T058, T060 and T061 pass)

**Checkpoint**: All P1 stories work end to end; quickstart §3–§5 can run.

---

## Phase 6: User Story 4 - Email preference and unsubscribe (Priority: P2)

**Goal**: A user turns optional emails off and on in Settings, or with one click from any optional
email, without logging in.

**Independent Test**: Turn the switch off; a new session gives a notification and no email; the
footer link and the one-click POST both turn it off (SC-003, quickstart §6).

### Tests for User Story 4

- [X] T068 [P] [US4] Write handler tests in
  `tests/EducationPlatform.UnitTests/Application/Notifications/NotificationPreferencesHandlerTests.cs`
  (one file for the three handlers): get (no row gives enabled with a null `updatedAt`), update (creates
  the row or updates `NotificationPreferences.UpdatedAt`, and a racing first change updates the other
  request's row) and unsubscribe (valid token turns it off, already off is success, unknown user is
  success, invalid token is `InvalidToken` and changes nothing)
- [X] T069 [P] [US4] Write `tests/EducationPlatform.UnitTests/Api/Endpoints/Notifications/NotificationPreferencesEndpointsTests.cs`:
  get and put shapes; a missing `emailNotificationsEnabled` is 400; unsubscribe maps `InvalidToken` to
  the one 400 problem titled "Invalid unsubscribe link", accepts an empty body and the form body
  `List-Unsubscribe=One-Click`, and is anonymous
- [X] T070 [P] [US4] Write `tests/EducationPlatform.IntegrationTests/Notifications/UnsubscribeTests.cs`:
  a token from `IUnsubscribeLinks.For` turns the preference off in PostgreSQL; a tampered one changes
  nothing; the eleventh request in a minute from one IP gets 429

### Implementation for User Story 4

- [X] T071 [P] [US4] Create the `GetNotificationPreferences` use case in
  `src/EducationPlatform.Application/Notifications/UseCases/Queries/GetNotificationPreferences/`
- [X] T072 [P] [US4] Create the `UpdateNotificationPreferences` use case (Command, Handler, Validator,
  Result) in `src/EducationPlatform.Application/Notifications/UseCases/Commands/UpdateNotificationPreferences/`,
  using `NotificationPreferences.Create` or `NotificationPreferences.SetEmailNotifications`
  (data-model.md) with `TimeProvider`
- [X] T073 [P] [US4] Create the `Unsubscribe` use case (Command, Handler, Result, Error
  `InvalidToken`; no validator, so a missing token gets the same 400 as any other bad one) in `src/EducationPlatform.Application/Notifications/UseCases/Commands/Unsubscribe/`,
  using `IUnsubscribeLinks.Verify` and never logging the token (makes T068 pass)
- [X] T074 [US4] Create `src/EducationPlatform.Api/Services/UnsubscribeRateLimiting.cs` (policy
  `unsubscribe`, fixed window, 10 per minute per client IP, like `CatalogRateLimiting.cs`) and register
  it in `src/EducationPlatform.Api/Program.cs`
- [X] T075 [US4] Create the preference and unsubscribe endpoints and DTOs in
  `src/EducationPlatform.Api/Endpoints/Notifications/` and `src/EducationPlatform.Api/Endpoints/Notifications/DTO/`
  (`GET` and `PUT /api/me/notification-preferences` with `AuthenticatedUser`;
  `POST /api/notifications/unsubscribe` anonymous with the `unsubscribe` policy) per
  contracts/notifications-api.md (makes T069 and T070 pass)
- [X] T076 [P] [US4] Add the preference and unsubscribe calls to
  `frontend/education-platform-web/src/features/notifications/api/notifications-api.ts` and their types
  to `frontend/education-platform-web/src/features/notifications/types.ts`, and create
  `frontend/education-platform-web/src/features/notifications/hooks/use-notification-preferences.ts`
- [X] T077 [US4] Create `frontend/education-platform-web/src/features/notifications/components/EmailNotificationsSwitch.tsx`
  and `frontend/education-platform-web/src/pages/SettingsPage.tsx` (a Notifications section with the
  switch and a saved message), and replace the `/settings` placeholder route in
  `frontend/education-platform-web/src/App.tsx`
- [X] T078 [US4] Create `frontend/education-platform-web/src/pages/UnsubscribePage.tsx` (public; reads
  `token`; changes nothing until the button is clicked; success links to `/settings`; any 400 shows the
  "link isn't valid" text; 429 asks to try later) and add the public `/unsubscribe` route in
  `frontend/education-platform-web/src/App.tsx` outside the authenticated routes
- [X] T079 [US4] Add the `settings.notifications.*` and `unsubscribe.*` keys to
  `frontend/education-platform-web/src/i18n/locales/en/translation.json`,
  `frontend/education-platform-web/src/i18n/locales/ro/translation.json` and
  `frontend/education-platform-web/src/i18n/locales/ru/translation.json`

**Checkpoint**: All four stories work; quickstart §3–§7 can run.

---

## Phase 7: Platform (configuration and docs)

**Purpose**: The Platform side of contracts/configuration.md. Independent of the stories in files.

- [X] T080 [P] Add the `Notifications__ApiPublicBaseUrl`, `Notifications__Unsubscribe__Keys__0__Id` and
  `Notifications__Unsubscribe__Keys__0__Secret` names, empty, with a comment that values go in user
  secrets or the environment, to `.env.example`
- [X] T081 [P] Create `docs/notifications.md`: the settings table and key rotation, running the digest
  by hand, reading notification emails in Mailpit, and what the two unsubscribe links do
- [X] T082 [P] Add `notifications.daily-digest` and `notifications.cleanup` to the Recurring jobs table
  in `docs/background-jobs.md`

---

## Phase 8: Polish & Cross-Cutting Concerns

- [X] T083 Write `tests/EducationPlatform.IntegrationTests/Notifications/NotificationCleanupTests.cs`:
  rows with `Notification.CreatedAt` older than `Notifications:Retention` are deleted in batches and
  newer ones stay (FR-009)
- [X] T084 Create `src/EducationPlatform.Infrastructure/Notifications/CleanupNotifications.cs` (an
  `IRecurringJob` deleting by `IX_Notifications_CreatedAt` in batches of 5000, research R13) and register
  it as `notifications.cleanup` with cron `15 4 * * *` in
  `src/EducationPlatform.Infrastructure/Notifications/NotificationServiceCollectionExtensions.cs` (makes
  T083 pass)
- [X] T085 Run `dotnet format EducationPlatform.slnx --verify-no-changes`, the build (0 warnings), and
  the unit, architecture and integration tests for `EducationPlatform.slnx`; fix anything that fails
- [X] T086 [P] Run `npm run lint`, `npm run test` and `npm run build` in
  `frontend/education-platform-web/package.json`; fix anything that fails
- [X] T087 Run `specs/011-notifications/quickstart.md` §2–§9 by hand against the local stack and note
  the result of each section
- [X] T088 [P] Update `specs/011-notifications/spec.md`: Status Implemented, and a Known Gaps table (the
  archive cascade sends nothing, no export of notifications, the combined `MaterialAdded` email is
  012's, times in emails are UTC until 014, and anything T087 finds)
- [X] T089 [P] Update `specs/003-course-sessions/spec.md`: mark FR-015 implemented by 011 and close Gap 14

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on T001. It blocks every story.
- **US1 (Phase 3)**: depends on Foundational.
- **US2 (Phase 4)**: depends on Foundational. Its bell display needs US1, but its backend doesn't.
- **US3 (Phase 5)**: depends on Foundational. T059 goes after T050 (same file).
- **US4 (Phase 6)**: depends on Foundational (T027 for the links). Its frontend extends US1's
  `types.ts` and `notifications-api.ts`.
- **Platform (Phase 7)**: depends only on contracts/configuration.md; can run any time.
- **Polish (Phase 8)**: depends on all stories. T084 depends on T029.

### Story completion order

```text
Setup → Foundational ─┬─▶ US1 ─────────┐
                      ├─▶ US2 ─────────┤
                      ├─▶ US3 ─────────┼─▶ Polish
                      └─▶ US4 ─────────┘
Platform (any time) ───────────────────┘
```

### Within each story

- Tests before the code they cover; each implementation task names the test it makes pass.
- Backend: interfaces → use cases → endpoints → DI. Frontend: types and API → text and target →
  hooks → components → pages and routes → i18n.
- `NotificationServiceCollectionExtensions.cs` is edited by T029, T056, T066 and T084 in that order.
- `App.tsx` is edited by T047, T077 and T078 in that order. Each locale's `translation.json` is
  edited by T048 and then T079.
- `EmailTemplateSetTests.cs` is edited by T050 and then T059.
- `notifications-api.ts` and `types.ts` are created by T042 and extended by T076.

## Parallel Examples

### Foundational

```text
Tests:          T003, T004, T005, T006, T007, T008, T009
Implementation: T010, T011, T012, T013, T014, T015, T019 together; then T023, T024, T025, T026
```

### User Story 1

```text
Tests:          T032, T033, T034, T035, T036
Implementation: T037, T038, T039, T040 (backend) next to T042, T043 (frontend); then T041, and
                T044 → T045 → T046, T047 → T048
```

### User Stories 2, 3 and 4 after Foundational

```text
US2: T052, T053, T054   US3: T062, T063, T064, T065   US4: T071, T072, T073   Platform: T080–T082
```

## Implementation Strategy

### MVP first

1. Phase 1 and Phase 2.
2. Phase 3 (US1): the bell, dropdown and page.
3. Phase 5 (US3): session changes raise notifications, so the MVP shows real data.
4. Stop and validate with quickstart §3, §4 and §7.

US1 alone can be tested with rows inserted by hand, but it is only useful to users with US2 or US3.

### Incremental delivery

1. MVP (US1 + US3).
2. US2: the morning digest (SC-002).
3. US4: preference and unsubscribe (SC-003). Until it ships, every optional email still carries working
   unsubscribe links, since T027 and T028 are foundational; only the endpoint behind them is missing,
   so ship US4 before the emails go to real users.
4. Platform docs, Polish, then the quickstart run.

### Agent hand-off (AGENTS.md)

- **Backend** owns T001, T003–T035, T037–T041, T049–T075, T083–T085, T087–T089. It changes the API shapes only
  through contracts/notifications-api.md.
- **Frontend** owns T002, T036, T042–T048, T076–T079 and T086. It starts after T041 (inbox) and T075
  (preferences) land, or earlier against the contract.
- **Platform** owns T080–T082. It tells the others when `.env.example` changes.
