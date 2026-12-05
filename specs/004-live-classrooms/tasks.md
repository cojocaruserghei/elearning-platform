---

description: "Task list for Live Classrooms (migrated)"
---

# Tasks: Live Classrooms

**Input**: [spec.md](./spec.md), [plan.md](./plan.md)

**Status**: migrated. Tasks T001–T032 describe work **already done**, rebuilt from the code and git
history (`3f5b46f` … `96f367f`). "Done" means the code exists, **not** that it works. Nothing in this
feature is tested, and Gap 1 means several hub tasks are probably broken at runtime. Tasks T033 and
later are **open gaps**.

## Format: `[ID] [P?] [Story] Description`

- **US1** Join with video · **US2** Chat · **US3** Presence · **US4** Hands · **US5** Moderation

---

## Phase 1: Setup

- [x] T001 LiveKit server in compose.yaml and infra/livekit/livekit.yaml
- [x] T002 `LiveKitOptions` and `LiveKitOptionsValidator` in src/EducationPlatform.Infrastructure/LiveKit/ (commit `00fd6b8`)
- [x] T003 SignalR with Redis backplane, and the `access_token` → `Authorization` middleware in src/EducationPlatform.Api/Program.cs
- [x] T004 Redis connection for the presence and hand-raise stores (commit `f6afd2e`)

---

## Phase 2: Foundational

- [x] T005 [P] `LiveClassroom` entity and `LiveClassroomStatus` in src/EducationPlatform.Domain/{Entities,Enums}/
- [x] T006 [P] `ClassroomMessage` entity in src/EducationPlatform.Domain/Entities/ClassroomMessage.cs
- [x] T007 [P] Application interfaces and DTOs in src/EducationPlatform.Application/LiveClassrooms/{Interfaces,DTO}/
- [x] T008 `LiveClassroomConfiguration` (unique CourseSessionId) and `LiveClassroomRepository`; migration 20261201153055_AddLiveClassrooms.cs
- [x] T009 `ClassroomMessageConfiguration` and `ClassroomMessageRepository` (last N, oldest first); migration 20261201180012_AddClassroomMessages.cs
- [x] T010 `GetLiveClassroomQuery` and handler (access check) in src/EducationPlatform.Application/LiveClassrooms/UseCases/Queries/GetLiveClassroom/
- [x] T011 Create the classroom when a session starts and close it when it completes (in 003, commit `3f5b46f`)

---

## Phase 3: User Story 1 - Join with video (P1)

- [x] T012 [US1] `LiveKitClassroomConnectionTokenProvider` (grants, TTL, ws(s) URL) in src/EducationPlatform.Infrastructure/LiveKit/ (commit `5737704`)
- [x] T013 [US1] `JoinLiveClassroomCommand` and handler in .../Commands/JoinLiveClassroom/ (commit `19ce511`). **Not used**; see T036
- [x] T014 [US1] `POST /api/classrooms/{id}/join` in src/EducationPlatform.Api/Endpoints/LiveClassrooms/JoinLiveClassroomEndpoint.cs (commits `ee5c8f0`, `683d205`, `96f367f`)
- [x] T015 [US1] `GET /api/classrooms/{id}` in src/EducationPlatform.Api/Endpoints/LiveClassrooms/GetLiveClassroomEndpoint.cs
- [x] T016 [US1] Display name for participants (commit `938db57`, migration `AddUserDisplayName`)

---

## Phase 4: User Story 2 - Chat (P1)

- [x] T017 [US2] `ClassroomHub` with connect-time checks and group membership in src/EducationPlatform.Api/Hubs/ClassroomHub.cs (commit `65c7966`)
- [x] T018 [P] [US2] `SendClassroomMessage` command, handler and validator in .../Commands/SendClassroomMessage/ (commit `0291ea8`)
- [x] T019 [P] [US2] `GetClassroomMessages` query and handler in .../Queries/GetClassroomMessages/
- [x] T020 [US2] Hub `SendMessage` → `MessageReceived`; chat history sent on connect (commit `f646674`)

---

## Phase 5: User Story 3 - Presence (P2)

- [x] T021 [US3] `RedisClassroomPresenceStore` with Lua add and remove in src/EducationPlatform.Infrastructure/LiveClassrooms/
- [x] T022 [US3] Hub sends `ParticipantsUpdated` and `ParticipantJoined` on connect
- [x] T023 [US3] Hub `OnDisconnectedAsync` → `ParticipantLeft`, and connection rollback when loading history fails (commits `987979d`, `0ff1be2`…`e99140e`)

