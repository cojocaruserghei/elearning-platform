# Implementation Plan: Email Delivery

**Branch**: `009-email-delivery` (not created yet; repository convention: `feature/email_delivery`) | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/009-email-delivery/spec.md`

## Summary

The platform gets a transactional email outbox:
- A use case calls `IEmailOutbox.Enqueue(...)` with a typed message. The email is stored as an
  `OutgoingEmails` row in the same save as the business change (FR-001, FR-002).
- After the commit, a 015 background job claims due rows and sends them over SMTP with MailKit.
  Claiming is atomic, with `FOR UPDATE SKIP LOCKED`, so with several API instances each email goes out
  at most once (FR-004).
- A recurring sweep every minute picks up anything the immediate job missed.
- Retries follow the spec's schedule (1, 5, 15 and 60 minutes, 5 attempts). The outbox row tracks them,
  not Hangfire. A permanent SMTP rejection (5xx) or a template error fails the email at once (FR-003,
  Edge Cases).

Templates are Liquid files (Fluid), embedded in Infrastructure. Each has a subject, an HTML body and a
plain-text body in en, ro and ru, with HTML encoding on by default (FR-005). A unit test checks that
every message type has all nine files and that they render (SC-003).

Optional emails can carry a `List-Unsubscribe` link. 011 supplies the signed URL (FR-006).

Locally, Mailpit runs in `compose.yaml` and appears in the AppHost, and Development points SMTP at it
(US3). Sent and Failed rows are deleted 30 days after their last attempt (FR-008), and their model
data is cleared as soon as they finish (research R9).

009 ships no business email of its own: 008 and 011 add theirs. To prove the pipeline, it has one
`TestEmail` message and a Development-only endpoint, `POST /api/dev/test-email`, that queues it
(research R11).

See [research.md](./research.md) for each decision.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`)

**Primary Dependencies**:
- Existing: EF Core + Npgsql, Hangfire through the 015 abstractions (`IJobScheduler`, `IJobHandler<>`,
  `IRecurringJob`), the Options pattern with validation on start
- **New in Infrastructure**:
  - `MailKit`, the SMTP client the spec names in FR-001
  - `Fluid.Core`, for Liquid templates with an HTML encoder (research R5)
- **New in the integration tests**: `Testcontainers` with a generic Mailpit container, for a real SMTP
  round trip (research R12)

**Storage**: PostgreSQL 17. New `OutgoingEmails` table (data-model.md). Migration `AddOutgoingEmails`.

**Testing**:
- xUnit + Moq unit tests:
  - the outbox, renderer, retry schedule and error classification
  - the sender, with MailKit behind a small seam
  - options validation
  - the template set test (SC-003)
- Testcontainers integration tests:
  - same-transaction storage, and nothing stored on a rollback
  - two processors claiming at once, each email sent once (SC-002)
  - cleanup
  - a real send to Mailpit
- NetArchTest stays green

**Target Platform**: Web API (Kestrel, Aspire AppHost). No frontend changes.

**Project Type**: Web application (Clean Architecture backend). Backend-only feature with Platform
work.

**Layers touched**:
- Application: `Common/Email` interfaces and message records
- Infrastructure: the `Email/` folder, persistence, jobs, templates and options
- Api: one Development-only endpoint and settings
- Platform: `compose.yaml`, AppHost, `.env.example`, `docs/email.md`

Domain is unchanged.

**Schema change**: Yes, one new table (`AddOutgoingEmails`).

**Performance Goals**:
- SC-001: 99% of emails reach SMTP within 60 seconds. The immediate job starts within the 5-second
  Hangfire poll, and the sweep catches leftovers within a minute.
- Batches of 100 per run, with a configurable cap per minute across instances (Edge Cases, research
  R7).
- One SMTP connection per batch.

**Constraints**:
- At most one send per email, even with several instances (FR-004, SC-002)
- No email when the business save fails
- No SMTP credentials in source (FR-007)
- No recipient address or model data in logs (privacy checklist)
- Message models hold display data only; secrets such as invitation tokens are cleared when the email
  finishes (research R9)

**Scale/Scope**:
- 1 table
- 2 Application interfaces
- about 12 Infrastructure types
- 1 immediate job, 2 recurring jobs (sweep, cleanup)
- 1 layout and 1 test template in 3 languages
- 1 Development-only endpoint
- 1 compose service and 1 AppHost resource

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**:
  - Application declares `IEmailOutbox` and the message contract (`IEmailMessage` records) in
    `Common/Email`. It references no mail or template package.
  - MailKit, Fluid, the EF entity and the jobs live in Infrastructure.
  - The Development-only endpoint is in Api.
  - The architecture tests gain a rule: Application must not reference `MailKit`, `MimeKit` or `Fluid`.
