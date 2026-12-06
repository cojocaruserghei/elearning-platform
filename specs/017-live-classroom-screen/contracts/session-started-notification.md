# Contract: "Session is live" notification (017 FR-016a)

- **Type**: `SessionStarted` (value 10), in-app only, never emailed.
- **Recipients**: every student with an Active enrollment in the course when the session starts.
- **When**: in the same save as the start (`StartCourseSessionCommandHandler`).
- **Dedup key**: `session-started:<sessionId>:<userId>` (the dedup index is unique across all users).
- **Payload**:

```json
{
  "courseId": "…",
  "courseTitle": "Algebra I",
  "sessionId": "…",
  "sessionTitle": "Week 3",
  "classroomId": "…"
}
```

- **Text** (`notification-text.ts`): "{sessionTitle} in {courseTitle} is live" (en, ro, ru).
- **Target** (`notification-target.ts`): `/classrooms/{classroomId}`.
- **After the session ended**: the classroom screen shows "This session has ended" with a link to the
  course.
- **Bell timing**: the unread count polls every 60 s (existing), so the bell may show it up to a minute
  after the start (SC-008).