---

## Phase 6: User Story 4 - Raise and lower hands (P2)

- [x] T024 [US4] `RedisClassroomHandRaiseStore` (sorted set + hash, `ClearAsync`) in src/EducationPlatform.Infrastructure/LiveClassrooms/
- [x] T025 [US4] Hub `RaiseHand` and `LowerHand` → `RaisedHandsUpdated` (commit `ab10afa`)
- [x] T026 [US4] Lower the hand when the user's last connection leaves (commit `18ccc8c`)
- [x] T027 [US4] Clear hands when the classroom closes (commit `97a8941`, in 003's Complete handler)

---

## Phase 7: User Story 5 - Moderation (P2)

- [x] T028 [US5] Hub `LowerParticipantHand` (commit `aada76a`)
- [x] T029 [US5] `LiveKitRoomService.RemoveParticipantAsync` (commit `12a1aeb`)
- [x] T030 [US5] Hub `RemoveParticipant` → LiveKit removal, hand lowered, `ParticipantRemoved` (commit `31aea35`)
- [x] T031 [US5] Moderator flag (`RoomAdmin`) in LiveKit tokens
- [x] T032 [US5] Repeat the access and Open checks on every hub call (`GetActiveClassroomIdAsync`)

**Checkpoint**: everything exists in code. Tests were added in Phase 8 (T034, T035, T046).

---

## Phase 8: Open Gaps (found during migration)

Each one points to a gap in [spec.md](./spec.md#known-gaps). Still open: T044 (Platform agent owns `docs/` and `infra/`), T045 (new frontend feature, needs `/speckit-specify`) and T049 (needs 013).

- [X] T033 **CRITICAL** Move the hub's per-connection state (`_classroomId`, `_participantId`, `_displayName`) into `Context.Items` in ClassroomHub.cs, so method calls and `OnDisconnectedAsync` can see it (Gap 1) *(Done: one `ClassroomConnection` record in `Context.Items`, also holding the moderator flag from the access check.)*
- [X] T034 Hub tests: connect allowed and refused, `SendMessage`, `RaiseHand`, `LowerHand`, moderation, disconnect cleanup. These would have caught Gap 1, so write them first and confirm they **fail** before T033 (Gap 2) *(Done first: `ClassroomHubTests` builds a new hub per call on one connection context; 6 of 15 failed before T033, all passed after. Now 29 tests.)*
- [X] T035 [P] Unit tests for `LiveClassroom`, `ClassroomMessage`, the 3 used handlers, both endpoints, and the token provider's claims (Gap 2) *(Done: `LiveClassroomTests`, `ClassroomMessageTests`, `ClassroomAccessServiceTests`, handler tests for every classroom use case, `ClassroomValidatorTests`, `ClassroomEndpointTests`, `LiveKitClassroomConnectionTokenProviderTests` decoding the JWT claims.)*
- [X] T036 Make `JoinLiveClassroomEndpoint` send `JoinLiveClassroomCommand`, and remove the duplicated logic. A missing display name becomes "Participant {first 4 chars of the user ID}" in join and in the hub, instead of 400 (FR-004a, decided 2026-12-04) (Gap 3) *(Done: the endpoint sends `JoinLiveClassroomCommand`; `ParticipantNames.Resolve` gives the generic name in join, hub and chat. The response gained `canPublishMedia`.)*
- [X] T037 5 minutes after a classroom closes, delete the LiveKit room (`RoomServiceClient.DeleteRoom`) and clear presence. Use a delayed job from [015-background-jobs](../015-background-jobs/spec.md) so it survives an API restart; log failures (FR-014, decided 2026-12-04) (Gap 4) *(Done by 015 Phase 3: `DeleteClassroomRoomJob`, scheduled by `CompleteCourseSessionCommandHandler`; see [015 tasks](../015-background-jobs/tasks.md) T023–T026.)*
- [X] T038 Block removed participants per classroom: keep a block list (Redis or database), check it in join (403) and hub connect (abort), close their SignalR connections, and add a moderator `AllowParticipant` hub method to lift the block (FR-011a, decided 2026-12-04) (Gap 5) *(Done: `IClassroomBlockStore` in Redis; join returns 403 "removed", hub connect aborts, hub calls, chat and history refuse; `RemoveClassroomParticipantCommand` blocks first, then removes from LiveKit; `ClassroomConnectionRegistry` plus the `EducationPlatform:ClassroomEvictions` pub/sub channel close the connections on every instance; `AllowParticipant` sends `AllowClassroomParticipantCommand`. The course's teacher can't be removed.)*
- [X] T039 [P] Give Redis presence and hand-raise keys an expiry, or sweep them when a classroom closes (Gap 6) *(Done: both. Lua scripts renew keys for 24 hours on every write, and `DeleteClassroomRoomJob` now also clears hands, blocks and media grants.)*
- [X] T040 [P] Add validators for the GetClassroomMessages limit, Join and GetLiveClassroom; rename `IsSuccess` to `Succeeded` (Gap 8) *(Done: validators for every classroom query and command, the limit check moved out of the handler, `Succeeded` everywhere, enums start at 0.)*
- [X] T041 Move the access check into one Application service used by all four handlers (Gap 7) *(Done: `IClassroomAccessService` in `Application/LiveClassrooms/Access`, used by all classroom use cases. Status and block checks stay in each use case.)*
- [X] T042 [P] Return ProblemDetails from the join and get endpoints (Gap 9) *(Done: `ClassroomProblems` for join, get and chat history: 403, 404, 409 with title and detail.)*
- [X] T043 Paged, read-only REST endpoint for a Closed classroom's chat, for the course's teacher, admins and actively enrolled students. Reuse the access check from T041 (FR-015, decided 2026-12-04) (Gap 10) *(Done: `GET /api/classrooms/{id}/messages?pageNumber&pageSize`, `GetClassroomChatHistoryQuery`, `ClassroomMessageRepository.GetPageAsync`. Also readable while Open; blocked participants get 403.)*
- [ ] T044 [P] Make `docs/SecretsInits` match `infra/livekit/livekit.yaml`, and consider loading the local LiveKit secret from `.env` instead of committing it (Gap 11)
- [ ] T045 Classroom frontend: `@microsoft/signalr` and `livekit-client`, video grid, chat, hand queue, moderator controls, a `/live-classes` page. This is a new feature: `/speckit-specify` (Gap 12)
- [X] T047 Student media permissions: tokens for students without publish rights, moderator `AllowMedia` and `RevokeMedia` hub methods using LiveKit `UpdateParticipant`, a `MediaPermissionsUpdated` broadcast, and keeping the grant for rejoins in the same classroom (FR-011b, decided 2026-12-04) (Gap 13) *(Done: the token grants publishing only to moderators and granted students; `SetParticipantMediaPermissionCommand` stores the grant in Redis and calls LiveKit `UpdateParticipant`; the hub broadcasts `MediaPermissionsUpdated`, also to the caller on connect. The grant survives a rejoin and is revoked on removal.)*
- [X] T048 Include screen share sources (`SCREEN_SHARE`, `SCREEN_SHARE_AUDIO`) in the student permission grant and revoke from T047, with tests (FR-011c, flow modeling 2026-12-04) (Gap 13) *(Done: `LiveKitMediaPermissions` lists camera, microphone, screen share and screen share audio for both the token and `UpdateParticipant`; covered by the token tests.)*
- [ ] T049 Expose the recording status (013) in the classroom state and broadcast changes, so the UI can show REC (FR-016, needs 013) (Gap 14)
- [X] T046 Integration tests: Redis Lua scripts (presence first and last connection, hand queue order), and a two-instance SignalR backplane smoke test *(Done: `RedisClassroomStoreTests` (presence first and last connection, hand queue order, block and grant sets, 24-hour expiry, eviction across two connections), `SignalRBackplaneTests` (two TestServer instances on one Redis), and `ClassroomMessageRepositoryTests` for paging.)*

---

## Dependencies & Execution Order

- **Start with T034, then T033.** First write hub tests that show the bug, then fix it.
- T035 can run alongside T034.
- Do T036, T040, T041 and T042 after T035, so refactors are covered by tests.
- T037 should be designed together with 003's T038 (how completion side effects are handled).
- T036, T037, T038, T043 and T047 were decided on 2026-12-04 (see the spec's Clarifications).
- T038 and T047 add hub methods, so do them after T033 (hub state fix) and T034 (hub tests).
- T037 is the platform's first delayed task. Choose the mechanism in the plan.
- T045 depends on T033 (otherwise the client can't chat or raise hands) and on 003's T044 (schedule UI).
- T046 shares integration-test setup with the other features' integration tasks.

## Notes

- Quality gates for any gap fix: `dotnet format`, `dotnet build`, unit tests, architecture tests.
- Integration tests need Docker (Testcontainers for PostgreSQL and Redis).