- [x] **II. Domain**: no change. `OutgoingEmail` is an Infrastructure persistence type, as the spec
  says ("Infrastructure persistence"), like Hangfire's tables. It is not a business entity.
- [x] **III. Use cases**: there are no new use cases. Use cases in other features call
  `IEmailOutbox.Enqueue` before `IUnitOfWork.SaveChangesAsync`. Time comes from `TimeProvider`
  everywhere, including retry scheduling and cleanup.
- [x] **IV. Endpoints**:
  - `POST /api/dev/test-email` is sealed, `AdminOnly`, and mapped only in Development (research R11).
  - It sends a command, `QueueTestEmailCommand` in `Application/Common/Email/UseCases/`, through
    MediatR.
  - DTOs go in `Endpoints/Dev/DTO/`.
- [x] **V. Persistence**:
  - `OutgoingEmailConfiguration` in `Persistence/Configurations`, and the `AddOutgoingEmails`
    migration.
  - Claiming uses one raw SQL statement in the Infrastructure repository (research R6).
  - SMTP secrets come from user secrets or environment variables.
- [x] **VI. Tests**: unit tests for each new type, integration tests for the transactional and
  concurrency guarantees, and the template set test.
- [x] **VII. Frontend**: not touched.
- [x] **VIII. External services**:
  - Mailpit joins `compose.yaml` and the AppHost, like PostgreSQL, Redis and LiveKit.
  - SMTP is wrapped in `Infrastructure/Email`, as LiveKit is in `Infrastructure/LiveKit`.
- [x] **Quality gates**: `dotnet format`, build, unit, architecture and integration tests.

**Result**: pass. No exceptions.

**Re-check after Phase 1 design**: still a pass.
- The data model adds one Infrastructure-owned table.
- The contract is an in-process Application interface plus configuration, and the only HTTP surface is
  Development-only.
- Platform files change only as the spec's Platform Work section lists.

## Project Structure

### Documentation (this feature)

