---

description: "Task list for 009 Email Delivery"
---

# Tasks: Email Delivery

**Input**: Design documents from `specs/009-email-delivery/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/email-outbox.md](./contracts/email-outbox.md),
[contracts/configuration.md](./contracts/configuration.md), [quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new behavior.
- SC-002 ("tested with two instances") and SC-003 ("a unit test checks the template set") ask for
  tests by name.
- The transactional and at-most-once guarantees can only be shown by integration tests.

**Organization**: Tasks are grouped by user story in the spec's priority order: US1 (P1), US2 (P1),
US3 (P2). Story labels keep the spec's numbers.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US3)
- `infra/` below is short for `src/EducationPlatform.Infrastructure/`; every task still names the full
  path.

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the new packages.

- [X] T001 Confirm the baseline is green: `dotnet build EducationPlatform.slnx` and the unit, architecture and integration tests.
- [X] T002 Add `MailKit` and `Fluid.Core` (latest stable versions that support `net11.0`) to src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj (research R5, FR-001), and an `<EmbeddedResource Include="Email\Templates\**\*.liquid" />` item.
- [X] T003 [P] Add the generic `Testcontainers` package, at the version already used by `Testcontainers.PostgreSql`, to tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj, for the Mailpit container (research R12).

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The Application contract, the `OutgoingEmails` table, settings and the template renderer.
Every story needs them.

**⚠️ CRITICAL**: No story work can begin until this phase is complete.

### Tests for the foundation

- [X] T004 [P] Test `OutgoingEmail` in tests/EducationPlatform.UnitTests/Infrastructure/Email/OutgoingEmailTests.cs:
  - `Create` rejects each invalid input listed in data-model.md for `OutgoingEmail.Template`, `OutgoingEmail.ToAddress`, `OutgoingEmail.ToName`, `OutgoingEmail.Language`, `OutgoingEmail.ModelJson` and `OutgoingEmail.UnsubscribeUrl`
  - a new email starts Pending, with `NextAttemptAt = CreatedAt`
  - `MarkSent`, `MarkFailed`, `ScheduleRetry` and `MarkInterrupted` follow the data-model.md "State transitions", and each clears `ModelJson` where data-model.md says so
  - a final state refuses every further change
- [X] T005 [P] Test `EmailLanguages.Normalize` in tests/EducationPlatform.UnitTests/Application/Common/EmailLanguagesTests.cs: `en`, `ro` and `ru` map to themselves; `ro-MD` maps to `ro` and `RU` to `ru`; `null`, blank and `de` map to `en` (research R8).
- [X] T006 [P] Test the settings validator in tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailSettingsValidatorTests.cs: each row of contracts/configuration.md, including `RetryDelays.Count >= MaxAttempts - 1`, and Host and From address required outside Development but optional in it.
- [X] T007 [P] Test `EmailTemplateRenderer` in tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateRendererTests.cs:
  - it renders subject, HTML and text from a model's camelCase members, wrapped in the layout
  - `<script>` and `"` in a model value come out encoded in the HTML but plain in the text and subject (FR-005)
  - a missing template file throws a render error that the processor treats as permanent (research R5)
- [X] T008 [P] Add an architecture rule to tests/EducationPlatform.ArchitectureTests/LayerDependencyTests.cs: Application must not depend on `MailKit`, `MimeKit` or `Fluid` (plan Constitution Check I).

### Implementation for the foundation

- [X] T009 [P] Create the Application contract in src/EducationPlatform.Application/Common/Email/, per data-model.md "Application contract types" and contracts/email-outbox.md:
  - `IEmailMessage`
  - `EmailRecipient`, for data-model.md `EmailRecipient.Address` and `EmailRecipient.DisplayName`
  - `EmailOptions`, for data-model.md `EmailOptions.Language` and `EmailOptions.UnsubscribeUrl`
  - `EmailLanguages`, which makes T005 pass
  - `IEmailOutbox`, returning the email ID
