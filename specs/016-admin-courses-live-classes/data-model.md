# Data Model: Admin Navigation, Live Classes and One Courses View (016)

No table, column, index or migration changes. This feature adds read models and one value object, all in
Application.

## Existing entities used

| Entity | Fields used | Notes |
|--------|-------------|-------|
| `Course` | `Id`, `Title`, `Description`, `TeacherId`, `Status`, `CreatedAt`, `UpdatedAt` | Unchanged. Can't be archived while a session is live (`ArchiveCourseError.SessionLive`). |
| `CourseSession` | `Id`, `CourseId`, `Title`, `StartsAt`, `EndsAt`, `Status` | Unchanged. Listed when `Status == Live`; Finish uses `Complete` (Live → Completed). |
| `LiveClassroom` | `Id`, `CourseSessionId`, `Status`, `CreatedAt` | Unchanged. `CreatedAt` is when the session went live (research R2). Watch requires `Status == Open`. |
| `ApplicationUser` | `Id`, `DisplayName` | Unchanged. Source of the teacher's display name. |

## New read models and value objects

### CourseListFilter (value object, `Application/Courses/Models`)

| Field | Type | Rules |
|-------|------|-------|
| `Search` | `string?` | Trimmed; empty means none; at most 200 characters; matched case-insensitively against any part of `Course.Title`. |
| `Status` | `CourseStatus?` | `Draft`, `Published` or `Archived`; null means all. |
| `TeacherId` | `Guid?` | Null means all; `Guid.Empty` is rejected. |

It narrows the set the caller may already see (Admin: all; Teacher: own; Student: Published + enrolled).

### CourseListItem (read model, `Application/Courses/Models`)

| Field | Type | Notes |
|-------|------|-------|
| `Course` | `Course` | As today. |
| `TeacherDisplayName` | `string?` | Null when the teacher has no display name or no longer exists. |

### LiveCourseSession (read model, `Application/CourseSessions/Models`)

| Field | Type | Source |
|-------|------|--------|
| `SessionId` | `Guid` | `CourseSession.Id` |
| `CourseId` | `Guid` | `CourseSession.CourseId` |
| `CourseTitle` | `string` | `Course.Title` |
| `SessionTitle` | `string` | `CourseSession.Title` |
| `TeacherId` | `Guid` | `Course.TeacherId` |
| `TeacherDisplayName` | `string?` | `ApplicationUser.DisplayName` |
| `ScheduledStartsAt` | `DateTimeOffset` | `CourseSession.StartsAt` |
| `ScheduledEndsAt` | `DateTimeOffset` | `CourseSession.EndsAt` |
| `StartedAt` | `DateTimeOffset` | `LiveClassroom.CreatedAt` |
| `LiveClassroomId` | `Guid` | `LiveClassroom.Id` |

Included only when `CourseSession.Status == Live` and its classroom is `Open`. Ordered by `StartedAt`,
then `SessionId`.

### Observer token (LiveKit grants, Infrastructure)

| Grant | Value |
|-------|-------|
| `RoomJoin` | true |
| `Room` | `classroom-<classroomId:N>` |
| `CanSubscribe` | true |
| `CanPublish` | false |
| `CanPublishData` | false |
| `CanPublishSources` | empty |
| `RoomAdmin` | false |
| `Hidden` | true |
| Identity | `observer-<userId:N>` |
| Name | the Admin's display name (not shown to anyone, since the participant is hidden) |

## State transitions

Unchanged. Finish is the existing `CourseSession` Live → Completed transition, which also closes the
`LiveClassroom` (Open → Closed). Any other start state is refused with 409 (BR-001).
