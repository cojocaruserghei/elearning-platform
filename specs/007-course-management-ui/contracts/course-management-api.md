# Contract: Course Management UI

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md) | **Date**: 2026-12-05

This is the hand-off point between Backend and Frontend (AGENTS.md). Backend owns every shape below.
Only one endpoint is new; the rest already exist and are listed so the frontend has one place to look.

JSON uses camelCase. Times are ISO 8601 UTC strings. Errors are ProblemDetails
(`application/problem+json`) with `title` and `detail`.

## New

### `GET /api/users/teachers`

Policy `AdminOnly`. Lists Active users in the Teacher role, for the Admin's teacher picker (FR-010,
research R2).

Query string:

| Name | Type | Default | Rules |
|------|------|---------|-------|
| `search` | string | — | Optional; matches display name or email, ignoring case; at most 256 characters |
| `page` | int | 1 | At least 1 |
| `pageSize` | int | 20 | 1–100 |

`200 OK`:

```json
{
  "items": [
    { "id": "0b6c…", "displayName": "Maria Popescu" }
  ],
  "totalCount": 1,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

Items come in the same order as `GET /api/users` (by email, which isn't returned), because the query
reuses `IIdentityService.ListAsync`. Each item has exactly `id` and `displayName`: no email, roles
or lockout data.

| Status | When |
|--------|------|
| 400 | Invalid paging or a search over 256 characters (validation ProblemDetails) |
| 401 | No or invalid token |
| 403 | Caller is not an Admin |

## Existing endpoints used (unchanged)

### Courses (001)

| Call | Body | Success | Failures shown |
|------|------|---------|----------------|
| `GET /api/courses?pageNumber&pageSize` | — | 200 `{ items, totalCount, pageNumber, pageSize, totalPages }` | — |
| `GET /api/courses/{id}` | — | 200 `{ id, title, description, teacherId, status, createdAt, updatedAt }` | 403, 404 |
| `POST /api/courses` | `{ title, description, teacherId? }` | 201 | 400, 403, 409 (teacher required, not allowed, invalid) |
| `PUT /api/courses/{id}` | `{ title, description }` | 200 | 400, 403, 404, 409 archived |
| `POST /api/courses/{id}/publish` | — | 200 | 403, 404, 409 not Draft |
| `POST /api/courses/{id}/unpublish` | — | 200 | 403, 404, 409 not Published |
| `POST /api/courses/{id}/archive` | — | 200 | 403, 404, 409 already archived, live session, concurrent change |
| `POST /api/courses/{id}/restore` | — | 200 (Admin) | 403, 404, 409 not Archived |
| `DELETE /api/courses/{id}` | — | 204 | 403, 404, 409 not Draft, has content |

`status` is `Draft`, `Published` or `Archived`.

### Sessions (003)

| Call | Body | Success | Failures shown |
|------|------|---------|----------------|
| `GET /api/courses/{courseId}/sessions` | — | 200 `{ sessions: [{ id, courseId, title, description, startsAt, endsAt, status, createdAt, updatedAt }] }` | 403, 404 |
| `POST /api/courses/{courseId}/sessions` | `{ title, description, startsAt, endsAt }` | 201 | 400 (start in the past, end before start), 403, 404, 409 archived, overlap |
| `PUT /api/courses/{courseId}/sessions/{sessionId}` | `{ title, description }` | 204 | 400, 403, 404, 409 |
| `PUT /api/courses/{courseId}/sessions/{sessionId}/schedule` | `{ startsAt, endsAt, reason }` | 204 | 400, 403, 404, 409 |
| `DELETE /api/courses/{courseId}/sessions/{sessionId}` | `{ reason }` | 204 | 400, 403, 404, 409 |
| `POST /api/courses/{courseId}/sessions/{sessionId}/start` | — | 204 | 403, 404, 409 outside start window, invalid status |
| `POST /api/courses/{courseId}/sessions/{sessionId}/complete` | — | 204 | 403, 404, 409 invalid status |

Session `status` is `Scheduled`, `Live`, `Completed` or `Cancelled`. Cancel sends the reason in the
DELETE body, as 003 defines.

### Roster (002)

| Call | Success | Failures shown |
|------|---------|----------------|
| `GET /api/courses/{id}/enrollments?pageNumber&pageSize` | 200 `{ items: [{ studentId, displayName, email, status, enrolledAt, withdrawnAt, isBlocked }], totalCount, pageNumber, pageSize, totalPages }` | 403, 404 |
| `DELETE /api/courses/{id}/enrollments/{studentId}` | 204 | 403, 404, 409 already withdrawn, archived |
| `POST /api/courses/{id}/enrollments/{studentId}/unblock` | 204 | 403, 404, 409 not blocked |

`email` is null unless the caller is an Admin.

### Current user (005)

`GET /api/users/me` → `{ id, email, userName, displayName, emailConfirmed, roles }`. The page compares
`id` with the course's `teacherId` (research R10).

## Error messages (research R3)

The frontend never shows a raw status code or server text (SC-002). `problem-messages.ts` maps each
failure to a translation key:

1. A known `detail` (or `title`, for the enrollment conflicts) for that action → its own key.
2. Otherwise the status → the action's fallback key.

Known texts, as the backend sends them today:

| Action | Server text | Key |
|--------|-------------|-----|
| delete course | "Course has content; archive it instead." | `courses.errors.deleteHasContent` |
| delete course | "Only draft courses can be deleted." | `courses.errors.deleteNotDraft` |
| archive course | "Complete the live session before archiving the course." | `courses.errors.archiveSessionLive` |
| archive course | "The course is already archived." | `courses.errors.alreadyArchived` |
| archive course | "The course's sessions changed while it was being archived. Try again." | `courses.errors.concurrentChange` |
| update course | "Archived courses cannot be modified." | `courses.errors.archived` |
| create course | "An administrator must specify a teacher." | `courses.errors.teacherRequired` |
| create course | "The assigned teacher does not exist, is inactive, or does not have the Teacher role." | `courses.errors.invalidTeacher` |
| session commands | "Sessions of an archived course cannot be changed." | `sessions.errors.courseArchived` |
| session commands | "The session or its course changed while this request was running, …" | `sessions.errors.concurrentChange` |
| start session | "A session can be started from 15 minutes before its start time until its end time." | `sessions.errors.outsideStartWindow` |
| plan or reschedule | "The course's teacher already has a scheduled or live session during this time." | `sessions.errors.overlap` |
| remove student | "Enrollment already withdrawn." | `roster.errors.alreadyWithdrawn` |
| remove student | "Course is archived." | `roster.errors.courseArchived` |
| lift block | "Student is not blocked." | `roster.errors.notBlocked` |

Status fallbacks, for every action:

| Status | Key | Extra behavior |
|--------|-----|----------------|
| 400 | `errors.validation` (or the field messages, when present) | Input is kept |
| 403 | `errors.notOwner` ("You no longer own this course"); `errors.forbidden` for the teacher picker | Refetch the course |
| 404 | `errors.notFound` | Back to `/courses` |
| 409 | `<group>.errors.conflict`, where the group is `courses`, `sessions`, `roster` or `users` | Refetch the course (Edge Cases) |
| 429 | `errors.tooManyRequests` | — |
| 5xx, network | `common.unexpectedError` | Input is kept |

If the backend changes one of these texts, the fallback still shows a translated message; the test for
`problem-messages.ts` lists every known text so the change is noticed.

## Frontend routes

| Route | Guard | Shows |
|-------|-------|-------|
| `/courses` | `ProtectedRoute` | Course cards with status badges; "New course" for Teacher and Admin; Delete on Draft cards the viewer manages |
| `/courses/new` | `RoleProtectedRoute` (Admin, Teacher) | Create form; Admins also get the teacher picker |
| `/courses/:id` | `ProtectedRoute` | `CourseManagementView` for the owner or an Admin (`?tab=details\|sessions\|students`); `CourseStudentView` for everyone else |