- [X] T010 [P] Create `OutgoingEmailStatus` (`Pending = 1`, `Sending = 2`, `Sent = 3`, `Failed = 4`) in src/EducationPlatform.Infrastructure/Email/OutgoingEmailStatus.cs, and `OutgoingEmail` in src/EducationPlatform.Infrastructure/Email/OutgoingEmail.cs. `OutgoingEmail` covers every field in data-model.md: `OutgoingEmail.Id`, `OutgoingEmail.Template`, `OutgoingEmail.ToAddress`, `OutgoingEmail.ToName`, `OutgoingEmail.Language`, `OutgoingEmail.ModelJson`, `OutgoingEmail.UnsubscribeUrl`, `OutgoingEmail.Status`, `OutgoingEmail.Attempts`, `OutgoingEmail.NextAttemptAt`, `OutgoingEmail.LockedUntil`, `OutgoingEmail.LastAttemptAt`, `OutgoingEmail.LastError`, `OutgoingEmail.CreatedAt` and `OutgoingEmail.SentAt`. It has the factory and methods listed there, which make T004 pass.
- [X] T011 Map the entity in src/EducationPlatform.Infrastructure/Persistence/Configurations/OutgoingEmailConfiguration.cs:
  - column types and lengths from data-model.md (`ModelJson` as `jsonb`, `Status` as `int`, `timestamp with time zone` for every time)
  - the three indexes in data-model.md "Table and indexes", including the filtered `Status, LockedUntil` index
  Then add `DbSet<OutgoingEmail> OutgoingEmails` to src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs.
- [X] T012 Generate the migration `AddOutgoingEmails` into src/EducationPlatform.Infrastructure/Persistence/Migrations/ and check that the generated indexes and filter match data-model.md.
- [X] T013 [P] Create `EmailSettings` (nested `Smtp`, `From`, `Sending`) and `EmailSettingsValidator` in src/EducationPlatform.Infrastructure/Email/EmailSettings.cs and src/EducationPlatform.Infrastructure/Email/EmailSettingsValidator.cs, per contracts/configuration.md. This makes T006 pass.
- [X] T014 [P] Create the English layout files src/EducationPlatform.Infrastructure/Email/Templates/_layout.en.html.liquid and src/EducationPlatform.Infrastructure/Email/Templates/_layout.en.txt.liquid:
  - a simple branded wrapper with the From name
  - a `{{ body }}` slot
  - an optional unsubscribe footer shown when `unsubscribeUrl` is set (research R10)
- [X] T015 Create `EmailTemplateCatalog` and `EmailTemplateRenderer` (Fluid, `HtmlEncoder.Default` for HTML, `NullEncoder` for subject and text, parsed once and cached) in src/EducationPlatform.Infrastructure/Email/ (research R5):
  - `EmailTemplateCatalog.cs` maps each `IEmailMessage` type found in the Application assembly to its embedded files, and reports any missing file
  - `EmailTemplateRenderer.cs` makes T007 pass
- [X] T016 Create `EmailServiceCollectionExtensions.AddEmailDelivery(configuration)` in src/EducationPlatform.Infrastructure/Email/EmailServiceCollectionExtensions.cs:
  - binds `Email` with `ValidateOnStart`
  - registers the catalog and renderer as singletons
  - at startup, fails when the catalog reports a missing file
  Call it from src/EducationPlatform.Infrastructure/DependencyInjection.cs after `AddBackgroundJobs`.
- [X] T017 Add the `Email` section to src/EducationPlatform.Api/appsettings.json (non-secret defaults from contracts/configuration.md, no host, user or password) and to src/EducationPlatform.Api/appsettings.Development.json (the Mailpit values from contracts/configuration.md "Development").

**Checkpoint**: The solution builds and the migration applies. T004–T008 pass.

---

## Phase 3: User Story 1 - Queue and send an email (Priority: P1) 🎯 MVP

**Goal**: A use case queues an email in its own save, and a background job sends it once, with
retries.

**Independent Test**: As Admin in Development, `POST /api/dev/test-email`. The email appears in
Mailpit within seconds, and its row is Sent with `ModelJson` cleared. Stopping Mailpit shows the retry
schedule (quickstart §3–§5).

### Tests for User Story 1

