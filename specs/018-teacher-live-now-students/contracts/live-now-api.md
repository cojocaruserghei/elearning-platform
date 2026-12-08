# Contract: Live Now (018 US1–US3)

## GET /api/me/live-now

The caller's live sessions and their sessions in the next 7 days. Policy `AuthenticatedUser`. No
parameters: "now" is server time.

### 200 OK

```json
{
  "serverNow": "2026-12-07T09:58:00+00:00",
  "live": [
    {
      "sessionId": "8f6c…",
      "courseId": "1b2a…",
      "courseTitle": "Algebra I",
      "sessionTitle": "Week 3: Linear equations",
      "startsAt": "2026-12-07T09:00:00+00:00",
      "endsAt": "2026-12-07T10:00:00+00:00",
      "startedAt": "2026-12-07T08:52:13+00:00",
      "liveClassroomId": "c41f…",
      "isTeaching": true
    }
  ],
  "upcoming": [
    {
      "sessionId": "93aa…",
      "courseId": "1b2a…",
      "courseTitle": "Algebra I",
      "sessionTitle": "Week 4: Inequalities",
      "startsAt": "2026-12-07T14:00:00+00:00",
      "endsAt": "2026-12-07T15:30:00+00:00",
      "startWindowOpensAt": "2026-12-07T13:45:00+00:00",
      "isTeaching": true
    }
  ]
}
```

- **Which courses**: courses the caller teaches (Teacher role) or is actively enrolled in (Student role).
  Each session appears once.
- **`live`**: status `Live` with an `Open` classroom, ordered by `startedAt`, then `sessionId`.
- **`upcoming`**: status `Scheduled`, `endsAt > serverNow` and `startsAt < serverNow + 7 days`, ordered
  by `startsAt`, then `sessionId`. Cancelled and Completed sessions never appear.
- **`startWindowOpensAt`**: `startsAt − 15 minutes` (`CourseSession.StartWindowLead`). The UI shows Start
  only when `isTeaching` is true and the browser's clock is at or after this time. The server still
  checks the window on Start.
- **`serverNow`**: the server time used to pick `live` and `upcoming`, for information and debugging.
  The UI does not use it: day groups ("Today", "Tomorrow") and the Start button use the browser's clock
  and local date.

### Errors

| Status | When |
|--------|------|
| 401 | Not signed in |
| 403 | Signed in with neither the Teacher nor the Student role |

## Start: POST /api/courses/{courseId}/sessions/{sessionId}/start (existing, 003)

Unchanged. How Live Now reads its responses:

| Response | UI outcome |
|----------|------------|
| 204 | The live-now query refetches; the session moves to the live section with Join |
| 409 "Session is outside its start window." | The existing message; the list refetches |
| 409, session not Scheduled (started elsewhere, cancelled) | The existing message; the list refetches |
| 404 / 403 | The usual not-found or permission message; the list refetches |
