# Implementation Plan: Real-Time Notifications

**Branch**: `022-realtime-notifications` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/022-realtime-notifications/spec.md`

## Summary

New in-app notifications reach every open tab of their recipient within 3 seconds, without a refresh. Each
one is announced with a short toast and a chime. A "session started" notification carries a Join button, both
in its toast and in the bell's list.

The server pushes over a new, send-only SignalR `NotificationsHub` to `Clients.User`:
- New and combined notifications are pushed by an EF Core interceptor, but only after the save that created
  them commits. It is modelled on the existing `PendingJobsInterceptor`.
- The two mark-read handlers send a "read" signal so that counts stay in step across tabs and devices.

The browser keeps the server as the source of truth. On every push and every reconnect it refreshes its
TanStack Query caches. A per-tab announcer then decides whether to show a toast and play the sound:
- **Toast**: only in the visible tab, and never in a classroom.
- **Sound**: once across all tabs, at most once in 2 seconds, never while a classroom is open, and only if the
  user has the per-device switch on.

The Join button in the list is shown from the existing `/api/me/live-now` list. There is no schema change.
Details: [research.md](research.md).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, EF Core 11 + Npgsql, ASP.NET Identity
(bearer tokens), SignalR + Redis backplane; frontend: React 19, TanStack Query 5, React Router 7, i18next,
`@microsoft/signalr` 8 (already installed). Browser APIs: Web Audio, Web Locks, `localStorage`. **No new
packages.**

**Storage**: none new. Browser `localStorage` for the sound switch, the sound record and classroom presence.

**Testing**:
- **Backend**: xUnit + Moq unit tests; the interceptor is tested in `tests/EducationPlatform.IntegrationTests`
  against `PostgresFixture`; architecture tests.
- **Frontend**: Vitest + Testing Library. The constitution's "no frontend test framework" gap is outdated; the
  frontend has had Vitest since earlier features.

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA (current Chrome, Edge, Firefox, Safari)

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure, Api, Web. Domain is untouched.

**Schema change**: No

**Performance Goals**:
- A notification is visible in 95% of cases within 3 seconds of the commit (SC-001).
- After a reconnect, the count and list are correct within 5 seconds (SC-006).
- One idle hub connection per open tab.

**Constraints**:
- Push only after commit; never for a rolled-back save.
- Push failures must not fail the request.
- No payload, token or e-mail address in logs.
- No sound or toast in a classroom.
- Toast for 5 seconds (±0.5 s), paused while hovered or focused.

**Scale/Scope**: per-user fan-out to that user's own tabs only; a "session started" for a course with N
enrolled students is N small messages, sent through the existing Redis backplane.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**:
  - `INotificationRealtime` is declared in Application.
  - Infrastructure's interceptor depends only on that interface.
  - The SignalR implementation lives in Api, as `SignalRClassroomNotifier` does.
  - The architecture tests stay green.
- [x] **II. Domain**: no entity change.
- [x] **III. Use cases**: no new use case. The two mark-read handlers get one extra injected dependency and call
  it only after a successful save. Expected failures stay `Result.Failure`.
- [x] **IV. Endpoints**: no endpoint added or changed.
- [x] **V. Persistence**:
  - No schema change.
  - The interceptor lives in Infrastructure and is registered in `DependencyInjection.cs` next to
    `PendingJobsInterceptor`.
- [x] **VI. Tests**:
  - Unit tests for `SignalRNotificationRealtime`, the hub's authorization, and the mark-read handlers (success
    and failure).
  - Integration tests for the interceptor.
  - Frontend tests for the toast queue, sound gate, announcer and provider.
- [x] **VII. Frontend**:
  - The code lives in `features/notifications/{realtime,components,hooks}`.
  - Server data is read through existing TanStack Query hooks and `api-client`. The hub client follows
    `classroom-hub.ts`, which is the accepted exception to "no direct network calls".
  - Signed-in pages only (`AppLayout`).
  - Translations in en, ro and ru.
- [ ] **VIII. Realtime**: the gate says SignalR changes stay in `ClassroomHub`. This feature adds a second hub,
  `NotificationsHub`. Justified under Complexity Tracking.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, integration (interceptor) and architecture tests;
  `npm run lint`, `npm run build`, `npm test`.

**Result**: passes, with one justified exception (VIII). Re-checked after Phase 1: unchanged.

## Project Structure

### Documentation (this feature)

```text
specs/022-realtime-notifications/
├── spec.md
├── plan.md                       # This file
├── research.md                   # R1–R14
├── data-model.md                 # pushed messages and browser state
├── quickstart.md                 # S1–S6
├── contracts/
│   ├── notifications-hub.md      # hub URL, auth, messages (Backend owns)
│   └── ui.md                     # provider, announcer, toasts, sound, Join, translations
├── checklists/requirements.md
└── tasks.md                      # /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/Notifications/
│   ├── Interfaces/INotificationRealtime.cs                                       # NEW
│   └── UseCases/Commands/
│       ├── MarkNotificationRead/MarkNotificationReadCommandHandler.cs           # MODIFIED: ReadStateChangedAsync after save
│       └── MarkAllNotificationsRead/MarkAllNotificationsReadCommandHandler.cs   # MODIFIED: same
├── EducationPlatform.Infrastructure/
│   ├── Notifications/NotificationPushInterceptor.cs                              # NEW: after-commit push
│   └── DependencyInjection.cs                                                    # MODIFIED: register + AddInterceptors
└── EducationPlatform.Api/
    ├── Hubs/NotificationsHub.cs                                                  # NEW: [Authorize], no methods
    ├── Services/SignalRNotificationRealtime.cs                                   # NEW: IHubContext → Clients.User
    └── Program.cs                                                                # MODIFIED: access_token for /hubs/notifications, MapHub, DI