- [X] T018 [P] [US1] Unit tests for `EfEmailOutbox` in tests/EducationPlatform.UnitTests/Infrastructure/Email/EfEmailOutboxTests.cs:
  - it adds one `OutgoingEmail` with camelCase `ModelJson` and the language normalized from data-model.md `EmailOptions.Language`
  - it stores data-model.md `EmailOptions.UnsubscribeUrl` on the row
  - it calls `IJobScheduler.Enqueue(new SendDueEmailsJob())` once per scope, however many emails are queued
  - it throws `ArgumentException` for a blank or malformed data-model.md `EmailRecipient.Address`
- [X] T019 [P] [US1] Unit tests for `EmailProcessor` in tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailProcessorTests.cs, with a fake store, a fake `IEmailSender` and a fake `TimeProvider`:
  - every row of research R4's table, and the data-model.md "Retry schedule" (attempts 1–5)
  - `OutgoingEmail.LastError` never contains the address
  - a connection failure counts against the whole batch
  - the per-minute cap from research R7 limits the claim size
- [X] T020 [P] [US1] Unit tests for `SmtpEmailSender` error classification in tests/EducationPlatform.UnitTests/Infrastructure/Email/SmtpEmailSenderTests.cs:
  - MailKit `SmtpCommandException` with a 5xx status is permanent
  - 4xx, `SmtpProtocolException`, `IOException`, `SocketException`, `AuthenticationException` and timeouts are transient (research R4)
  - the MIME message has both parts, the From from settings, and the two `List-Unsubscribe` headers only when an unsubscribe URL is set (research R10)
- [X] T021 [P] [US1] Unit tests for `QueueTestEmailCommandHandler`, its validator and `QueueTestEmailEndpoint` in tests/EducationPlatform.UnitTests/Application/Common/QueueTestEmailCommandHandlerTests.cs and tests/EducationPlatform.UnitTests/Api/Endpoints/Dev/QueueTestEmailEndpointTests.cs:
  - 202 with the ID
  - 400 for an invalid address
  - the outbox is called before `SaveChangesAsync` (contracts/email-outbox.md "Caller rules")
- [X] T022 [P] [US1] Create tests/EducationPlatform.IntegrationTests/MailpitFixture.cs: a generic `axllent/mailpit` container exposing ports 1025 and 8025, with a helper that reads messages through Mailpit's HTTP API.
- [X] T023 [P] [US1] Integration tests in tests/EducationPlatform.IntegrationTests/Email/OutgoingEmailOutboxTests.cs:
  - an enqueue followed by a save stores the row
  - an enqueue followed by a failing save (a unique violation on another entity in the same context) stores nothing, and no job is handed over (US1 scenario 2)
- [X] T024 [P] [US1] Integration tests in tests/EducationPlatform.IntegrationTests/Email/EmailClaimConcurrencyTests.cs (SC-002, FR-004):
  - two `EmailProcessor` instances, each with its own `DbContext`, process 200 Pending rows at the same time
  - a counting fake sender sees each ID exactly once, and every row ends Sent
  - a second case: a row whose data-model.md `OutgoingEmail.LockedUntil` has passed while it is `Sending` is marked Failed ("Interrupted; outcome unknown") by the recovery step and isn't sent (research R6)
- [X] T025 [P] [US1] Integration test in tests/EducationPlatform.IntegrationTests/Email/OutgoingEmailCleanupTests.cs (FR-008):
  - Sent and Failed rows whose data-model.md `OutgoingEmail.LastAttemptAt` is older than `Email:Retention` are deleted
  - newer rows and Pending rows stay
- [X] T026 [P] [US1] Integration test in tests/EducationPlatform.IntegrationTests/Email/SmtpEmailSenderTests.cs, using `MailpitFixture`: `SmtpEmailSender` delivers a rendered message, and Mailpit's API shows the subject, the HTML and text parts, and the `List-Unsubscribe` header when set.

### Implementation for User Story 1

- [X] T027 [US1] Create `OutgoingEmailStore` in src/EducationPlatform.Infrastructure/Email/OutgoingEmailStore.cs:
  - `ClaimDueAsync(limit, now)`: the `FOR UPDATE SKIP LOCKED` statement from research R6, which sets data-model.md `OutgoingEmail.Status` and `OutgoingEmail.LockedUntil`
  - `CountAttemptsSinceAsync(since)`, for research R7, on `OutgoingEmail.LastAttemptAt`
  - `SaveOutcomeAsync`: a conditional update `WHERE Status = Sending`
  - `RecoverStuckAsync(now)`, for research R6
  - `DeleteFinishedBeforeAsync(cutoff)`, for FR-008
  All times come from the caller's `TimeProvider`.
