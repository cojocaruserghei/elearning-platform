# Implementation Plan: Live Classroom Screen

**Branch**: `017-live-classroom-screen` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/017-live-classroom-screen/spec.md`

## Summary

Build the classroom screen that 004 left out (Gap 12). Teachers and actively enrolled students get Join
session on live sessions (sessions tab, student course view, Schedule, and a new "session is live"
in-app notification). The screen has:
- a pre-join device preview;
- LiveKit video with camera, microphone and screen share (students only when allowed);
- real-time chat over the existing SignalR hub;
- a participant list with hands and moderation;
- a REC badge;
- document sharing.

Most of the backend exists. New backend work:
- a nullable `SharedMaterialId` on `ClassroomMessage` (migration `AddClassroomMessageSharedMaterial`);
- a `ShareMaterial` hub method;
- a scan-status push for shared materials;
- the `SessionStarted` notification;
- evicting withdrawn students;
- two new fields on the course sessions list (`classroomId`, `hasChat`).

The frontend adds `@microsoft/signalr`.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, SignalR + Redis backplane, LiveKit server SDK; frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next, `livekit-client` 2 (existing), `@microsoft/signalr` 8 (NEW)

**Storage**: PostgreSQL 17 (one new nullable column + FK + index); Redis (existing classroom state); file storage via 012 (unchanged)

**Testing**: xUnit + Moq, NetArchTest; frontend Vitest

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA (desktop and mobile browsers)

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Domain, Application, Infrastructure, Api, Web

**Schema change**: Yes: migration `AddClassroomMessageSharedMaterial`

**Performance Goals**: chat and share cards to every participant within 1 s (SC-002); media changes within 2 s (SC-003); 1 teacher + 30 students for 60 minutes (SC-004); reconnect within 30 s (SC-006)

**Constraints**: students publish only while allowed; Admin observers (016) stay hidden; no tokens, URLs or message contents in logs; shared files served only when Clean

**Scale/Scope**: 5 user stories; about 20 backend and 35 frontend files

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: new use case in Application; EF mapping, migration and Redis/LiveKit pieces in Infrastructure; hub and endpoints in Api.
- [x] **II. Domain**: `ClassroomMessage.Create` gains an optional `sharedMaterialId` and checks "text or material"; `ClassroomMessage.DetachMaterial()` is not needed (FK `SET NULL`).
- [x] **III. Use cases**: `ShareClassroomMaterial` (Command, Handler, Validator, Result, Error); existing handlers (start, withdraw, remove, scan job) gain side effects through interfaces (`INotificationPublisher`, `IClassroomEvictionChannel`, `IClassroomNotifier`).
- [x] **IV. Endpoints**: no new HTTP endpoint; `GetCourseSessionsResponse` gains two fields. The hub method maps each error to a `HubException` message like `SendMessage` does.
- [x] **V. Persistence**: `ClassroomMessageConfiguration` updated; migration `AddClassroomMessageSharedMaterial`.
- [x] **VI. Tests**: see research R11.
- [x] **VII. Frontend**: `features/classroom` (api, hooks, components, types), `pages/ClassroomPage.tsx`, `pages/SessionChatPage.tsx`; HTTP via `api-client`; routes guarded; en/ro/ru.
- [x] **VIII. Realtime**: hub changes stay in `ClassroomHub`; LiveKit stays in `Infrastructure/LiveKit` (no change needed).
- [x] **Quality gates**: format, build, unit and architecture tests, lint, build, `npm test`.

One justified exception: a new npm dependency (Complexity Tracking).

## Project Structure

### Documentation (this feature)

```text
specs/017-live-classroom-screen/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── classroom-hub.md
│   ├── sessions-and-chat-api.md
│   ├── session-started-notification.md
│   └── classroom-ui.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/ClassroomMessage.cs                                     # MODIFIED: SharedMaterialId, Create rule
│   └── Enums/NotificationType.cs                                        # MODIFIED: SessionStarted = 10
├── EducationPlatform.Application/
│   ├── LiveClassrooms/
│   │   ├── DTO/ClassroomChatMessage.cs                                  # MODIFIED: SharedMaterial
│   │   ├── DTO/SharedMaterialCard.cs                                    # NEW
│   │   ├── Interfaces/IClassroomMessageRepository.cs                    # MODIFIED: include material; open classrooms sharing a material
│   │   ├── Interfaces/ILiveClassroomRepository.cs                       # MODIFIED: GetOpenByCourseIdAsync
│   │   ├── Interfaces/IClassroomNotifier.cs                             # MODIFIED: SharedMaterialUpdatedAsync
│   │   └── UseCases/Commands/ShareClassroomMaterial/                    # NEW: Command, Handler, Validator, Result, Error
│   ├── CourseSessions/UseCases/Commands/StartCourseSession/StartCourseSessionCommandHandler.cs   # MODIFIED: SessionStarted
│   ├── CourseSessions/UseCases/Queries/GetCourseSessions/...            # MODIFIED: ClassroomId, HasChat
│   ├── Courses/Materials/Jobs/ScanCourseMaterialJobHandler.cs           # MODIFIED: notify classrooms
│   ├── Enrollments/UseCases/Commands/WithdrawEnrollment/...Handler.cs   # MODIFIED: evict
│   └── Enrollments/UseCases/Commands/RemoveStudentFromCourse/...Handler.cs # MODIFIED: evict
├── EducationPlatform.Infrastructure/Persistence/
│   ├── Configurations/ClassroomMessageConfiguration.cs                  # MODIFIED: FK SET NULL + index
│   ├── Repositories/ClassroomMessageRepository.cs                       # MODIFIED
│   ├── Repositories/LiveClassroomRepository.cs                          # MODIFIED: open classrooms of a course
│   ├── Repositories/CourseSessionRepository.cs                          # MODIFIED: classroom id, has chat
│   └── Migrations/<timestamp>_AddClassroomMessageSharedMaterial.cs      # NEW
└── EducationPlatform.Api/
    ├── Hubs/ClassroomHub.cs                                             # MODIFIED: ShareMaterial
    ├── Services/SignalRClassroomNotifier.cs                             # MODIFIED: SharedMaterialUpdated
    └── Endpoints/CourseSessions/DTO/GetCourseSessionsResponse.cs        # MODIFIED (+ endpoint mapping)

