# Implementation Plan: Notifications

**Branch**: `011-notifications` (not created yet; repository convention: `feature/notifications`) | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/011-notifications/spec.md`

## Summary

Users get in-app notifications with a bell, and optional emails through 009:
- Use cases call `INotificationPublisher.PublishAsync(...)` before their own save. The notification
  rows and any email go into the same transaction (FR-004, research R1).
- 003's create, reschedule and cancel handlers notify the course's Active-enrollment students through
  `ISessionChangeNotifier` (003 FR-015, research R2).
- A 015 recurring job at 07:00 UTC sends each teacher and student with sessions today one combined
  digest, in the app and by email. A unique `DedupKey` makes it at most one per user per day, even with
  two instances (FR-003, SC-002, research R6).
- One `EmailNotificationsEnabled` preference (default on) controls every optional email. Each optional
  email carries a signed HMAC unsubscribe token: a one-click `List-Unsubscribe` header to the API, and a
  footer link to a confirmation page (FR-005, FR-006, research R8–R10).
- The frontend replaces the static bell with a live one (unread count polled every 60 seconds while the
  tab is visible), adds `/notifications`, a Notifications section on `/settings`, and a public
  `/unsubscribe` page (FR-007, research R12, R15).
- Notifications are deleted after 180 days by a cleanup job (FR-009, research R13).

008, 012 and 013 aren't built yet. 011 defines their notification types, frontend texts and targets,
and the in-app combining rule for materials (FR-008), so each of them only adds a notifier call when it
is built (research R7, R16). 014 isn't built either: emails use English until it adds the preferred
language, which the recipient directory then reads (FR-010, research R3).

See [research.md](./research.md) for each decision.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`); TypeScript 5 with React 19 (Vite)

**Primary Dependencies**:
- Backend, existing: EF Core + Npgsql, MediatR, FluentValidation, FastEndpoints, 015 jobs
  (`IRecurringJob`), 009 email (`IEmailOutbox`, Fluid templates), ASP.NET Core rate limiting
- Frontend, existing: TanStack Query 5, React Router 7, i18next, lucide-react, Vitest
- No new packages. HMAC uses `System.Security.Cryptography`.

**Storage**: PostgreSQL 17. New tables `Notifications` and `NotificationPreferences` (Domain entities),
one new nullable column on 009's `OutgoingEmails`. Migrations `AddNotifications` and
`AddUnsubscribePageUrl` (data-model.md).

**Testing**:
- xUnit + Moq unit tests:
  - the `Notification` and `NotificationPreferences` entities
  - the publisher: active users only, the email opt-out, language, combining with a fake clock
  - `SessionChangeNotifier`, and the three 003 handlers calling it before the save
  - the digest use case: the window edges, teacher plus student in one digest, nothing for empty
    users, skipping existing keys
  - the token signer: valid, tampered, other user's, unknown key, rotation (testing checklist CHK005)
  - every new query and command handler, validator and endpoint
  - the 009 template set test covers the four new email types
- Testcontainers integration tests:
  - publish then save stores rows and emails; a failed save stores neither
  - two digest runs at once give one digest per user (SC-002)
  - the recipient directory query (inactive users left out, missing preference means enabled)
  - cleanup after 180 days
  - unread count and mark-all-read against PostgreSQL
- Frontend: Vitest for the payload-to-text and payload-to-route mapping, the "99+" format, and the
  polling options
- NetArchTest stays green

**Target Platform**: Web API (Kestrel, Aspire AppHost) and the React SPA

**Project Type**: Web application, backend and frontend

**Layers touched**:
- Domain: `Notification`, `NotificationPreferences`, `NotificationType`
- Application: `Notifications/` (publisher, session change notifier, payloads, email messages, use
  cases, interfaces); the three 003 handlers; `IEnrollmentRepository` gains one method; 009's
  `EmailOptions` gains `UnsubscribePageUrl`
- Infrastructure: repositories, the recipient directory, the digest query, the token signer, two
  recurring jobs, EF configurations, templates; 009's sender and layouts read the page URL
- Api: `Endpoints/Notifications/` (7 endpoints), a rate-limit policy, settings
- Frontend: `features/notifications`, three pages, the header bell, routes, translations

**Schema change**: Yes, two new tables and one new column.

**Performance Goals**:
- SC-001: a session change shows in the bell within 60 seconds (one poll) and reaches the inbox within
  2 minutes (009 sends within about 60 seconds).
- A session change publishes with one recipient query and one `AddRange`, whatever the course size.
- Unread count is an indexed `COUNT` (research R12).
- The digest saves in chunks of 50 users (research R6).

**Constraints**:
- Own notifications only; another user's ID gets 404 (research R11)
- Notifications and emails exist only if the caller's save succeeds (FR-004)
- At most one digest per user per UTC day (FR-003)
- No HTML or secrets in payloads; the client renders text (research R4)
- Unsubscribe tokens never logged; the signing keys never in `appsettings.json` outside Development
  (research R9)
- All times from `TimeProvider`