- [X] T028 [P] [US1] Create `IEmailSender` (a send-batch API that keeps one connection open) and `SmtpEmailSender` (MailKit, `Email:Smtp` settings, the classification from research R4, the headers from research R10) in src/EducationPlatform.Infrastructure/Email/IEmailSender.cs and src/EducationPlatform.Infrastructure/Email/SmtpEmailSender.cs. This makes T020 and T026 pass.
- [X] T029 [P] [US1] Create `EmailTelemetry` in src/EducationPlatform.Infrastructure/Email/EmailTelemetry.cs: meter `EducationPlatform.Email` with the counters `email.sent`, `email.retried` and `email.failed`, each tagged `template` (contracts/email-outbox.md "Telemetry"). Register the meter where `JobsTelemetry` is registered.
- [X] T030 [US1] Create `EmailProcessor.ProcessDueAsync` in src/EducationPlatform.Infrastructure/Email/EmailProcessor.cs (research R3, R4, R7):
  - cap check, claim, render, send in one batch, record each outcome
  - set data-model.md `OutgoingEmail.Attempts`, `OutgoingEmail.NextAttemptAt`, `OutgoingEmail.LastError` and `OutgoingEmail.SentAt`
  - log Error with the email ID and template only
  This makes T019 pass.
- [X] T031 [US1] Create `EfEmailOutbox` in src/EducationPlatform.Infrastructure/Email/EfEmailOutbox.cs (research R2):
  - serializes the message with System.Text.Json (camelCase) into data-model.md `OutgoingEmail.ModelJson`
  - takes `OutgoingEmail.Template` from the message type's `TemplateName`
  - takes `OutgoingEmail.ToAddress` and `OutgoingEmail.ToName` from the recipient
  - normalizes `OutgoingEmail.Language`
  - adds the row to the scoped `DbContext` and enqueues `SendDueEmailsJob` once per scope
  This makes T018 pass.
- [X] T032 [US1] Create the jobs in src/EducationPlatform.Infrastructure/Email/:
  - `SendDueEmailsJob.cs`: an empty record, and `SendDueEmailsJobHandler`, which calls the processor once
  - `SweepDueEmails.cs`: an `IRecurringJob` with ID `email.sweep` and cron `* * * * *`. It calls `RecoverStuckAsync`, then the processor until a run claims nothing or the cap is reached
  - `CleanupOutgoingEmails.cs`: ID `email.cleanup`, cron `30 3 * * *`, deleting rows past `Email:Retention`
  Register them in `AddEmailDelivery` with `AddJob<SendDueEmailsJob, SendDueEmailsJobHandler>(maxAttempts: 1)` and `AddRecurringJob<…>`. This makes T023–T025 pass.
- [X] T033 [US1] Register `IEmailOutbox` → `EfEmailOutbox`, `OutgoingEmailStore`, `IEmailSender` → `SmtpEmailSender` and `EmailProcessor` (all scoped) in src/EducationPlatform.Infrastructure/Email/EmailServiceCollectionExtensions.cs.
- [X] T034 [P] [US1] Create the `TestEmail` message (data-model.md `TestEmail.RecipientName`, `TemplateName = "TestEmail"`) in src/EducationPlatform.Application/Common/Email/Messages/TestEmail.cs, and the English templates src/EducationPlatform.Infrastructure/Email/Templates/TestEmail/en.subject.liquid, en.html.liquid and en.txt.liquid.
- [X] T035 [US1] Create `QueueTestEmailCommand`, its handler, validator (`To` a valid address, at most 256 characters; `Language` optional), `QueueTestEmailResult` and `QueueTestEmailError` in src/EducationPlatform.Application/Common/Email/UseCases/Commands/QueueTestEmail/ (research R11). The handler calls `IEmailOutbox.Enqueue` and then `IUnitOfWork.SaveChangesAsync`.
- [X] T036 [US1] Create `QueueTestEmailEndpoint` in src/EducationPlatform.Api/Endpoints/Dev/QueueTestEmailEndpoint.cs, with DTOs in src/EducationPlatform.Api/Endpoints/Dev/DTO/:
  - `Post("/api/dev/test-email")`, `Policies("AdminOnly")`, returning 202 with `{ emailId }`
  - registered only in Development: exclude the type from FastEndpoints discovery otherwise, and wire that in src/EducationPlatform.Api/Program.cs
  This makes T021 pass.

