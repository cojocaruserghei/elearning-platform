# Feature Specification: Live Classrooms

**Feature Branch**: `feature/live_classroom` (historical; merged into `main`)

**Created**: 2026-12-04

**Status**: migrated

**Input**: Reverse-engineered from existing code. Sources:
- `src/EducationPlatform.Domain/Entities/{LiveClassroom,ClassroomMessage}.cs`
- `src/EducationPlatform.Application/LiveClassrooms/`
- `src/EducationPlatform.Api/{Endpoints/LiveClassrooms,Hubs/ClassroomHub.cs}`
- `src/EducationPlatform.Infrastructure/{LiveClassrooms,LiveKit}/`
- `infra/livekit/livekit.yaml`

There are **no tests** for this feature, so every behavior below comes from reading the code. None
of it has been checked by running it.

**Depends on**:
- [001-course-management](../001-course-management/spec.md): course ownership.
- [002-enrollments](../002-enrollments/spec.md): students need an Active enrollment.
- [003-course-sessions](../003-course-sessions/spec.md): starting a session creates the classroom, and completing it closes the classroom.
- The user's display name (`IUserProfileRepository`), from Identity & Users.

> This spec describes what the system **does today**, or what the code is plainly *trying* to do.
> The most serious problem is in [Known Gaps](#known-gaps) #1: most realtime actions in the hub
> probably fail at runtime.

## Clarifications

### Session 2026-12-04

- Q: Can a participant removed from a live class join it again? → A: Not until a moderator lifts the block. Removed users can't join video or connect to chat for that classroom, and their open SignalR connections are closed. Removing someone from the whole course is 002's removal.
- Q: When a classroom closes, when should the video call end? → A: After a short grace period of 5 minutes. The LiveKit room is then deleted, which disconnects everyone, and presence is cleared.
- Q: Can students read a class's chat after it ends? → A: Yes, read-only. The course's teacher, admins and actively enrolled students can read a Closed classroom's chat through a paged REST endpoint. Nobody can post.
- Q: Who can turn on camera and microphone in a live class? → A: Teachers and admins always can. Students join with publishing off, and can publish only after a moderator allows them. A moderator can take the permission back.
- Q: What happens when a user with no display name joins a live class? → A: They join under a generic name built from their user ID, `Participant` plus the first 4 characters of the ID (for example "Participant 1a2b"). Joining and connecting are no longer refused for a missing name.
- Q: Can students share their screen? → A: Yes, under the same moderator permission as camera and microphone. Moderators can always share and can stop a student's share. *(Flow modeling 2026-12-04.)*
- Q: Do participants see that the class is recorded (013)? → A: Yes. A REC indicator is shown in the classroom while recording. No join-time consent step; consent comes with enrolling (002 FR-001a). *(Flow modeling 2026-12-04.)*
- Q: Which mechanism runs the 5-minute room deletion (FR-014)? → A: The shared background-job mechanism ([015](../015-background-jobs/spec.md)). *(Flow modeling 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Join a live class with video (Priority: P1)

When a session is live, its teacher, an admin, or an actively enrolled student opens the classroom
and gets a LiveKit token to join the video room. The course's teacher and admins join as
moderators.

**Why this priority**: Live video teaching is what this feature exists for.

**Independent Test**: Start a session (003). As an enrolled student, call
`POST /api/classrooms/{id}/join`. The response is 200 with a LiveKit server URL, an access token, and
`isModerator: false`.

**Acceptance Scenarios**:

1. **Given** an Open classroom, **When** an Admin, the owning Teacher, or a Student with an Active enrollment joins, **Then** they receive `serverUrl`, `accessToken`, `expiresAt`, `participantId`, `displayName` and `isModerator` (200).
2. **Given** an Admin or the owning Teacher, **When** they join, **Then** `isModerator` is true and their LiveKit token has the `RoomAdmin` permission.
3. **Given** any participant, **When** a token is issued, **Then** it allows joining room `classroom-{classroomId:N}` and subscribing to media, but **not** publishing data. Moderators may publish audio and video. Students MUST NOT be able to publish until a moderator allows them (FR-011b). *(Clarified 2026-12-04; built by T047.)* It is valid for `LiveKit:TokenLifetimeMinutes` (default 60, allowed 1–1440).
4. **Given** a Closed classroom, **When** someone joins, **Then** 409.
5. **Given** another teacher, a student who isn't enrolled or has withdrawn, or a user with no recognized role, **When** they join, **Then** 403. **Given** a classroom that doesn't exist, **Then** 404.
6. **Given** a user without a display name, **When** they join, **Then** they join as "Participant" followed by the first 4 characters of their user ID (for example "Participant 1a2b"). The same name is used in the hub, chat and the LiveKit token. *(Clarified 2026-12-04; built by T036.)*
7. **Given** any allowed user, **When** they call `GET /api/classrooms/{id}`, **Then** they receive classroom details: course title, session title and times, classroom and session status, created and closed times.

---

### User Story 2 - Chat during class (Priority: P1)

Participants connected to the classroom's SignalR hub send text messages. Everyone in the classroom
receives them live, and the 50 most recent messages are sent to anyone who connects.

**Why this priority**: Chat is the main way students take part without using their microphone.

**Independent Test**: Two allowed users connect to `/hubs/classrooms/{id}`. One calls
`SendMessage("hi")`, and both receive `MessageReceived`. A third user connects and receives
`ChatHistoryReceived` containing "hi".

**Acceptance Scenarios**:

1. **Given** a connected participant, **When** they call `SendMessage(content)`, **Then** the message is saved with their display name and sent to the classroom group as `MessageReceived`. *(Gap 1 fixed by T033; covered by hub tests.)*
2. **Given** message content that is empty, only whitespace, or longer than 2000 characters after trimming, **When** sent, **Then** it is rejected.
3. **Given** a user connecting, **When** the connection succeeds, **Then** they receive `ChatHistoryReceived` with up to 50 recent messages, oldest first.
4. **Given** a Closed classroom, **When** someone sends a message, **Then** it is refused (`ClassroomClosed`).
5. **Given** a Closed classroom, **When** the course's teacher, an admin or an actively enrolled student requests its chat through REST, **Then** 200 with a paged list of messages, oldest first. Anyone else, and a participant still blocked from the classroom, gets 403. History is also readable while the classroom is Open. *(Clarified 2026-12-04; built by T043 as `GET /api/classrooms/{id}/messages?pageNumber&pageSize`, page size 1–100, default 50.)*

---

### User Story 3 - See who is present (Priority: P2)

Participants see who else is in the classroom. A user who has several tabs or devices open appears
once, and others are told when someone joins or leaves.

**Why this priority**: Teachers need to know who is there.

**Independent Test**: User A connects and receives `ParticipantsUpdated`. User B connects, and A
receives `ParticipantJoined(B)`. B closes all their connections, and A should receive
`ParticipantLeft(B)`.

**Acceptance Scenarios**:

1. **Given** a user connecting, **When** the connection succeeds, **Then** they are added to the group `classroom-{id:N}`, their connection is recorded in Redis, and they receive `ParticipantsUpdated` and `RaisedHandsUpdated`.
2. **Given** a user's **first** connection to the classroom, **When** they connect, **Then** the others receive `ParticipantJoined({userId, displayName})`. Additional tabs don't send this.
3. **Given** a user's **last** connection closing, **When** they disconnect, **Then** their raised hand is lowered and the others receive `ParticipantLeft(userId)`. *(Gap 1 fixed by T033.)*
4. **Given** a classroom that is closed, missing or not allowed, **When** someone connects, **Then** the connection is aborted. A participant removed from the classroom is also aborted (FR-011a). A user without a display name connects under the generic name from FR-004a. *(Clarified 2026-12-04; built by T036 and T038.)*

---

### User Story 4 - Raise and lower a hand (Priority: P2)

A student raises their hand to ask to speak. Everyone sees the queue of raised hands, oldest first.
The student can lower their hand again.

**Why this priority**: This keeps a lesson orderly when there are many participants.

**Independent Test**: A student calls `RaiseHand()`, and everyone receives `RaisedHandsUpdated` with
that student in the list. They call `LowerHand()`, and the list is broadcast without them.

**Acceptance Scenarios**:

1. **Given** a connected participant, **When** they call `RaiseHand()`, **Then** they are added to the classroom's queue with the time, and `RaisedHandsUpdated` is broadcast. Raising an already-raised hand does nothing. *(Gap 1 fixed by T033.)*
2. **Given** a raised hand, **When** its owner calls `LowerHand()`, **Then** it is removed and the updated list is broadcast.
3. **Given** a session being completed (003), **When** its classroom closes, **Then** all raised hands for that classroom are cleared.

---

### User Story 5 - Moderate the classroom (Priority: P2)

A teacher or admin lowers a participant's hand or removes a participant from the class.

**Why this priority**: Teachers need a way to deal with disruptive participants.

**Independent Test**: The teacher calls `RemoveParticipant(studentId)`. The student is disconnected
from the LiveKit room, their hand is lowered, and they receive `ParticipantRemoved(classroomId)`.

**Acceptance Scenarios**:

1. **Given** a connected Teacher or Admin, **When** they call `LowerParticipantHand(userId)`, **Then** that hand is removed and the list is broadcast. *(Gap 1 fixed by T033.)*
2. **Given** a connected Teacher or Admin and a participant who is present, **When** they call `RemoveParticipant(userId)`, **Then** the user is removed from the LiveKit room, their hand is lowered, and they receive `ParticipantRemoved(classroomId)`.
3. **Given** a Student, **When** they call either method, **Then** a `HubException` is raised.
4. **Given** a participant who isn't present or an empty ID, **When** they're removed, **Then** a `HubException` is raised.
5. **Given** a removed participant, **When** they call join or connect to the hub for that classroom again, **Then** 403 (join) or the connection is aborted (hub). Their open SignalR connections to the classroom are closed when they're removed: every API instance closes the ones it holds, told through Redis pub/sub. A moderator (the course's teacher or the acting user) can't be removed. *(Clarified 2026-12-04; built by T038.)*
6. **Given** a removed participant, **When** a moderator calls `AllowParticipant(userId)`, **Then** the block is lifted and the user can join and connect again. Lifting a block that doesn't exist raises a `HubException`. Everyone in the classroom receives `ParticipantAllowed(userId)`. *(Clarified 2026-12-04; built by T038.)*
7. **Given** a connected student, **When** a moderator calls `AllowMedia(userId)`, **Then** the student can publish audio and video straight away, and everyone receives `MediaPermissionsUpdated`. **When** the moderator calls `RevokeMedia(userId)`, **Then** the student's tracks are unpublished and they can't publish again until allowed. A Student calling either method gets a `HubException`, and so does targeting someone who isn't an actively enrolled student of the course. A newly connected client receives the current list as `MediaPermissionsUpdated`. If the student isn't in the LiveKit room yet, the grant is still stored and applies to their next token. *(Clarified 2026-12-04; built by T047 and T048.)*
8. **Given** a classroom that closes, **Then** its removal blocks no longer matter, because nobody can join a Closed classroom. A removal in one classroom doesn't affect the course's other sessions.

---

### Edge Cases

- A user with several connections (tabs or devices) is counted once. `ParticipantJoined` and `ParticipantLeft` are sent only for the first and last connection.
- If loading chat history fails while connecting, the connection is undone: presence removed, group left, hand lowered, `ParticipantLeft` sent if it was the last connection, and the connection aborted.
- Every hub method checks again that the classroom is Open and the user is allowed (`GetActiveClassroomIdAsync`). A classroom that closes mid-session makes later calls fail.
- Closing a classroom (completing the session in 003) sends `ClassroomClosed`. Video MUST keep running for a 5-minute grace period so people can say goodbye. Then the LiveKit room is deleted, which disconnects everyone, and Redis presence for the classroom is cleared (FR-014). During the grace period no new tokens are issued, because joining a Closed classroom is refused. If deleting the room fails, the failure is logged and video ends when tokens expire. *(Built by T037; the same job now also sweeps hands, blocks and media grants, T039.)*
- A user with no display name MUST join and connect as "Participant" plus the first 4 characters of their user ID (FR-004a). Two such users could get the same name, which is accepted because the ID stays the real identity. *(Built by T036.)*
- Chat history MUST stay readable, read-only, after the classroom closes (FR-015). Blocks are swept with the rest of the classroom's Redis state after closing, so a removed student can read the history of a closed classroom.
- A student whose enrollment is no longer Active (withdrawn, or removed from the course in 002) can't read the chat history, even for classes they attended.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Exactly one LiveClassroom MUST exist per started session (unique `CourseSessionId`). The session start in 003 creates it as Open.
- **FR-002**: A classroom MUST only move from Open to Closed, with `closedAt` not earlier than `createdAt`.
- **FR-003**: Only Admins, the owning Teacher, and students with an Active enrollment MUST be able to view, join, connect to, chat in, or read the history of a classroom.
- **FR-004**: Joining MUST return a LiveKit token for room `classroom-{id:N}`, with the user ID as identity, the display name as name, `RoomAdmin` for moderators, and data publishing disabled. Media publishing MUST be allowed for moderators and, for students, only per FR-011b.
- **FR-004a**: When a user has no display name, the classroom MUST use "Participant {first 4 characters of the user ID}" as their name for joining, the hub, chat messages and the LiveKit token. Joining and connecting MUST NOT be refused for a missing name. *(Clarified 2026-12-04; built by T036.)*
- **FR-005**: Joining, connecting and chatting MUST be refused once the classroom is Closed. Reading history stays allowed (FR-015).
- **FR-006**: Chat messages MUST be 1–2000 characters after trimming, stored with the sender ID and display name, and broadcast to the classroom group.
- **FR-007**: On connect, the hub MUST send the participant list, the raised hands, and the last 50 messages, oldest first.
- **FR-008**: Presence MUST be tracked per connection, with join and leave events only for a user's first and last connection.
- **FR-009**: Raised hands MUST be a queue ordered by raise time. Raising again does nothing, and lowering a hand that isn't raised does nothing.
- **FR-010**: Only Teachers and Admins MUST be able to lower another user's hand or remove a participant.
- **FR-011**: Removing a participant MUST disconnect them from the LiveKit room and notify them with `ParticipantRemoved`.
- **FR-011a**: A removed participant MUST be blocked from that classroom: join returns 403, hub connections are aborted, and their existing hub connections are closed. Only a moderator of that classroom can lift the block. The block applies only to that classroom. *(Clarified 2026-12-04; built by T038.)*
- **FR-011b**: Students MUST join without permission to publish audio or video. A moderator MUST be able to allow a connected student to publish, and to take that back. The change applies to the student's current LiveKit session (participant permission update) and to any new token they get by rejoining in the same classroom. Everyone is told through the hub. *(Clarified 2026-12-04; built by T047.)*
- **FR-011c**: The FR-011b permission MUST also cover screen sharing (LiveKit sources `SCREEN_SHARE` and `SCREEN_SHARE_AUDIO`). Moderators MUST always be able to share, and MUST be able to stop a student's share by revoking the permission. *(Flow modeling 2026-12-04; built by T048.)*
- **FR-012**: When a user's last connection closes, their hand MUST be lowered and others told with `ParticipantLeft`.
- **FR-013**: Chat messages MUST be kept. They are never deleted (foreign key restricted).
- **FR-014**: 5 minutes after a classroom closes, the system MUST delete its LiveKit room, ending video for everyone, and clear the classroom's Redis presence. The delay needs a scheduled or background task, which survives a restart of the API instance that closed the classroom. *(Clarified 2026-12-04; built by T037.)*
- **FR-015**: The course's teacher, admins and actively enrolled students MUST be able to read a Closed classroom's chat, paged and oldest first, through REST. Nobody can post to a Closed classroom. *(Clarified 2026-12-04; built by T043.)*
- **FR-016**: The classroom MUST show a REC indicator to everyone while the session's recording ([013](../013-session-recordings/spec.md)) is in the Recording state. *(Flow modeling 2026-12-04; backend shipped in 013, the indicator itself waits for the classroom UI, see Gap 14.)*

### Key Entities

- **LiveClassroom** (`Domain/Entities/LiveClassroom.cs`): ID, CourseSessionId (unique), Status,
  CreatedAt, ClosedAt. Methods: `Create`, `Close`.
- **LiveClassroomStatus**: `Open = 1`, `Closed = 2`.
- **ClassroomMessage** (`Domain/Entities/ClassroomMessage.cs`): ID, ClassroomId, SenderId,
  SenderDisplayName (max 256), Content (max 2000), SentAt. Created only through `Create`, which
  checks its inputs.
- **Redis-only state** (not stored in the database):
  - **Presence**: set `EducationPlatform:Presence:{classroom}:participant:{user}:connections` and
    hash `...:{classroom}:participants` (user → display name).
  - **Raised hands**: sorted set `EducationPlatform:HandRaises:{classroom}:queue` (scored by raise
    time) and hash `...:display-names`.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| View classroom / join / connect / chat / history | ✅ | ✅ own course | ✅ Active enrollment | otherwise 403 or connection aborted; removed participants blocked (clarified) |
| Read chat after class (Closed) | ✅ | ✅ own course | ✅ Active enrollment | clarified 2026-12-04, not built |
| Moderator in LiveKit (`RoomAdmin`) | ✅ | ✅ own course | ❌ | — |
| Publish camera and microphone | ✅ | ✅ own course | only when a moderator allows (clarified, not built) | — |
| Raise / lower own hand | ✅ | ✅ | ✅ | must be connected |
| Lower another's hand / remove participant | ✅ | ✅ (checked by role only) | ❌ | the connection check already requires owning the course |

The REST endpoints use `AuthenticatedUser`. The hub uses `[Authorize(Roles = "Admin,Teacher,Student")]`.
Browsers send the hub's bearer token as the `access_token` query parameter; middleware in
`Program.cs` copies it into the `Authorization` header for `/hubs/classrooms`.

## Business Rules & State Transitions

```text
 session start (003)          session complete (003)
        │                              │
        ▼                              ▼
      Open ─────────── close ─────────► Closed
  (join, connect, chat,          (everything refused; clients get
   hands, moderation)             ClassroomClosed; hands cleared;
                                  video room deleted after 5 min — clarified, not built)
```

## API Surface

### REST

| Operation | Route | Success | Failures |
|-----------|-------|---------|----------|
| Get classroom | `GET /api/classrooms/{id}` | 200 details | 403, 404 |
| Join (video token) | `POST /api/classrooms/{id}/join` | 200 `{serverUrl, accessToken, expiresAt, participantId, displayName, isModerator, canPublishMedia}` | 403 (not allowed, or removed), 404, 409 (closed) |
| Chat history | `GET /api/classrooms/{id}/messages?pageNumber=1&pageSize=50` | 200 `{items, totalCount, pageNumber, pageSize, totalPages}`, oldest first | 400 (paging), 403 (incl. removed), 404 |

Every failure is a ProblemDetails response with a title and detail (T042). A bad ID or paging value is
400 from the validators (T040).

### SignalR hub: `/hubs/classrooms/{classroomId}`

| Direction | Name | Payload |
|-----------|------|---------|
| client → server | `SendMessage` | `content` |
| client → server | `RaiseHand`, `LowerHand` | — |
| client → server | `LowerParticipantHand`, `RemoveParticipant` | `participantId` (moderators only) |
| client → server | `AllowParticipant` | `participantId` (moderators only): lifts a removal block |
| client → server | `AllowMedia`, `RevokeMedia` | `participantId` (moderators only): student publish permission |
| server → group | `MediaPermissionsUpdated` | list of student IDs allowed to publish (also sent to the caller on connect) |
| server → group | `ParticipantAllowed` | user ID whose block was lifted |
| server → caller | `ParticipantsUpdated`, `RaisedHandsUpdated`, `ChatHistoryReceived` | lists, sent on connect |
| server → group | `ParticipantJoined` / `ParticipantLeft` | participant / user ID |
| server → group | `MessageReceived` | `{id, senderId, senderDisplayName, content, sentAt}` |
| server → group | `RaisedHandsUpdated` | `[{userId, displayName, raisedAt}]` |
| server → user | `ParticipantRemoved` | `classroomId` |
| server → group | `ClassroomClosed` | `classroomId` (sent from 003's complete endpoint) |

The SignalR backplane is Redis (`AddStackExchangeRedis`), so this works across several API instances.

## Data & Migrations

- **Tables**:
  - `LiveClassrooms` (`20261201153055_AddLiveClassrooms`): unique index on `CourseSessionId`, foreign key to `CourseSessions` with delete restricted.
  - `ClassroomMessages` (`20261201180012_AddClassroomMessages`): foreign key to `LiveClassrooms` with delete restricted, index on (`ClassroomId`, `SentAt`).
- **Related**: `20261201164421_AddUserDisplayName` added the display name used in chat and video.
- **Redis**: presence, hand-raise, block (`EducationPlatform:Blocks:{id}`) and media-grant (`EducationPlatform:MediaGrants:{id}`) keys. Every write renews them for 24 hours, and `DeleteClassroomRoomJob` deletes them all 5 minutes after the classroom closes (Gap 6). Removals reach every API instance through the `EducationPlatform:ClassroomEvictions` pub/sub channel.

## Realtime Behavior

- **Live updates**: every event listed in the hub table above. Group name: `classroom-{id:N}`.
- **Audio/video**: LiveKit server from `compose.yaml`, configured by `infra/livekit/livekit.yaml`
  (ports 7880, 7881/tcp, 7882/udp). Tokens are created by `LiveKitClassroomConnectionTokenProvider`.
  Participants are removed with `LiveKitRoomService.RemoveParticipantAsync`. `http(s)` URLs are
  turned into `ws(s)` for the client.

## Frontend Experience

**Not implemented.** `/live-classes` renders a `PlaceholderPage`. `package.json` has no
`@microsoft/signalr` or `livekit-client` dependency.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: An allowed user can join video and chat within one round trip after the session starts.
- **SC-002**: Messages reach every connected participant in the classroom, including across API instances through the Redis backplane.
- **SC-003**: Presence and raised hands show who is actually connected. Stale entries don't survive a disconnect.
- **SC-004**: No one outside the course's teacher, admins, and actively enrolled students can join or read anything in the classroom.
- **SC-005**: Unit tests cover the hub, handlers, endpoints and token claims; integration tests cover the Redis scripts, key expiry, the eviction channel and the backplane across two instances (T034, T035, T046). There's still no client, so SC-001 isn't shown end to end (Gap 12).

## Assumptions

- Data publishing in LiveKit (`CanPublishData = false`) is off on purpose, so chat goes only through
  SignalR, where it is stored.
- Inside the hub, the moderator flag comes from the access check at connect time (admins and the
  course's teacher), not from the role claim.
- `infra/livekit/livekit.yaml` is for local development only.

## Known Gaps

### Open

11. **The local setup instructions don't match the config.** `docs/SecretsInits` sets
    `LiveKit:ApiSecret` to `secret`, but `infra/livekit/livekit.yaml` uses a different key secret,
    so tokens created by following the docs would be rejected. The YAML also commits that local dev
    secret to the repository. `docs/` and `infra/` belong to the Platform agent (T044).
12. **No frontend.** There's no classroom page, video client or SignalR client. Needs its own
    feature through `/speckit-specify` (T045).
14. **No recording indicator.** FR-016 needs the recording status from 013 in the classroom state
    and UI (T049). The backend part shipped in 013: `GET /api/classrooms/{classroomId}` returns
    `isRecording`, and the hub sends `RecordingStateChanged` (`{ isRecording }`) when a recording starts or
    ends. The REC badge itself waits for the classroom UI (Gap 12).
15. **A removed admin isn't blocked.** The access check knows admins only for the acting user, so
    removing an admin who joined as a participant disconnects them once, but blocks apply only to
    non-moderators. Removing the course's teacher is refused.
16. **Keys can expire during a very long class.** Redis keys are renewed on every write for 24
    hours. A classroom with no presence, hand, block or grant change for 24 hours would lose that
    state.

### Resolved

| Gap | What was wrong | Fixed by |
|-----|----------------|----------|
| 1 | Hub state was kept in instance fields, so every method call after connect failed and disconnect skipped cleanup | T033: state lives in `Context.Items`; T034 hub tests failed first (6 of 15), then passed |
| 2 | No tests | T034, T035 (unit), T046 (integration) |
| 3 | The join endpoint repeated the join logic, and a missing display name gave 400 | T036: the endpoint sends `JoinLiveClassroomCommand`; FR-004a generic name in join, hub and chat |
| 4 | Closing didn't end video | T037 (015 `DeleteClassroomRoomJob`) |
| 5 | Removing a participant wasn't enforced | T038: Redis block list, checked by join, hub connect, hub calls, chat and history; connections closed on every instance; `AllowParticipant` |
| 6 | Redis keys never expired | T039: 24-hour expiry renewed on write, plus a full sweep by `DeleteClassroomRoomJob` |
| 7 | The access check was copied 4 times | T041: `IClassroomAccessService`, used by every classroom use case |
| 8 | Inconsistent validation and result names | T040: validators for every classroom query and command; `Succeeded`; enums start at 0 |
| 9 | Bare error responses | T042: ProblemDetails from join, get and chat history |
| 10 | No chat history after class | T043: paged REST chat history |
| 13 | Everyone could publish media | T047, T048: students get no publish rights; `AllowMedia` and `RevokeMedia` cover camera, microphone and screen share, through LiveKit `UpdateParticipant` and the next token |
