# Implementation Plan: Enrollment Notifications for Teachers

**Branch**: `025-enrollment-notifications` | **Date**: 2026-12-09 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/025-enrollment-notifications/spec.md`

## Summary

When a student's enrollment becomes Active, the course's teacher gets a "student enrolled" notification in the
same save, delivered live like every notification (022). Enrollments in one course within 5 minutes fold into
one unread notification, and one email follows when that window closes, if the teacher has email notifications
on. Everything reuses the 011 publisher, the 012 combine-and-email-later pattern and the 022 push (research
R1–R5). Backend: a new type, payload, notifier, email job and templates; one call added to the enroll handler.
Frontend: the new type's text, target, icon and translations.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`); TypeScript 6 for the frontend

**Primary Dependencies**: existing only: MediatR 15, EF Core 11, the 011 notification publisher, the 015 job
scheduler, the 009 email outbox with Liquid templates, the 022 notifications hub; frontend: React 19, TanStack
Query 5, i18next

**Storage**: PostgreSQL 17: existing `Notifications` table (type stored as an integer, payload as JSON)

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`); Vitest for the frontend notification text and
target

**Target Platform**: Web API + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Domain (one enum value), Application, Infrastructure (job registration, email templates),
Web. Api: none.

**Schema change**: No (research R3)

**Performance Goals**: the teacher sees a new enrollment within 5 seconds with the app open (SC-001); enrolling
adds one notification lookup and insert or update to the existing save.

**Constraints**: no student email address in any notification, toast or email (FR-002, SC-005); at most one
email per combined notification (SC-004).

**Scale/Scope**: one new notification type end to end; no new endpoint, page or table.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: the notifier, payload, email model and job live in Application; job registration and
  templates in Infrastructure; the Domain change is one enum value. No new project reference.
- [x] **II. Domain**: no entity change; `Notification` is used through its existing factory and methods by the
  publisher.
- [x] **III. Use cases**: `EnrollStudentCommandHandler` calls `IEnrollmentNotifier` before its existing saves;
  failures still return `Result.Failure` before any notification (FR-007). The job handler gets time and data
  through injected services.
- [x] **IV. Endpoints**: none added or changed; no notification is raised by an endpoint (011 FR-004).
- [x] **V. Persistence**: no migration; the existing repository and configuration handle the new type.
- [x] **VI. Tests**: unit tests for the payload, notifier, enroll handler and email job, covering success and
  each skip path (research R9); Vitest for the frontend text and target.
- [x] **VII. Frontend**: changes stay in `src/features/notifications/`; text in en, ro and ru with plural
  forms; no direct `fetch`.
- [x] **VIII. Realtime and email**: live delivery through the existing `NotificationPushInterceptor` after the
  save commits; email through `IEmailOutbox` via `INotificationPublisher.QueueEmail`, never SMTP directly.
- [x] **Quality gates**: `dotnet format --verify-no-changes`, `dotnet build`, unit and architecture tests,
  `npm run lint`, `npm run build`, `npm test`.

**Result**: passes with no exception. Re-checked after Phase 1: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/025-enrollment-notifications/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R9
├── data-model.md        # the new type and payload
├── quickstart.md        # validation scenarios
├── contracts/
│   └── student-enrolled-notification.md
└── checklists/
    └── requirements.md
```

### Source Code (repository root)

```text
src/EducationPlatform.Domain/Enums/NotificationType.cs                 # + StudentEnrolled = 11
src/EducationPlatform.Application/
├── Enrollments/UseCases/Commands/EnrollStudent/
│   └── EnrollStudentCommandHandler.cs                                 # calls IEnrollmentNotifier (R1)
└── Notifications/
    ├── Interfaces/IEnrollmentNotifier.cs                              # new (R2)
    ├── Services/EnrollmentNotifier.cs                                 # new (R2)
    ├── Payloads/StudentEnrolledPayload.cs                             # new (R3)
    ├── Emails/StudentEnrolledEmail.cs                                 # new (R5)
    └── Jobs/SendStudentEnrolledEmail/
        ├── SendStudentEnrolledEmailJob.cs                             # new (R5)
        └── SendStudentEnrolledEmailJobHandler.cs                      # new (R5)
src/EducationPlatform.Infrastructure/
├── Notifications/NotificationServiceCollectionExtensions.cs           # register notifier and job
└── Email/Templates/StudentEnrolled/{en,ro,ru}.{subject,txt,html}.liquid  # new (R6)

tests/EducationPlatform.UnitTests/Application/
├── Notifications/StudentEnrolledPayloadTests.cs
├── Notifications/EnrollmentNotifierTests.cs
├── Notifications/SendStudentEnrolledEmailJobHandlerTests.cs
└── Enrollments/EnrollStudentCommandHandlerTests.cs                    # extended

frontend/education-platform-web/src/
├── features/notifications/types.ts                                    # + StudentEnrolled and payload
├── features/notifications/notification-text.ts                        # + three wordings
├── features/notifications/notification-target.ts                      # + Students tab
├── features/notifications/notification-icons.ts                       # + icon
└── i18n/locales/{en,ro,ru}/translation.json                           # + keys
```

**Structure Decision**: Backend agent owns `src/` and `tests/`; Frontend agent owns the web changes (AGENTS.md).
The contract between them is [contracts/student-enrolled-notification.md](contracts/student-enrolled-notification.md):
the type name and payload fields. No Platform work.

## Complexity Tracking

No exceptions.
