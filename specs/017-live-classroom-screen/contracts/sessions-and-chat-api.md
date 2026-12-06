# Contract: Sessions list, join and chat history (017)

## GET /api/courses/{courseId}/sessions (existing, extended)

Two new fields per session (unchanged otherwise):

```json
{
  "sessions": [
    {
      "id": "…",
      "courseId": "…",
      "title": "Week 3",
      "status": "Live",
      "classroomId": "c41f…",
      "hasChat": true
    }
  ]
}
```

| Field | Type | Rule |
|-------|------|------|
| `classroomId` | GUID or null | The session's classroom, set once the session has been started (open or closed) |
| `hasChat` | bool | The session's classroom has at least one message |

UI: Join session when `status == "Live"` and `classroomId` is set; View chat when
`status == "Completed"`, `classroomId` is set and `hasChat` is true.

## POST /api/classrooms/{classroomId}/join (existing, 004)

Unchanged. Response: `serverUrl`, `accessToken`, `expiresAt`, `participantId`, `displayName`,
`isModerator`, `canPublishMedia`. `409` when the classroom is closed or the participant was removed;
`403` without access. The token is never logged or stored by the client beyond the connection.

## GET /api/classrooms/{classroomId} (existing, 004)

Titles, times, statuses and `isRecording` for the header. CHANGED (017): also `courseId` (Finish, sharing,
"Back to course"), `isModerator` and `isCourseTeacher` (an Admin who doesn't teach the course is sent to
016's watch screen).

## GET /api/classrooms/{classroomId}/messages (existing, 004, CHANGED item shape)

Oldest first, paged, any classroom status; teacher, Admins and actively enrolled students. Items gain
`sharedMaterial` as in [classroom-hub.md](classroom-hub.md). Used by View chat.

## Materials (existing, 012)

- `GET /api/courses/{courseId}/materials`: the share picker lists `Clean` items.
- `POST /api/courses/{courseId}/materials` (multipart): upload during the session; then `ShareMaterial`.
- Download endpoint (012): opening a card; refuses anything not Clean.
