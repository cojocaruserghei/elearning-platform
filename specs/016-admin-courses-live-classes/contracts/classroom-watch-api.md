# Contract: Watch a live classroom (016 US3)

## POST /api/classrooms/{classroomId:guid}/watch

Issues a hidden, subscribe-only LiveKit token for an Admin. Policy `AdminOnly`. No request body.

### 200 OK

```json
{
  "serverUrl": "ws://localhost:7880",
  "accessToken": "<jwt>",
  "expiresAt": "2026-12-06T10:52:13+00:00",
  "classroomId": "c41f…",
  "courseId": "1b2a…",
  "sessionId": "8f6c…",
  "courseTitle": "Algebra I",
  "sessionTitle": "Week 3: Linear equations",
  "startedAt": "2026-12-06T08:52:13+00:00"
}
```

- The token's grants are listed in [data-model.md](../data-model.md) ("Observer token"): subscribe only,
  hidden, no publishing of media or data, not a room admin, identity `observer-<userId:N>`.
- `courseId` and `sessionId` let the screen call Finish (see [live-sessions-api.md](live-sessions-api.md)).
- The response and the token are never logged. The handler logs only "Admin {UserId} started watching
  classroom {ClassroomId}".

### Errors

| Status | Error value | When |
|--------|-------------|------|
| 401 | — | Not signed in |
| 403 | `Forbidden` | Signed in without the Admin role |
| 404 | `NotFound` | No such classroom |
| 409 | `ClassroomClosed` | The classroom is closed (the session has ended); ProblemDetails title "Classroom is closed." |

## Chat while watching: GET /api/classrooms/{classroomId}/messages (existing, 004)

Unchanged. It returns messages oldest first, so the newest ones are on the last page. The view-only
screen always uses `pageSize=50`:

1. On open: `pageNumber=1`, to read `totalCount`; then `pageNumber=ceil(totalCount / 50)` (the last page;
   1 when there are no messages).
2. Every 3 seconds while the tab is visible: the current last page again. If the response's `totalCount`
   shows a later page now exists, it also loads that page and makes it the current last page.
3. Scrolling to the top loads the previous page.

Messages are merged by id in send order. It never calls `ClassroomHub`, so the
Admin is never added to presence. A `409` or `404` stops polling and shows "This session has ended". A
`403` stops polling, disconnects from the room and shows the usual permission message with "Back to live
classes" (the Admin role was removed while watching).

## Retry after a lost connection

Retry calls `POST /api/classrooms/{classroomId}/watch` again and connects with the new pass; it never
reuses an old one. `403`, `404` and `409` from that call show the permission, not-found and "This session
has ended" states.
