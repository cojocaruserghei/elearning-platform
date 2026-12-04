# Implementation Plan: Live Classrooms

**Branch**: `feature/live_classroom` (historical) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated.**

## Summary

A LiveClassroom is the live part of a course session. It is created when the session starts and
closed when the session completes (003). Video and audio go through LiveKit: the API issues signed
tokens, and the client connects to LiveKit directly. Chat, presence, raised hands and moderation go
through a SignalR hub (`ClassroomHub`) with a Redis backplane. Chat is stored in PostgreSQL;
presence and raised hands are kept in Redis using Lua scripts so updates are atomic.

## Technical Context

**Language/Version**: C# on .NET 11

**Primary Dependencies**:
- ASP.NET Core SignalR + `Microsoft.AspNetCore.SignalR.StackExchangeRedis`
- `Livekit.Server.Sdk.Dotnet` 1.2.7 (`AccessToken`, `RoomServiceClient`)
- StackExchange.Redis (`IConnectionMultiplexer`, Lua `ScriptEvaluateAsync`)
- MediatR, FluentValidation, EF Core + Npgsql

**Storage**:
- PostgreSQL `LiveClassrooms` and `ClassroomMessages` tables (migrations `20261201153055_AddLiveClassrooms`, `20261201180012_AddClassroomMessages`)
- Redis presence sets and hashes, and a raised-hands sorted set with a hash

**Testing**: **none**

**Target Platform**: Web API + SignalR + LiveKit server (`compose.yaml`)

**Project Type**: Web application (backend only for this feature)

**Layers touched**: Domain, Application, Infrastructure, Api

**Schema change**: Yes, 2 migrations

**Size**: 45 source files (~2,140 lines), 0 tests

**Configuration**:
- `LiveKit:{Url, ApiKey, ApiSecret, TokenLifetimeMinutes}`: Url in `appsettings.json`, the key and secret in user secrets. Checked by `LiveKitOptionsValidator`.
- `ConnectionStrings:redis`.

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: Application declares six interfaces (repositories, presence and hand-raise stores, token provider, room service). Infrastructure implements them; the hub lives in Api.
- [x] **II. Domain**: sealed `LiveClassroom` and `ClassroomMessage` with factories and checks; `Close` guards its state.
- [ ] **III. Use cases**: 4 use case folders, but **the join handler is never used** (Gap 3). `GetClassroomMessages` throws for a bad limit, and results use `IsSuccess` (Gap 8).
- [ ] **IV. Endpoints**: **the join endpoint contains use-case logic** (access, moderator flag, token) instead of sending a command (Gap 3). Error responses have no ProblemDetails (Gap 9).
- [x] **V. Persistence**: configurations, repositories, migrations, restricted foreign keys.
- [ ] **VI. Tests**: **none** (Gap 2).
- [ ] **VII. Frontend**: not built (Gap 12).
- [ ] **VIII. Realtime**: the hub sits in the right place, but **its per-connection state is broken** (Gap 1), and closing a classroom doesn't end the LiveKit room (Gap 4).
- [x] **Quality gates**: build, format and architecture tests pass. They can't catch Gap 1.

## Project Structure

### Documentation (this feature)

```text
specs/004-live-classrooms/
├── spec.md
├── plan.md
└── tasks.md
```

### Source Code

