# Data Model: Schedule UI

**Feature**: [spec.md](./spec.md) | **Research**: [research.md](./research.md) | **Date**: 2026-12-06

010 adds no entity, table or migration. It changes one query's inputs and outputs (research R1, R2)
and adds frontend view models. Field names below are the canonical ones for tasks to cite.

## Backend (changed)

### `GetMyCourseSessionsQuery` (Application, changed)

| Field | Type | Rules |
|-------|------|-------|
| `From` | `DateTimeOffset?` | Required (unchanged) |
| `To` | `DateTimeOffset?` | Required; later than `From`; `To - From` at most 62 days (unchanged) |
| `Statuses` | `IReadOnlyCollection<CourseSessionStatus>?` | Replaces `Status`. Optional; null or empty means every status. Each value must be a defined `CourseSessionStatus`. Duplicates are ignored |

### `CourseSessionRange` (Application DTO, changed)

| Field | Type | Rules |
|-------|------|-------|
| `From`, `To` | `DateTimeOffset` | As above |
| `Statuses` | `IReadOnlyCollection<CourseSessionStatus>` | Replaces `Status`. Empty means no status filter |

The range keeps its meaning: sessions with `StartsAt` in `[From, To)`.

### `CourseSessionWithCourse` (Application DTO, changed)

| Field | Type | Notes |
|-------|------|-------|
| `Session` | `CourseSession` | Unchanged |
| `CourseTitle` | `string` | Unchanged |
| `TeacherId` | `Guid` | **New**: the course's `TeacherId`, so the handler can set `IsTeaching` |
| `TeacherDisplayName` | `string` | Unchanged |
| `LiveClassroomId` | `Guid?` | Unchanged: set only when Live and the classroom is Open |

### `MyCourseSession` (Application DTO, new, in `GetMyCourseSessions/`)

| Field | Type | Notes |
|-------|------|-------|
| `Item` | `CourseSessionWithCourse` | The row from the repository |
| `IsTeaching` | `bool` | `Item.TeacherId == caller`, for every role including Admin (research R2) |

`GetMyCourseSessionsResult.Sessions` becomes `IReadOnlyList<MyCourseSession>`.

### Scope (`ICourseSessionRepository`, changed)

| Method | Status |
|--------|--------|
| `GetAllWithCoursesAsync(range)` | Unchanged (Admin) |
| `GetForUserWithCoursesAsync(userId, includeTaught, includeEnrolled, range)` | **New**: sessions of courses where `TeacherId == userId` (when `includeTaught`) **or** the user has an `Active` enrollment (when `includeEnrolled`). Each session once, ordered by `StartsAt`, then `Id` |
| `GetByTeacherWithCoursesAsync`, `GetByStudentWithCoursesAsync` | **Removed**, replaced by the method above |

Handler scope by roles:

| Caller roles | Scope |
|--------------|-------|
| Admin (with any others) | all sessions |
| Teacher and Student | taught ∪ enrolled |
| Teacher only | taught |
| Student only | enrolled (Active) |
| none of these | `Forbidden` (unchanged) |

## Frontend (new, `features/schedule/`)

### `MySession` (`types.ts`, mirrors the response item)

| Field | Type | Notes |
|-------|------|-------|
| `id`, `courseId` | `string` | |
| `courseTitle`, `teacherDisplayName`, `title` | `string` | |
| `description` | `string \| null` | |
| `startsAt`, `endsAt` | `string` | ISO 8601 UTC |
| `status` | `CourseSessionStatus` | From `features/course-sessions/types.ts` |
| `liveClassroomId` | `string \| null` | |
| `isTeaching` | `boolean` | New in 010 |

The response is `GetMySessionsResponse { sessions: MySession[] }`, as the API's
`GetMyCourseSessionsResponse` (contract: [my-course-sessions-api.md](./contracts/my-course-sessions-api.md)).

### `ScheduleView` and `ScheduleState`

| Field | Type | Rules |
|-------|------|-------|
| `view` | `'month' \| 'week'` | Default `week` on narrow screens, `month` otherwise. Kept in the URL as `?view=` |
| `anchor` | local date (`YYYY-MM-DD`) | Default today. Kept in the URL as `?date=` so Back and reload keep the place |
| `narrow` | `boolean` | `matchMedia('(max-width: 767px)')`. In week view it shows one day |

### `VisibleRange` (`calendar.ts`)

| Field | Type | Rules |
|-------|------|-------|
| `days` | `Date[]` | Local midnights: 42 for month, 7 for week, 1 for narrow week |
| `requestFrom` | `string` | ISO UTC of local midnight one day before `days[0]` (research R4) |
| `requestTo` | `string` | ISO UTC of local midnight after the last day. `requestTo - requestFrom` is at most 62 days |

### `DaySegment` (`calendar.ts`, week view)

| Field | Type | Rules |
|-------|------|-------|
| `session` | `MySession` | |
| `day` | `Date` | Local midnight of the column |
| `startMinute`, `endMinute` | `number` | 0–1440, from that day's local midnight. `endMinute - startMinute` at least 30 when drawn |
| `continuesBefore`, `continuesAfter` | `boolean` | The session started on an earlier day or ends on a later one |
| `column`, `columns` | `number` | Overlap layout (research R6) |

### Display rule (`isShown`)

A session is shown when `status == 'Live'`, or when `status == 'Scheduled'` and `endsAt > now`
(research R1). The page applies it after every fetch and re-render.
