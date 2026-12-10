# Contract: Course Teacher API (027)

Backend owns these shapes (AGENTS.md). Routes use `/api/courses/{id:guid}`. Errors are ProblemDetails with a
`title` and a `detail`, as in 001.

## 1. Change the teacher (EXISTING, extended)

`PUT /api/courses/{id}/teacher`, policy `AdminOnly`.

Request body (unchanged):

```json
{ "teacherId": "8b0c...-..." }
```

Response 200: the course, as `GET /api/courses/{id}` returns it (section 4).

| Status | When | `detail` |
|--------|------|----------|
| 400 | Not an active Teacher (`InvalidTeacher`, existing) | "The assigned teacher does not exist, is inactive, or does not have the Teacher role." |
| 400 | Same as the current teacher (`SameTeacher`, NEW) | "The course already has this teacher." |
| 403 | Not an Admin | (no body) |
| 404 | Course not found | (no body) |
| 409 | Archived (existing) | "Archived courses cannot be modified." |
| 409 | A session is Live (`SessionLive`, NEW) | "Complete the live session before changing the teacher." |

Every 400 and 409 has `title` "Course teacher cannot be changed." The client tells the two 409s apart by the
course state it reloads, not by the text; for the live case it shows "End the live session first".

Side effects on 200, in one save: a teacher-change history entry (section 3), a `CourseAssigned` notification for
the new teacher and a `CourseUnassigned` notification for the former teacher ([notifications.md](notifications.md)).
None on any error.

## 2. Check schedule clashes (NEW)

`GET /api/courses/{id}/teacher-clashes?teacherId={guid}`, policy `AdminOnly`. Read-only.

Response 200:

```json
{
  "items": [
    {
      "session": { "id": "...", "title": "Week 3", "startsAt": "2026-12-14T10:00:00Z", "endsAt": "2026-12-14T11:00:00Z" },
      "clashingSession": {
        "id": "...", "title": "Lab 2", "startsAt": "2026-12-14T10:30:00Z", "endsAt": "2026-12-14T11:30:00Z",
        "status": "Scheduled",
        "courseId": "...", "courseTitle": "Physics 1"
      }
    }
  ]
}
```

`items` is empty when there are no clashes. Ordered by `session.startsAt`, then `clashingSession.startsAt`. The
rule is in [data-model.md](../data-model.md#clash-rule-fr-016-research-r8).

| Status | When |
|--------|------|
| 400 | `teacherId` missing or empty (validator), or not an active Teacher (`InvalidTeacher`) |
| 403 | Not an Admin |
| 404 | Course not found |

## 3. Teacher-change history (NEW)

`GET /api/courses/{id}/teacher-changes`, policy `AdminOnly`.

Response 200, newest first:

```json
{
  "items": [
    {
      "id": "...",
      "changedAt": "2026-12-09T14:02:11Z",
      "changedBy": { "id": "...", "displayName": "Admin One" },
      "previousTeacher": { "id": "...", "displayName": "Teacher A" },
      "newTeacher": { "id": "...", "displayName": null }
    }
  ]
}
```

`displayName` is null when the user can't be found or has no display name; the client shows "Unknown user".

| Status | When |
|--------|------|
| 403 | Not an Admin |
| 404 | Course not found |

## 4. Read a course (EXISTING, extended)

`GET /api/courses/{id}`: the response gains two fields.

| Field | Type | Who gets a value |
|-------|------|------------------|
| `teacherDisplayName` | `string \| null` | Everyone who can read the course; null when the teacher has no name or isn't found |
| `teacherIsActive` | `boolean \| null` | Admins only; null for everyone else |

## 5. List courses (EXISTING, extended)

`GET /api/courses`:

- New query parameter `inactiveTeacher` (`true` to keep only courses whose teacher is deactivated or missing). It
  combines with `search`, `status`, `teacherId` and `sort` (020). Applied for Admins only; ignored for others.
- Each item gains `teacherIsActive` (`boolean | null`): a value for Admins, null for everyone else.
  `teacherDisplayName` is unchanged (016).

## Frontend mapping

`src/features/courses/types.ts` and `api/courses-api.ts` gain: `teacherIsActive` on `Course`,
`inactiveTeacher` on `GetCoursesParams`, `reassignCourseTeacher(id, teacherId)`,
`getCourseTeacherClashes(id, teacherId)` and `getCourseTeacherChanges(id)`, with types `TeacherClash` and
`CourseTeacherChange`.
