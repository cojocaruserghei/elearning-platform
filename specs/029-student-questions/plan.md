# Implementation Plan: Student Questions to the Course Teacher

**Branch**: `029-student-questions` | **Date**: 2026-12-13 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/029-student-questions/spec.md`

## Summary

An enrolled student asks the course's teacher a question, optionally about a recording (with a time), a document, an FAQ
entry or a chat message, and both write under it until one of them marks it resolved. Only the student who asked and the
course's current teacher can see any of it; Admins can't.

The backend gets two tables (the question and its messages), an access service that never looks at the Admin role (research
R3), and eight use cases under `Courses/Questions`. Writes lock the question row so that messages, resolving and deleting
can't cross (R4). The source is kept as a snapshot, so questions outlive it (R7). Two notification types follow the
combining and delayed email of 025 (R9). The frontend gets a `questions` feature with one tab in each course view, and
small additions so a source opens at the right moment, entry or message (R8).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: existing only: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, ASP.NET
Identity, the 011 notification publisher, the 009 email outbox with Liquid templates, the 015 jobs, the 022 notifications
hub; frontend: React 19, TanStack Query 5, React Router 7, i18next

**Storage**: PostgreSQL 17: new tables `CourseQuestions` and `CourseQuestionMessages`; existing `Notifications` table
(type as integer, payload as JSON)

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), integration tests against PostgreSQL
(`tests/EducationPlatform.IntegrationTests`), architecture tests; Vitest for the frontend

**Target Platform**: Web API (Kestrel, orchestrated by Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Domain (two entities, one owned value, two enums, two enum values), Application (use cases, access,
source resolver, notifier, jobs, emails, one extended chat query), Infrastructure (configurations, repository, migration,
templates, registration), Api (eight endpoints, one extended), Web (questions feature, both course views, notifications,
recordings, FAQ, chat page, i18n)

**Schema change**: Yes: migration `AddCourseQuestions`

**Performance Goals**: the notification arrives within 5 seconds with the app open (SC-005); a list page takes a fixed
number of queries whatever its size (questions, names, and one per kind of source present).

**Constraints**: only the student who asked and the current teacher can read or learn of a question (SC-003); message text
stays out of notifications, emails, job arguments and logs (SC-006).

**Scale/Scope**: 8 new endpoints and 1 extended, 2 tables, 2 notification types, 2 jobs, 6 email template sets (2 types in 3
languages), 1 frontend feature. Expected volume is low: tens of questions per course and a few messages each. The lists and
conversations are loaded in parts, so a larger course still works.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: entities and enums in Domain; use cases, access, resolver, notifier, payloads and email models in
  Application; EF configuration, repository, locks, migration and templates in Infrastructure; endpoints in Api. No new
  project reference.
- [x] **II. Domain**: both entities are sealed with a private constructor and `private set`, made by factories that throw
  `ArgumentException`, changed only through methods, with the time passed in. The question doesn't expose its messages as a
  collection, like `LiveClassroom` and `ClassroomMessage` (research R1).
- [x] **III. Use cases**: one folder each with Command or Query, Handler, Validator, Result and Error; expected failures are
  `Result.Failure`; `TimeProvider` and `ICurrentUser` injected; saved through `IUnitOfWork`.
- [x] **IV. Endpoints**: one class per action in `Endpoints/Questions/`, DTOs in `DTO/`, policy `AuthenticatedUser`, every
  `Error` value mapped, ownership checked in the handler.
- [x] **V. Persistence**: two `IEntityTypeConfiguration` classes, `CourseQuestionRepository` behind
  `ICourseQuestionRepository`, migration `AddCourseQuestions`. The row lock and the advisory lock stay inside the repository.
- [x] **VI. Tests**: entities, services, handlers, validators and endpoints (success and each error), repository and locks
  against PostgreSQL, Vitest for the frontend (research R16).
- [x] **VII. Frontend**: `src/features/questions/{api,hooks,components}`; HTTP through `api-client.ts` and TanStack Query hooks;
  the pages keep their route guards; text in en, ro and ru.
- [x] **VIII. Realtime and email**: live delivery through the existing `NotificationPushInterceptor` after the commit; email
  through `INotificationPublisher` and `IEmailOutbox`. No change to `ClassroomHub`, `NotificationsHub` or LiveKit.
- [x] **Quality gates**: `dotnet format --verify-no-changes`, `dotnet build`, unit and architecture tests, `npm run lint`,
  `npm run build`, `npm test`.

**Result**: passes with no exception. Re-checked after Phase 1 design: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/029-student-questions/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R16
├── data-model.md        # question, message, source, states, checks, notification types
├── quickstart.md        # validation scenarios
├── contracts/
│   ├── questions-api.md
│   ├── questions-ui.md
│   └── notifications.md
├── checklists/
│   └── requirements.md
└── tasks.md             # /speckit-tasks output
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/CourseQuestion.cs, CourseQuestionMessage.cs, QuestionSource.cs      # NEW
│   ├── Enums/QuestionStatus.cs, QuestionSourceKind.cs                               # NEW
│   └── Enums/NotificationType.cs                                                    # MODIFIED: StudentQuestion, QuestionAnswered
├── EducationPlatform.Application/
│   ├── Courses/
│   │   ├── Interfaces/ICourseQuestionRepository.cs                                  # NEW
│   │   └── Questions/                                                               # NEW
│   │       ├── Models/QuestionListItem.cs, QuestionConversation.cs
│   │       ├── Services/CourseQuestionAccess.cs, QuestionSourceResolver.cs
│   │       └── UseCases/
│   │           ├── Commands/AskQuestion/, SendFollowUp/, SendReply/, CorrectReply/, ResolveQuestion/, DeleteQuestion/
│   │           └── Queries/GetCourseQuestions/, GetQuestionMessages/
│   ├── LiveClassrooms/
│   │   ├── Interfaces/IClassroomMessageRepository.cs                                # MODIFIED: one message by ID, its position
│   │   └── UseCases/Queries/GetClassroomChatHistory/                                # MODIFIED: optional MessageId
│   └── Notifications/
│       ├── Interfaces/IQuestionNotifier.cs                                          # NEW
│       ├── Services/QuestionNotifier.cs                                             # NEW
│       ├── Payloads/StudentQuestionPayload.cs, QuestionAnsweredPayload.cs           # NEW
│       ├── Emails/StudentQuestionEmail.cs, QuestionAnsweredEmail.cs                 # NEW
│       └── Jobs/SendStudentQuestionEmail/, SendQuestionAnsweredEmail/               # NEW
├── EducationPlatform.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/CourseQuestionConfiguration.cs, CourseQuestionMessageConfiguration.cs   # NEW
│   │   ├── Repositories/CourseQuestionRepository.cs                                 # NEW
│   │   ├── Repositories/ClassroomMessageRepository.cs                               # MODIFIED
│   │   ├── EducationPlatformDbContext.cs                                            # MODIFIED: two DbSets
│   │   └── Migrations/<timestamp>_AddCourseQuestions.cs                             # NEW
│   ├── Email/Templates/StudentQuestion/, QuestionAnswered/                          # NEW: {en,ro,ru}.{subject,txt,html}.liquid
│   ├── Notifications/NotificationServiceCollectionExtensions.cs                     # MODIFIED: notifier, two jobs
│   └── DependencyInjection.cs                                                       # MODIFIED: repository, access, resolver
└── EducationPlatform.Api/Endpoints/
    ├── Questions/                                                                   # NEW
    │   ├── AskQuestionEndpoint.cs, GetCourseQuestionsEndpoint.cs, GetQuestionMessagesEndpoint.cs
    │   ├── SendFollowUpEndpoint.cs, SendReplyEndpoint.cs, CorrectReplyEndpoint.cs
    │   ├── ResolveQuestionEndpoint.cs, DeleteQuestionEndpoint.cs, QuestionProblems.cs
    │   └── DTO/
    └── LiveClassrooms/GetClassroomChatHistoryEndpoint.cs, DTO/GetClassroomChatHistoryRequest.cs   # MODIFIED: messageId

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/Entities/CourseQuestionTests.cs, CourseQuestionMessageTests.cs, QuestionSourceTests.cs   # NEW
│   ├── Application/Courses/Questions/                                               # NEW: handlers, validators, access, resolver, privacy matrix
│   ├── Application/Notifications/                                                   # NEW: notifier, payloads, both jobs
│   ├── Application/LiveClassrooms/                                                  # MODIFIED: chat history with a message
│   ├── Infrastructure/Email/EmailTemplateSetTests.cs                                # MODIFIED: two template sets
│   └── Api/Endpoints/Questions/                                                     # NEW
└── EducationPlatform.IntegrationTests/
    ├── Courses/CourseQuestionRepositoryTests.cs, QuestionConcurrencyTests.cs, QuestionTeacherChangeTests.cs    # NEW
    └── LiveClassrooms/ClassroomMessageRepositoryTests.cs                            # MODIFIED: position of a message

frontend/education-platform-web/src/
├── features/questions/                                                              # NEW
│   ├── api/questions-api.ts
│   ├── hooks/use-questions.ts, use-question-mutations.ts
│   ├── components/StudentQuestionsSection.tsx, QuestionsTab.tsx, QuestionList.tsx, QuestionConversation.tsx
│   ├── components/AskQuestionForm.tsx, SourcePicker.tsx, ChatMessagePicker.tsx, QuestionSourceLink.tsx, QuestionStatusBadge.tsx
│   ├── question-actions.ts, recording-time.ts, question-errors.ts
│   └── types.ts
├── features/courses/
│   ├── components/CourseManagementView.tsx                                          # MODIFIED: tab for the owning teacher
│   ├── components/enrolled/EnrolledCourseTabs.tsx, EnrolledCourseView.tsx           # MODIFIED: fifth tab with its count
│   └── enrolled-course.ts                                                           # MODIFIED: tab name and count
├── features/notifications/types.ts, notification-text.ts, notification-target.ts, notification-icons.ts   # MODIFIED
├── features/notifications/realtime/NotificationsRealtimeProvider.tsx                # MODIFIED: refresh questions
├── features/faq/components/FaqAccordion.tsx, FaqSection.tsx, FaqTab.tsx             # MODIFIED: open one entry
├── features/recordings/components/RecordingPlayer.tsx                               # MODIFIED: startAt
├── features/classroom/api/classroom-api.ts, components/ChatMessageItem.tsx          # MODIFIED: messageId, marked message
├── pages/RecordingPage.tsx, SessionChatPage.tsx                                     # MODIFIED: t, message
└── i18n/locales/{en,ro,ru}/translation.json                                         # MODIFIED
```