**Checkpoint**: US1 works with English templates. Quickstart §3 step 1–4, §4, §5 and §7 pass, with
Mailpit started by hand (`docker run -p 1025:1025 -p 8025:8025 axllent/mailpit`) until US3 adds it to
compose.

---

## Phase 4: User Story 2 - Localized templates (Priority: P1)

**Goal**: Every email exists in en, ro and ru with HTML and text bodies, picked by the stored language.

**Independent Test**: Queue the test email with `language` `ro`, `ru` and `de`. Mailpit shows the
Romanian, Russian and English versions. The template set test passes (SC-003).

### Tests for User Story 2

- [X] T037 [P] [US2] Create the template set test in tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailTemplateSetTests.cs (SC-003, research R5). For every `IEmailMessage` type in the Application assembly, and for each of en, ro and ru, it checks that:
  - the subject, HTML and text files exist
  - each renders with a sample model built from the record's constructor
  - the subject is one line
  - a model value containing `<b>` is encoded in the HTML
- [X] T038 [P] [US2] Add a test case to tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailProcessorTests.cs: the renderer is called with the row's data-model.md `OutgoingEmail.Language`, so a later language change doesn't affect a queued email (research R8).

### Implementation for User Story 2

- [X] T039 [P] [US2] Add the Romanian and Russian layouts: src/EducationPlatform.Infrastructure/Email/Templates/_layout.ro.html.liquid, _layout.ro.txt.liquid, _layout.ru.html.liquid and _layout.ru.txt.liquid, with the footer text translated.
- [X] T040 [P] [US2] Add the Romanian and Russian `TestEmail` templates: src/EducationPlatform.Infrastructure/Email/Templates/TestEmail/ro.subject.liquid, ro.html.liquid, ro.txt.liquid, ru.subject.liquid, ru.html.liquid and ru.txt.liquid. This makes T037 pass.
- [X] T041 [US2] Make sure `EmailTemplateRenderer` picks the layout and body by `OutgoingEmail.Language` and that the startup catalog check covers all three languages, in src/EducationPlatform.Infrastructure/Email/EmailTemplateRenderer.cs and src/EducationPlatform.Infrastructure/Email/EmailTemplateCatalog.cs. This makes T038 pass.

**Checkpoint**: Quickstart §3 step 5 passes.

---

## Phase 5: User Story 3 - Local mail catcher (Priority: P2)

**Goal**: Developers get Mailpit from `docker compose up` and in the Aspire dashboard. Production takes
SMTP settings only from configuration and secrets.

**Independent Test**: `docker compose up -d` starts Mailpit, the AppHost dashboard links to it, and the
test email shows up there. With `ASPNETCORE_ENVIRONMENT=Production` and no SMTP host, the API refuses
to start (quickstart §8).

### Implementation for User Story 3 (Platform)

- [X] T042 [P] [US3] Add the `mailpit` service to compose.yaml, exactly as in contracts/configuration.md "compose.yaml" (loopback ports 1025 and 8025, no volume).
- [X] T043 [P] [US3] Add `builder.AddExternalService("mailpit", "http://localhost:8025");` to src/EducationPlatform.AppHost/AppHost.cs, next to the existing external services.
- [X] T044 [P] [US3] Add the `Email__*` variable names with empty values to .env.example, plus a comment that the values belong in user secrets or the environment (FR-007).
- [X] T045 [P] [US3] Write docs/email.md per contracts/configuration.md "docs/email.md", and link it from docs/background-jobs.md where the recurring jobs are listed.
- [X] T046 [US3] Add a test case to tests/EducationPlatform.UnitTests/Infrastructure/Email/EmailSettingsValidatorTests.cs: in Production, a missing `Smtp:Host` or `From:Address` fails `ValidateOnStart` with a message that names the key. Also check that `git grep` shows no SMTP user name or password in any committed `appsettings*.json` (quickstart §8).

