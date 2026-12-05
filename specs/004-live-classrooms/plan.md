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

- [x] **I. Layers**: Application declares the interfaces (repositories, presence, hand-raise, block and media-grant stores, eviction channel, token provider, room service) and the shared `IClassroomAccessService`. Infrastructure implements them; the hub lives in Api.
- [x] **II. Domain**: sealed `LiveClassroom` and `ClassroomMessage` with factories and checks; `Close` guards its state.
- [x] **III. Use cases**: 8 use case folders, each with a validator and `Succeeded` results; one shared access check (T036, T040, T041).
- [x] **IV. Endpoints**: thin; join sends `JoinLiveClassroomCommand`; failures are ProblemDetails (T036, T042).
- [x] **V. Persistence**: configurations, repositories, migrations, restricted foreign keys.
- [x] **VI. Tests**: unit tests for the hub, handlers, validators, endpoints and token claims; integration tests for Redis, the backplane and paging (T034, T035, T046).
- [ ] **VII. Frontend**: not built (Gap 12).
- [x] **VIII. Realtime**: connection state in `Context.Items` (T033); closing ends the LiveKit room and sweeps Redis (T037, T039).
- [x] **Quality gates**: format, build, unit, architecture and integration tests pass.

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
├── Access/                                         # IClassroomAccessService, ClassroomAccessService (T041)
├── ParticipantNames.cs                             # FR-004a generic name
├── DTO/                                            # ClassroomChatMessage, ClassroomConnectionToken, ClassroomJoin,
│                                                   # ClassroomParticipant, RaisedHand
├── Interfaces/                                     # ILiveClassroomRepository, IClassroomMessageRepository,
│                                                   # IClassroomPresenceStore, IClassroomHandRaiseStore,
│                                                   # IClassroomBlockStore, IClassroomMediaGrantStore,
│                                                   # IClassroomEvictionChannel, IClassroomNotifier,
│                                                   # IClassroomConnectionTokenProvider, ILiveKitRoomService
├── Jobs/DeleteClassroomRoom/                       # room delete + Redis sweep (T037, T039)
└── UseCases/
    ├── Commands/JoinLiveClassroom/                 # token, block and media grant (T036, T038, T047)
    ├── Commands/SendClassroomMessage/              # Command, Handler, Validator, Result, Error
    ├── Commands/RemoveClassroomParticipant/        # block, LiveKit remove, lower hand (T038)
    ├── Commands/AllowClassroomParticipant/         # lift the block (T038)
    ├── Commands/SetParticipantMediaPermission/     # grant or revoke publishing (T047, T048)
    ├── Queries/GetLiveClassroom/                   # details + moderator flag, used by endpoint and hub
    ├── Queries/GetClassroomMessages/               # last N on connect, limit 1–100
    └── Queries/GetClassroomChatHistory/            # paged REST history (T043)

src/EducationPlatform.Infrastructure/
├── LiveClassrooms/RedisClassroomPresenceStore.cs   # Lua SADD/SCARD/HSET, SREM/DEL/HDEL
├── LiveClassrooms/RedisClassroomHandRaiseStore.cs  # Lua ZADD NX + HSET, ZREM + HDEL; ClearAsync
├── LiveClassrooms/RedisClassroom{Block,MediaGrant}Store.cs  # Redis sets, 24-hour expiry
├── LiveClassrooms/RedisClassroomEvictionChannel.cs # pub/sub to every API instance
├── LiveKit/LiveKitClassroomConnectionTokenProvider.cs
├── LiveKit/LiveKitMediaPermissions.cs              # token grant and UpdateParticipant sources
├── LiveKit/LiveKitRoomService.cs                   # RemoveParticipant, UpdateMediaPermission, DeleteRoom
├── LiveKit/LiveKitOptions.cs, LiveKitOptionsValidator.cs
└── Persistence/
    ├── Configurations/{LiveClassroom,ClassroomMessage}Configuration.cs
    ├── Repositories/{LiveClassroom,ClassroomMessage}Repository.cs
    └── Migrations/20261201153055_AddLiveClassrooms.cs, 20261201180012_AddClassroomMessages.cs

src/EducationPlatform.Api/
├── Endpoints/LiveClassrooms/GetLiveClassroomEndpoint.cs    # GET  /api/classrooms/{id}
├── Endpoints/LiveClassrooms/JoinLiveClassroomEndpoint.cs   # POST /api/classrooms/{id}/join
├── Endpoints/LiveClassrooms/GetClassroomChatHistoryEndpoint.cs # GET /api/classrooms/{id}/messages
├── Endpoints/LiveClassrooms/ClassroomProblems.cs           # ProblemDetails
├── Hubs/ClassroomHub.cs                                    # /hubs/classrooms/{classroomId}
├── Hubs/ClassroomConnectionRegistry.cs                     # this instance's connections, for eviction
├── Hubs/ClassroomEvictionListener.cs                       # hosted service on the eviction channel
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
5. **Access is checked again on every hub call.** `RaiseHand`, `LowerHand` and
   `LowerParticipantHand` re-run `GetLiveClassroomQuery` and the block check; chat and moderation
   commands run the access check themselves. That costs about 3 database reads per call.
6. **Hub token in the query string.** WebSocket clients can't set headers, so middleware copies
   `access_token` into `Authorization` for `/hubs/classrooms` paths.
7. **Redis backplane.** SignalR scales across several API instances through Redis.
8. **Connection state in `Context.Items`** (T033). It was in hub fields, which SignalR drops between
   calls (Gap 1).
9. **One access check** (T041). `ClassroomAccessService` returns the classroom, session, course and
   moderator flag; each use case adds its own status and block checks.
10. **Blocks and media grants in Redis** (T038, T047), not the database: they last only as long as
    the classroom, and the close-time job sweeps them.
11. **Closing removed users' connections across instances** (T038). Each instance keeps a registry of
    the connections it holds; a Redis pub/sub message tells every instance to abort the removed
    user's ones. Blocks make the hub refuse calls in the short time before the abort.

## Complexity Assessment

- **High.** The most moving parts of any feature: PostgreSQL, Redis (Lua), SignalR, LiveKit, and
  links to three other features.
- **Risk.** Reduced: the hub, the Redis scripts and the backplane are now tested. No client exists
  yet (Gap 12), so the LiveKit side is checked only through token claims and permission objects.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| None open | Earlier violations were fixed by T033, T036 and T040 | — |
