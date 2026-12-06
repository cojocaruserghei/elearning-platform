# Contract: `GET /api/me/course-sessions` (changed by 010)

**Owner**: Backend (AGENTS.md). Built by 003 FR-013. 010 changes two things, marked **010** below.
The frontend mirrors it in `features/schedule/types.ts` and `api/schedule-api.ts`.

## Request

`GET /api/me/course-sessions?from={iso}&to={iso}[&status={status}]...`

| Query | Required | Rules |
|-------|----------|-------|
| `from` | yes | ISO 8601 with offset. Inclusive |
| `to` | yes | ISO 8601 with offset. Exclusive. Later than `from`, at most 62 days after it |
| `status` | no | `Scheduled`, `Live`, `Completed` or `Cancelled`. **010: may repeat**, for example `status=Scheduled&status=Live`. Leaving it out means every status. One value behaves as before |

Policy: `AuthenticatedUser`.

## Scope

| Caller | Sessions returned |
|--------|-------------------|
| Admin | all |
| **010:** Teacher and Student | sessions of courses they teach, plus courses with their Active enrollment, each session once |
| Teacher | sessions of courses they teach |
| Student | sessions of courses with their Active enrollment |

Only sessions whose `startsAt` is in `[from, to)` are returned, ordered by `startsAt`, then `id`.

## Response 200

```json
{
  "sessions": [
    {
      "id": "guid",
      "courseId": "guid",
      "courseTitle": "Algebra",
      "teacherDisplayName": "Ana Popescu",
      "title": "Week 3: Quadratics",
      "description": null,
      "startsAt": "2026-12-08T15:00:00+00:00",
      "endsAt": "2026-12-08T16:30:00+00:00",
      "status": "Live",
      "liveClassroomId": "guid or null",
      "isTeaching": false
    }
  ]
}
```

- `liveClassroomId`: set only when the session is Live and its classroom is Open (unchanged).
- **010** `isTeaching`: `true` when the caller is the course's teacher, for every role, Admins
  included. New field, so existing clients aren't affected.

## Errors

| Status | When |
|--------|------|
| 400 | `from` or `to` missing; `to` not later than `from`; span over 62 days; an unknown `status` value (a name, case ignored; numbers are refused). The endpoint parses the names itself, because FastEndpoints can't bind a repeated enum value into a list |
| 401 | Not signed in |
| 403 | Signed in without the Admin, Teacher or Student role |