tests/
├── EducationPlatform.UnitTests/
│   ├── Api/Hubs/NotificationsHubTests.cs                                         # NEW: authorization attribute
│   ├── Api/Services/SignalRNotificationRealtimeTests.cs                          # NEW
│   └── Application/Notifications/NotificationInboxHandlerTests.cs                # MODIFIED: read signal on success only
└── EducationPlatform.IntegrationTests/
    ├── Notifications/NotificationPushInterceptorTests.cs                         # NEW
    └── NoOpNotificationRealtime.cs                                               # NEW: for hosts that build the API

frontend/education-platform-web/src/
├── features/notifications/
│   ├── realtime/
│   │   ├── notifications-hub.ts                  # NEW: typed connection (contract mirror)
│   │   ├── NotificationsRealtimeProvider.tsx     # NEW: connect, invalidate, catch-up, announce
│   │   ├── announce.ts                           # NEW: rules (unread, type, once per tab, visible, classroom)
│   │   ├── notification-sound.ts                 # NEW: Web Audio chime, unlock on gesture
│   │   ├── sound-gate.ts                         # NEW: Web Lock + localStorage record (once, 2 s)
│   │   └── classroom-presence.ts                 # NEW: heartbeat read/write helpers
│   ├── hooks/use-notification-sound-setting.ts   # NEW: switch state + storage event
│   ├── components/
│   │   ├── NotificationToasts.tsx                # NEW: queue, timer pause, Join, close
│   │   ├── NotificationBell.tsx                  # MODIFIED: sound switch in the dropdown
│   │   └── NotificationItem.tsx                  # MODIFIED: Join / "You can no longer join" for SessionStarted
│   └── types.ts                                  # MODIFIED: hub message types
├── features/classroom/                           # MODIFIED: classroom + watch page write the presence heartbeat
├── components/layout/AppLayout.tsx               # MODIFIED: mount provider + toasts
└── i18n/locales/{en,ro,ru}/translation.json      # MODIFIED: notifications.realtime.*
```

**Structure Decision**: the work splits by agent ownership (AGENTS.md).
- **Backend agent**: Application, Infrastructure and Api changes, plus the tests. Backend owns the hub
  contract, so it ships first.
- **Frontend agent**: everything under `frontend/`, mirroring `contracts/notifications-hub.md` in
  `notifications-hub.ts` and `types.ts`.
- **Platform agent**: nothing. `Program.cs` is Backend's; ports, Redis and compose are unchanged.

The new frontend `realtime/` subfolder sits beside `api/`, `hooks/` and `components/`, as the classroom
feature has `hub/`.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| A second SignalR hub (`NotificationsHub`) outside `ClassroomHub` (gate VIII) | Notifications must reach every signed-in page for the whole visit, per user. `ClassroomHub` is routed per classroom (`/hubs/classrooms/{id}`), runs join/leave logic, and lives only while a class is open. | Adding notification sends to `ClassroomHub` would only reach users who are in a classroom, which is the one place clarification 3 says shows nothing. A separate send-only hub reuses the same SignalR setup, Redis backplane and token handling, and keeps `ClassroomHub` unchanged. The constitution's Principle VIII describes classroom chat; a PATCH amendment recording a notifications hub can ship with the implementation. |
