# Contract: Live sessions (016 US2)

## GET /api/course-sessions/live

Every session that is live right now. Policy `AdminOnly`.

### Query parameters

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `page` | int | 1 | ≥ 1 |
| `pageSize` | int | 20 | 1–50 |

### 200 OK

```json
{
  "items": [
    {
      "sessionId": "8f6c…",
      "courseId": "1b2a…",
      "courseTitle": "Algebra I",
      "sessionTitle": "Week 3: Linear equations",
      "teacherId": "5d9e…",
      "teacherDisplayName": "Ana Popescu",
      "scheduledStartsAt": "2026-12-06T09:00:00+00:00",
      "scheduledEndsAt": "2026-12-06T10:00:00+00:00",
      "startedAt": "2026-12-06T08:52:13+00:00",
      "liveClassroomId": "c41f…"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

- Only sessions in status `Live` with an `Open` classroom.
- Ordered by `startedAt`, then `sessionId`.
- `teacherDisplayName` may be `null`; the UI then shows "Unknown teacher".

### Errors

| Status | When |
|--------|------|
| 400 | `page` or `pageSize` out of range (validation problem) |
| 401 | Not signed in |
| 403 | Signed in without the Admin role |

## Finish: POST /api/courses/{courseId}/sessions/{sessionId}/complete (existing, 003)

Unchanged. How the Live classes page reads its responses:

| Response | UI outcome |
|----------|------------|
| 204 / 200 | Toast "Session finished"; the list refreshes |
| 404 | "This session has already ended."; the list refreshes. Ignored (no message) when this tab has just finished the same session |
| 409 "Session cannot be completed." | Same as 404 |
| 409 "Session was changed by another request." | The usual problem message; the session stays listed |
| 403 | The usual permission message |