Vitest files sit next to the code they test. Two are new beside existing code: `CourseManagementView.test.tsx` and
`SessionChatPage.test.tsx`.

**Structure Decision**: the feature sits beside FAQ and Materials under `Courses`, as 012 did for course content. The
source resolver reads recordings, materials, FAQ entries and chat through their existing interfaces, so each item keeps its
own rules.

## Points to Watch

- **Admins**: don't reuse `CourseContentAccess`, `TeacherOrAdmin` or `canManageCourse` for questions; all three let Admins in.
  `visibleTabs` hides Invitations from a teacher who is also an Admin, so the Questions tab needs its own rule.
- **021 FR-006** says the enrolled view has four tabs, and its tests count them. They change with this feature.
- **Notification numbers**: 14 and 15 are stored. If another feature takes them first, use the next free ones.

## Order of Work

1. **US1 and US2 together**: tables, access, ask, list, read, reply, both tabs with their numbers. Privacy is part of
   the first slice.
2. **US3**: sources and the three screens they open.
3. **US4**: follow-ups, resolving and the filter.
4. **US5**: notifications, emails and the refresh of open tabs.
5. **US6**: deleting and correcting.

The entity and the migration cover all stories from the start, so there is one migration.

## Agent Hand-off

- **Backend** owns [contracts/questions-api.md](contracts/questions-api.md) and the payloads in
  [contracts/notifications.md](contracts/notifications.md), the migration, and all `src/` and `tests/` work.
- **Frontend** builds [contracts/questions-ui.md](contracts/questions-ui.md) after the backend DTOs are in place.
- **Platform**: no change (no new service, port or setting).

## Complexity Tracking

No constitution violation to justify.