```text
specs/009-email-delivery/
├── spec.md              # Feature spec (input)
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R13
├── data-model.md        # Phase 1: OutgoingEmail, states, retry schedule, message contract
├── quickstart.md        # Phase 1: end-to-end validation guide
├── contracts/
│   ├── email-outbox.md  # Phase 1: IEmailOutbox, IEmailMessage, how 008/011 add an email
│   └── configuration.md # Phase 1: Email:* settings, compose and AppHost
├── checklists/          # Reviewer-owned (privacy, security, testing)
└── tasks.md             # Phase 2 (/speckit-tasks; not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   └── Common/Email/                                                       # NEW
│       ├── IEmailOutbox.cs                                                 # Enqueue(message, recipient, options)
│       ├── IEmailMessage.cs                                                # marker + TemplateName
│       ├── EmailRecipient.cs                                               # address + optional display name
│       ├── EmailLanguages.cs                                               # en/ro/ru, Normalize(), fallback en (R8)
│       ├── EmailOptions.cs                                                 # language, unsubscribe URL (R10)
│       ├── Messages/TestEmail.cs                                           # the one 009 message (R11)
│       └── UseCases/Commands/QueueTestEmail/                               # Command, Handler, Validator, Result, Error
├── EducationPlatform.Infrastructure/
│   ├── Email/                                                              # NEW
│   │   ├── OutgoingEmail.cs                                                # persistence type (data-model.md)
│   │   ├── OutgoingEmailStatus.cs                                          # Pending, Sending, Sent, Failed
│   │   ├── EfEmailOutbox.cs                                                # IEmailOutbox: add row + enqueue job (R2)
│   │   ├── OutgoingEmailStore.cs                                           # claim (SKIP LOCKED), complete, reschedule, cleanup (R6)
│   │   ├── EmailProcessor.cs                                               # claim → render → send → record (R3, R4)
│   │   ├── SendDueEmailsJob.cs (+ Handler)                                 # immediate job, empty payload
│   │   ├── SweepDueEmails.cs                                               # recurring, every minute
│   │   ├── CleanupOutgoingEmails.cs                                        # recurring, daily (FR-008)
│   │   ├── RecoverStuckEmails.cs                                           # part of the sweep: expired Sending → Failed (R6)
│   │   ├── IEmailSender.cs, SmtpEmailSender.cs                             # MailKit (FR-001), error classification (R4)
│   │   ├── EmailTemplateRenderer.cs                                        # Fluid, HtmlEncoder, layout (R5)
│   │   ├── EmailTemplateCatalog.cs                                         # message type ↔ template files
│   │   ├── Templates/_layout.{en,ro,ru}.{html,txt}.liquid                  # embedded resources
│   │   ├── Templates/TestEmail/{en,ro,ru}.{subject,html,txt}.liquid        # embedded resources
│   │   ├── EmailSettings.cs (+ Validator)                                  # Email:* options (contracts/configuration.md)
│   │   ├── EmailTelemetry.cs                                               # counters: sent, retried, failed
│   │   └── EmailServiceCollectionExtensions.cs                             # AddEmailDelivery(configuration)
│   ├── Persistence/Configurations/OutgoingEmailConfiguration.cs            # NEW
│   ├── Persistence/Migrations/<timestamp>_AddOutgoingEmails.cs             # NEW
│   ├── Persistence/EducationPlatformDbContext.cs                           # MODIFIED (DbSet)
│   ├── DependencyInjection.cs                                              # MODIFIED (AddEmailDelivery)
│   └── EducationPlatform.Infrastructure.csproj                             # MODIFIED (MailKit, Fluid.Core, embedded templates)
├── EducationPlatform.Api/
│   ├── Endpoints/Dev/QueueTestEmailEndpoint.cs (+ DTO/)                    # NEW, Development only (R11)
│   ├── appsettings.json                                                    # MODIFIED (Email section, no secrets)
│   └── appsettings.Development.json                                        # MODIFIED (Mailpit: localhost:1025)
└── EducationPlatform.AppHost/AppHost.cs                                    # MODIFIED (mailpit external service) — Platform

compose.yaml                                                                # MODIFIED (mailpit) — Platform
.env.example                                                                # MODIFIED (Email__* names, no values) — Platform
docs/email.md                                                               # NEW — Platform

tests/
├── EducationPlatform.UnitTests/
│   └── Infrastructure/Email/                                               # NEW (outbox, processor, retry, renderer, sender, settings)
│       └── EmailTemplateSetTests.cs                                        # SC-003
├── EducationPlatform.ArchitectureTests/                                    # MODIFIED (Application must not use MailKit/MimeKit/Fluid)
└── EducationPlatform.IntegrationTests/
    ├── Email/OutgoingEmailOutboxTests.cs                                   # NEW (same save; rollback stores nothing)
    ├── Email/EmailClaimConcurrencyTests.cs                                 # NEW (SC-002)
    ├── Email/OutgoingEmailCleanupTests.cs                                  # NEW (FR-008)
    ├── Email/SmtpEmailSenderTests.cs                                       # NEW (Mailpit container)
    └── MailpitFixture.cs                                                   # NEW
```

The unit tests mirror the source layout. `Infrastructure/Email/` is a new folder in the unit tests,
next to the existing `Api/Services/`.

**Structure Decision**:
- **Application**: email is a cross-cutting service, so its interfaces go in `Application/Common/Email`,
  next to `Common/Jobs`. Each feature defines its own message records (008 adds
  `CourseInvitations/Emails/CourseInvitationEmail`). 009 owns only the contract and
  `TestEmail`.
- **Infrastructure**: all mail code is in `Infrastructure/Email`, following `Infrastructure/Jobs` and
  `Infrastructure/LiveKit`.
- **Agent hand-off (AGENTS.md)**:
  - Platform owns `compose.yaml`, the AppHost, `.env.example` and `docs/email.md`, against
    [contracts/configuration.md](./contracts/configuration.md).
  - Backend owns the rest.
  - Platform tells Backend and Frontend once Mailpit's ports exist. The frontend isn't affected.

## Complexity Tracking

No constitution violations. Two deviations from the spec's wording are recorded in research and
data-model.md:

| Choice | Why | Alternative rejected because |
|--------|-----|------------------------------|
| A fourth status, `Sending`, beyond the spec's Pending, Sent and Failed (research R6) | Marks a claimed row, so two instances never send it and a crash during a send is visible | A lease column alone can't tell "being sent" from "due"; re-sending after a crash would break FR-004 |
| A Development-only `POST /api/dev/test-email` endpoint, where the spec says "No HTTP endpoints" (research R11) | 009 ships no business email, so the US1 and US3 checks need some way to queue one | Waiting for 008 leaves 009 unverifiable by hand; a CLI tool would need its own host and configuration |