**Checkpoint**: All quickstart sections can be run.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T047 Run `dotnet format EducationPlatform.slnx --verify-no-changes`, and check CRLF line endings on the new C# and template files (.editorconfig).
- [X] T048 Run `dotnet build EducationPlatform.slnx` and the unit, architecture and integration tests.
- [X] T049 Check the logs from a full integration test run: no recipient address or model value appears in any log line or `LastError` (privacy checklist; research R4, R9).
- [ ] T050 Run quickstart §3–§8 against the local stack, including the two-instance check (§6). *Partly done 2026-12-05: §3 passed by hand (en, ro, ru, and de falling back to en; rows Sent with the model cleared; 400 for a bad address, 401 without a token). §4–§8 are covered by the automated tests (retry schedule, recovery, two processors, retention, Production validation) but not run by hand.*
- [X] T051 Amend .specify/memory/constitution.md Principle VIII so the local services list includes Mailpit, with a PATCH version bump and today's date, in the same change as T042 (constitution Governance).
- [X] T052 Update specs/009-email-delivery/spec.md:
  - Status: Implemented
  - a Known Gaps section:
    - the preferred language waits for 014's `IUserLanguageProvider` (research R8)
    - optional emails and the signed unsubscribe URL wait for 011 (research R10)
    - no admin view or requeue for Failed emails
    - no bounce handling (spec Assumptions)
    - an interrupted send is Failed, not retried (research R6)
    - the Development-only test endpoint is the one HTTP surface (research R11)
  Also note in specs/008-course-invitations/plan.md, under research R1, that 009 is now available for invitation emails.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies.
- **Foundational (Phase 2)**: depends on T002. It blocks every story.
- **US1 (Phase 3)**: depends on Foundational.
- **US2 (Phase 4)**: depends on Foundational and on US1's `TestEmail` (T034) and `EmailProcessor`
  (T030). Its template files can be written earlier.
- **US3 (Phase 5)**: Platform work, independent of US1 and US2 in files. T046 depends on T013.
- **Polish (Phase 6)**: depends on all stories. T051 goes with T042.

### Story completion order

```text
Setup → Foundational → US1 ─▶ US2 ─┐
               └──────────▶ US3 ───┴─▶ Polish
```

### Within each story

- Tests before the code they cover; each implementation task names the test it makes pass.
- Infrastructure: store and sender → processor → outbox → jobs → DI.
- Application: message → command → endpoint.
- `EmailServiceCollectionExtensions.cs` is edited by T016, T032 and T033 in that order.
  `EmailProcessorTests.cs` is edited by T019 and then T038. `EmailSettingsValidatorTests.cs` is edited
  by T006 and then T046.

## Parallel Examples

### Foundational

```text
T004, T005, T006, T007, T008   (five test files)
T009, T010, T013, T014          (separate new files)
```

### User Story 1

```text
Tests:          T018, T019, T020, T021, T022, then T023, T024, T025, T026 once T022 exists
Implementation: T028, T029, T034 next to T027; then T030 → T031 → T032 → T033; T035 → T036
```

### User Story 2 and User Story 3

```text
T039, T040 (template files) and T042, T043, T044, T045 (Platform files) can all run together.
```

## Implementation Strategy

### MVP first

1. Phase 1 and Phase 2.
2. Phase 3 (US1): emails are queued in the business save and sent once, with retries, in English.
3. Stop and validate with quickstart §3–§5, using a hand-started Mailpit.

### Incremental delivery

1. MVP (US1).
2. US2: ro and ru. With this, 008 can add its invitation email per contracts/email-outbox.md "Adding
   an email type".
3. US3: Mailpit in compose and the AppHost, docs.
4. Polish, then the quickstart run.

### Agent hand-off (AGENTS.md)

- **Backend** owns T001–T041, T046–T050 and T052.
- **Platform** owns T042–T045 and T051 (compose, AppHost, `.env.example`, `docs/`, the constitution
  note). It tells the other agents once Mailpit's ports are in compose.
- The frontend isn't affected.