**Scale/Scope**:
- 2 tables, 1 column
- 9 notification types; 4 email types (36 templates)
- 7 endpoints
- 2 recurring jobs (`notifications.daily-digest`, `notifications.cleanup`)
- 3 frontend pages, 1 header component

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md` (version 1.0.2):

- [x] **I. Layers**:
  - Domain holds the two entities and the enum.
  - Application declares `INotificationPublisher`, `ISessionChangeNotifier`, `INotificationRepository`,
    `INotificationPreferencesRepository`, `IRecipientDirectory`, `IDailyDigestQuery` and
    `IUnsubscribeLinks`, and implements the publisher and notifier (they are business rules).
  - Infrastructure implements the repositories, the directory, the digest query, the token signer and
    the jobs.
  - Api holds the endpoints. The architecture tests need no new rule.
- [x] **II. Domain**: `Notification` and `NotificationPreferences` are sealed, with private setters,
  factories and methods (`MarkRead`, `IncrementCount`, `SetEmailNotifications`). Times are passed in.
- [x] **III. Use cases**: one folder per use case under `Application/Notifications/UseCases/`:
  `GetMyNotifications`, `GetUnreadCount`, `MarkNotificationRead`, `MarkAllNotificationsRead`,
  `GetNotificationPreferences`, `UpdateNotificationPreferences`, `Unsubscribe`, `SendDailyDigests`.
  Expected failures are `Result.Failure`. `TimeProvider` and `ICurrentUser` are injected.
- [x] **IV. Endpoints**: thin FastEndpoints classes in `Endpoints/Notifications/`, DTOs in `DTO/`,
  `AuthenticatedUser` policy, except the anonymous, rate-limited unsubscribe endpoint.
- [x] **V. Persistence**: two configurations, two migrations, the unique filtered `DedupKey` index
  translated by the existing `UniqueConstraintViolationException`. Signing keys from user secrets or
  the environment.
- [x] **VI. Tests**: unit tests for each new type and handler; integration tests for the transaction,
  digest uniqueness (SC-002) and the SQL queries.
- [x] **VII. Frontend**: code in `features/notifications/{api,hooks,components}` and `pages/`; HTTP
  through `lib/api-client.ts`; server data through TanStack Query hooks; every text in en, ro and ru.
- [x] **VIII. External services**: email goes through 009's outbox only. No new local service.
- [x] **Quality gates**: `dotnet format`, build, unit, architecture and integration tests;
  `npm run lint`, `npm run test` and `npm run build`.

**Result**: pass. One deviation from the spec's wording, recorded under Complexity Tracking.

**Re-check after Phase 1 design**: still a pass.
- The data model adds two Domain entities with their own configurations, and one nullable column to
  an Infrastructure table.
- The HTTP contract matches the spec's API Surface. The only change is the extra 429 on the anonymous
  endpoint.
- The 009 change (`UnsubscribePageUrl`) is additive and keeps 009's contract working for existing
  callers.

## Project Structure

### Documentation (this feature)

```text
specs/011-notifications/
├── spec.md                         # Feature spec (input)
├── plan.md                         # This file
├── research.md                     # Phase 0: decisions R1–R16
├── data-model.md                   # Phase 1: entities, payloads, indexes, digest window
├── quickstart.md                   # Phase 1: end-to-end validation guide
├── contracts/
│   ├── notifications-api.md        # Phase 1: the 7 endpoints
│   ├── notification-publisher.md   # Phase 1: INotificationPublisher, notifiers, types, how 008/012/013 plug in
│   └── configuration.md            # Phase 1: Notifications:* settings, jobs
├── checklists/                     # Reviewer-owned (privacy, security, testing, ux)
└── tasks.md                        # Phase 2 (/speckit-tasks; not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/Notification.cs                                            # NEW
│   ├── Entities/NotificationPreferences.cs                                 # NEW
│   └── Enums/NotificationType.cs                                           # NEW (9 values)
├── EducationPlatform.Application/
│   ├── Notifications/                                                      # NEW
│   │   ├── Interfaces/                                                     # INotificationPublisher, ISessionChangeNotifier,
│   │   │                                                                   # INotificationRepository, INotificationPreferencesRepository,
│   │   │                                                                   # IRecipientDirectory, IDailyDigestQuery, IUnsubscribeLinks
│   │   ├── NotificationRequest.cs, Recipient.cs                            # publisher input, directory output
│   │   ├── Payloads/                                                       # one record per type (R4)
│   │   ├── Emails/                                                         # DailyDigestEmail, Session{Scheduled,Rescheduled,Cancelled}Email
│   │   ├── Services/NotificationPublisher.cs                               # R1, R3, R7
│   │   ├── Services/SessionChangeNotifier.cs                               # R2
│   │   └── UseCases/
│   │       ├── Queries/GetMyNotifications/, GetUnreadCount/, GetNotificationPreferences/
│   │       └── Commands/MarkNotificationRead/, MarkAllNotificationsRead/,
│   │           UpdateNotificationPreferences/, Unsubscribe/, SendDailyDigests/
│   ├── CourseSessions/UseCases/Commands/{Create,Reschedule,Cancel}CourseSession/*Handler.cs  # MODIFIED (call the notifier)
│   ├── Enrollments/Interfaces/IEnrollmentRepository.cs                     # MODIFIED (GetActiveStudentIdsAsync)
│   └── Common/Email/EmailOptions.cs                                        # MODIFIED (UnsubscribePageUrl, R10)
├── EducationPlatform.Infrastructure/
│   ├── Notifications/                                                      # NEW
│   │   ├── NotificationRepository.cs, NotificationPreferencesRepository.cs
│   │   ├── RecipientDirectory.cs                                           # R3, one query
│   │   ├── DailyDigestQuery.cs                                             # R6, one query
│   │   ├── UnsubscribeTokenSigner.cs, UnsubscribeLinks.cs                  # R9, R10
│   │   ├── NotificationSettings.cs (+ Validator)                           # contracts/configuration.md
│   │   ├── DailyDigestJob.cs                                               # recurring, 07:00 UTC
│   │   ├── CleanupNotifications.cs                                         # recurring, daily (FR-009)
│   │   └── NotificationServiceCollectionExtensions.cs                      # AddNotifications(configuration)
│   ├── Email/                                                              # MODIFIED (009): OutgoingEmail.UnsubscribePageUrl, sender, layouts
│   ├── Email/Templates/{DailyDigest,SessionScheduled,SessionRescheduled,SessionCancelled}/  # NEW, 9 files each
│   ├── Persistence/Configurations/Notification*Configuration.cs           # NEW (2)
│   ├── Persistence/Migrations/<timestamp>_AddNotifications.cs              # NEW
│   ├── Persistence/Migrations/<timestamp>_AddUnsubscribePageUrl.cs         # NEW
│   ├── Persistence/EducationPlatformDbContext.cs                           # MODIFIED (2 DbSets)
│   ├── Repositories/EnrollmentRepository.cs                                # MODIFIED
│   └── DependencyInjection.cs                                              # MODIFIED
├── EducationPlatform.Api/
│   ├── Endpoints/Notifications/ (+ DTO/)                                   # NEW, 7 endpoints
│   ├── Services/UnsubscribeRateLimiting.cs                                 # NEW (R10)
│   ├── Program.cs                                                          # MODIFIED (rate limiter)
│   └── appsettings{,.Development}.json                                     # MODIFIED (Notifications section)

frontend/education-platform-web/src/
├── features/notifications/                                                 # NEW
│   ├── types.ts, notification-text.ts (+ .test.ts), notification-target.ts (+ .test.ts)
│   ├── api/notifications-api.ts
│   ├── hooks/use-unread-count.ts, use-notifications.ts, use-notification-mutations.ts,
│   │   use-notification-preferences.ts
│   └── components/NotificationBell.tsx, NotificationItem.tsx, NotificationList.tsx,
│       EmailNotificationsSwitch.tsx
├── pages/NotificationsPage.tsx, SettingsPage.tsx, UnsubscribePage.tsx      # NEW
├── components/layout/AppHeader.tsx                                         # MODIFIED (NotificationBell)
├── App.tsx                                                                 # MODIFIED (routes)
└── i18n/locales/{en,ro,ru}/translation.json                                # MODIFIED

docs/notifications.md                                                       # NEW — Platform
.env.example                                                                # MODIFIED (Notifications__* names) — Platform

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/NotificationTests.cs, NotificationPreferencesTests.cs
│   ├── Application/Notifications/                                          # publisher, notifier, use cases
│   ├── Application/CourseSessions/                                         # MODIFIED (handlers call the notifier)
│   ├── Infrastructure/Notifications/                                       # token signer, settings validator
│   └── Api/Endpoints/Notifications/
└── EducationPlatform.IntegrationTests/Notifications/                       # NEW (transaction, digest SC-002, directory, cleanup)
```

**Structure Decision**:
- **Application/Notifications** is a feature folder, like `Enrollments`. The publisher is
  cross-cutting, but its rules (preferences, recipients, combining) are this feature's.
- **Agent hand-off (AGENTS.md)**:
  - Backend builds the API first against [contracts/notifications-api.md](./contracts/notifications-api.md),
    then Frontend builds `features/notifications` against the same file.
  - Platform writes `docs/notifications.md` and adds the `Notifications__*` names to `.env.example`.
  - The 009 change (`UnsubscribePageUrl`) is Backend work in 009's folders, done in this feature.

## Complexity Tracking

| Choice | Why | Alternative rejected because |
|--------|-----|------------------------------|
| The unsubscribe page asks for a click instead of acting when opened (spec US4 scenario 2, research R10) | Link scanners and mail security tools open links and run pages; acting on load would turn off emails nobody asked to stop | Acting on GET is exactly the prefetch problem the security checklist raises (CHK002). Mail clients still get true one-click through the POST-only `List-Unsubscribe` header |
| A second unsubscribe URL in 009 (`UnsubscribePageUrl`, research R10) | The header must reach the API (mail clients POST to it); the footer link must open the frontend page | One URL can't be both: the SPA host can't take a POST, and an API URL in the body would show users a bare response |
| `MaterialAdded` combined emails left to 012 (research R7) | 012 has no code yet; its email type and templates belong to it | Building them now ships templates with no caller and no way to check them by hand |