```text
src/EducationPlatform.Domain/
├── Entities/LiveClassroom.cs                       # Create, Close
├── Entities/ClassroomMessage.cs                    # Create (checks content)
└── Enums/LiveClassroomStatus.cs

src/EducationPlatform.Application/LiveClassrooms/
├── DTO/                                            # ClassroomChatMessage, ClassroomConnectionToken,
│                                                   # ClassroomParticipant, RaisedHand
├── Interfaces/                                     # ILiveClassroomRepository, IClassroomMessageRepository,
│                                                   # IClassroomPresenceStore, IClassroomHandRaiseStore,
│                                                   # IClassroomConnectionTokenProvider, ILiveKitRoomService
└── UseCases/
    ├── Commands/JoinLiveClassroom/                 # UNUSED (see Gap 3)
    ├── Commands/SendClassroomMessage/              # Command, Handler, Validator, Result, Error
    ├── Queries/GetLiveClassroom/                   # access check used by endpoints and hub
    └── Queries/GetClassroomMessages/               # last N, limit 1–100

src/EducationPlatform.Infrastructure/
├── LiveClassrooms/RedisClassroomPresenceStore.cs   # Lua SADD/SCARD/HSET, SREM/DEL/HDEL
├── LiveClassrooms/RedisClassroomHandRaiseStore.cs  # Lua ZADD NX + HSET, ZREM + HDEL; ClearAsync
├── LiveKit/LiveKitClassroomConnectionTokenProvider.cs
├── LiveKit/LiveKitRoomService.cs                   # RemoveParticipant only
├── LiveKit/LiveKitOptions.cs, LiveKitOptionsValidator.cs
└── Persistence/
    ├── Configurations/{LiveClassroom,ClassroomMessage}Configuration.cs
    ├── Repositories/{LiveClassroom,ClassroomMessage}Repository.cs
    └── Migrations/20261201153055_AddLiveClassrooms.cs, 20261201180012_AddClassroomMessages.cs

src/EducationPlatform.Api/
├── Endpoints/LiveClassrooms/GetLiveClassroomEndpoint.cs    # GET  /api/classrooms/{id}
├── Endpoints/LiveClassrooms/JoinLiveClassroomEndpoint.cs   # POST /api/classrooms/{id}/join
├── Hubs/ClassroomHub.cs                                    # /hubs/classrooms/{classroomId}
└── Program.cs                                              # AddSignalR().AddStackExchangeRedis,
                                                            # access_token → Authorization middleware, MapHub

infra/livekit/livekit.yaml                                  # local LiveKit server config
```

**Structure Decision**: the standard four-layer structure. Video belongs to LiveKit, and everything
else realtime belongs to SignalR. Short-lived state lives in Redis; chat is stored in PostgreSQL.

## Key Technical Decisions (as found)

1. **LiveKit for media, SignalR for everything else.** LiveKit data publishing is turned off, so chat
   is always stored and checked.
2. **The API signs tokens.** It creates short-lived LiveKit JWTs (default 60 minutes), with the room
   name `classroom-{id:N}`, the user ID as identity, and `RoomAdmin` for moderators. The client
   connects to LiveKit directly.
3. **Atomic presence in Redis.** Each user has a set of connection IDs, and Lua scripts return
   whether this was the first or last connection. Join and leave events are sent only on those
   transitions, so several tabs don't cause duplicates.
4. **Raised hands as a sorted set.** Scored by raise time (`ZADD NX`), with a hash for display names.
   The queue order is the raise order.
5. **Access is checked again on every hub call.** `GetActiveClassroomIdAsync` re-runs
   `GetLiveClassroomQuery`, so access and the Open status are confirmed on every call, at the cost of
   about 3 database reads.
6. **Hub token in the query string.** WebSocket clients can't set headers, so middleware copies
   `access_token` into `Authorization` for `/hubs/classrooms` paths.
7. **Redis backplane.** SignalR scales across several API instances through Redis.
8. **Connection state in hub fields.** This is **incorrect** (Gap 1): SignalR expects per-connection
   state to be kept in `Context.Items`.

## Complexity Assessment

- **High.** The most moving parts of any feature: PostgreSQL, Redis (Lua), SignalR, LiveKit, and
  links to three other features.
- **Risk.** There are no tests and there's a likely runtime bug in the core hub. The Redis Lua
  scripts and the multi-connection presence logic are subtle and have never been run in a test.
- **Duplication.** The access check is written four times (see Gap 7). One
  `IClassroomAccessService` (Application) would replace them.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Use-case logic in `JoinLiveClassroomEndpoint` (Principle IV) | Not justified. The handler exists but isn't used | — tracked as T036 |
| Hub instance fields for connection state | Not justified; a bug | — tracked as T033 |
| `GetClassroomMessages` throws for a bad limit (Principle III) | Not justified | — tracked as T040 |
