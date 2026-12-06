# Contract: Classroom hub (017)

Hub: `/hubs/classrooms/{classroomId:guid}`, existing (004). The client passes the bearer token as the
`access_token` query parameter. Everything below exists unless marked NEW or CHANGED.

## Server → client events

| Event | Payload | Client use |
|-------|---------|-----------|
| `ChatHistoryReceived` | `ClassroomChatMessage[]` (last 50, oldest first) | Fill the chat on (re)connect |
| `MessageReceived` | `ClassroomChatMessage` (CHANGED: `sharedMaterial`) | Append to chat |
| `SharedMaterialUpdated` | `{ materialId, scanStatus }` (NEW) | Update attachment cards |
| `ParticipantsUpdated` | `ClassroomParticipant[]` | Participant list on connect |
| `ParticipantJoined` / `ParticipantLeft` | participant / participant id | Update the list |
| `RaisedHandsUpdated` | `RaisedHand[]` | Hand markers |
| `MediaPermissionsUpdated` | allowed participant ids | Publishing state in the list; a student publishes only while their id is in it |
| `ParticipantAllowed` | participant id | A removed participant was let back in (004 FR-011a) |
| `ParticipantRemoved` | participant id | Current user: "You were removed"; others: drop from list |
| `RecordingStateChanged` | `{ isRecording }` | REC badge |
| `ClassroomClosed` | classroom id | "This session has ended"; chat read-only |

`ClassroomChatMessage`:

```json
{
  "id": "…",
  "senderId": "…",
  "senderDisplayName": "Ana Popescu",
  "content": "Here are today's slides",
  "sentAt": "2026-12-06T09:05:00+00:00",
  "sharedMaterial": {
    "id": "…",
    "fileName": "week3.pdf",
    "contentType": "application/pdf",
    "sizeBytes": 1048576,
    "scanStatus": "Pending"
  }
}
```

## Client → server methods

| Method | Who | Errors (HubException message) |
|--------|-----|-------------------------------|
| `SendMessage(content)` | Everyone not removed | existing |
| `ShareMaterial(materialId, content?)` (NEW) | The course's teacher | "Only the course's teacher can share documents." · "The classroom is closed." · "The document was not found." · "The document belongs to another course." · "The document was rejected." · "The document is still being checked. Share it when it's ready." · "The message is too long." |
| `RaiseHand()` / `LowerHand()` | Students | existing |
| `LowerParticipantHand(participantId)` | Moderators | existing |
| `AllowMedia(participantId)` / `RevokeMedia(participantId)` | Moderators | existing: Allow and Stop publishing (004 FR-011b) |
| `AllowParticipant(participantId)` | Moderators | existing: lets a removed participant back in (004 FR-011a) |
| `RemoveParticipant(participantId)` | Moderators | existing |

`ShareMaterial` rules: the material belongs to the classroom's course; it is `Clean`, or `Pending` and
uploaded by the caller within the last 10 minutes; `content` is optional (at most 2,000 characters). On
success the hub sends `MessageReceived` to the group. A `Pending` material outside those rules gets the
"still being checked" error. Scan status values on the wire are `Pending`, `Clean` and `Infected`.