tests/EducationPlatform.UnitTests/
├── Domain/Entities/ClassroomMessageTests.cs                             # MODIFIED
├── Application/LiveClassrooms/ShareClassroomMaterialCommandHandlerTests.cs   # NEW
├── Application/LiveClassrooms/ShareClassroomMaterialCommandValidatorTests.cs # NEW
├── Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs  # MODIFIED
├── Application/Courses/Materials/ScanCourseMaterialJobHandlerTests.cs   # MODIFIED
├── Application/Enrollments/WithdrawEnrollmentCommandHandlerTests.cs     # MODIFIED
├── Application/Enrollments/RemoveStudentFromCourseCommandHandlerTests.cs # MODIFIED
└── Api/Hubs/ClassroomHubTests.cs                                        # MODIFIED: ShareMaterial

frontend/education-platform-web/
├── package.json                                                         # MODIFIED: @microsoft/signalr
└── src/
    ├── features/classroom/                                              # NEW
    │   ├── api/classroom-api.ts                                         # join, chat history
    │   ├── hub/classroom-hub.ts                                         # connection, events, methods
    │   ├── hub/classroom-state.ts (+ .test.ts)                          # pure reducer for hub events
    │   ├── hooks/use-classroom-connection.ts, use-livekit-room.ts, use-device-preview.ts, use-share-document.ts
    │   ├── components/PreJoin.tsx, VideoGrid.tsx, TrackTile.tsx, ControlBar.tsx, ChatPanel.tsx,
    │   │   AttachmentCard.tsx, ShareDocumentDialog.tsx, ParticipantList.tsx, RecBadge.tsx, ClassroomStatus.tsx
    │   ├── tile-order.ts (+ .test.ts)
    │   ├── share-validation.ts (+ .test.ts)
    │   └── types.ts
    ├── features/schedule/classroom-link.ts (+ test)                     # MODIFIED: /classrooms/:id
    ├── features/course-sessions/components/SessionsTab.tsx              # MODIFIED: Join session, View chat
    ├── features/course-sessions/types.ts                                # MODIFIED: classroomId, hasChat
    ├── features/courses/components/CourseStudentView.tsx                # MODIFIED: Join session, View chat
    ├── features/notifications/notification-text.ts, notification-target.ts (+ tests)  # MODIFIED
    ├── pages/ClassroomPage.tsx                                          # NEW
    ├── pages/SessionChatPage.tsx                                        # NEW
    ├── App.tsx                                                          # MODIFIED: routes
    └── i18n/locales/{en,ro,ru}/translation.json                         # MODIFIED
```

**Structure Decision**: Backend changes extend existing feature folders; the only new use case is
`ShareClassroomMaterial` under LiveClassrooms. The frontend gets one `classroom` feature folder that
016's view-only screen can reuse (research R9).

## Delivery Order

1. **US1 + US2 (P1)**: hub client, LiveKit room, pre-join, controls, chat, Join session on sessions tab
   and Schedule. A teacher can go live and chat (with any second user joining through the API).
2. **US4 (P2)**: student Join (course view, Schedule), hand raise, permission-driven buttons,
   SessionStarted notification, withdraw eviction.
3. **US3 (P2)**: migration, ShareMaterial, scan push, attachment cards, share dialog, View chat.
4. **US5 (P3)**: participant list with moderation actions.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New npm dependency `@microsoft/signalr` | The classroom's chat, hands, moderation and state are SignalR hub messages (004) | Polling can't send hub methods or meet 1-second delivery; writing a SignalR protocol client by hand is riskier than the official package |

## Post-Design Constitution Re-check

Rechecked after data-model.md and contracts: one new column with a migration, one new use case, hub
changes inside `ClassroomHub`, LiveKit unchanged. All gates hold; the only exception is the dependency
above.
