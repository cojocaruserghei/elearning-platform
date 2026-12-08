# Data Model: "Live Now" Page and Teacher "Students" Page (018)

No entity, column or migration changes. The feature reads existing entities and adds read models.

## Existing entities read

| Entity | Fields used | Notes |
|--------|-------------|-------|
| `CourseSession` (003) | `Id`, `CourseId`, `Title`, `StartsAt`, `EndsAt`, `Status` | `StartWindowLead` (15 min) and `IsInStartWindow` are reused, not copied. |
| `LiveClassroom` (004) | `Id`, `CourseSessionId`, `Status`, opened time | A live item needs an `Open` classroom; its opened time is `startedAt`, as in 016's `LiveCourseSession`. |
| `Course` (001) | `Id`, `Title`, `Status`, `TeacherId` | Ownership: `TeacherId == current user`. |
| `Enrollment` (002) | `CourseId`, `StudentId`, `Status`, `EnrolledAt`, `WithdrawnAt`, `RemovedBy` | Active → "Enrolled"; Withdrawn → "Left". `RemovedBy != null` → removed by the teacher. |
| `ApplicationUser` (005/014) | `Id`, `DisplayName`, `Email`, `AvatarKey`, `IsActive` | Avatar URL built by the Api's `AvatarUrls`, as the roster does. |

## New read models (Application)

### LiveNowSession (`CourseSessions/Models`)

One session on the caller's Live Now page.

| Field | Type | Rule |
|-------|------|------|
| `SessionId` | Guid | |
| `CourseId` | Guid | |
| `CourseTitle` | string | |
| `SessionTitle` | string | |
| `StartsAt`, `EndsAt` | DateTimeOffset | scheduled times |
| `Status` | `CourseSessionStatus` | `Live` or `Scheduled` only |
| `StartedAt` | DateTimeOffset? | set for live items (classroom opened time), null for upcoming |
| `LiveClassroomId` | Guid? | set for live items |
| `IsTeaching` | bool | the caller owns the course |

`StartWindowOpensAt` is not stored in the model: the endpoint maps it as
`StartsAt - CourseSession.StartWindowLead` for upcoming items.

**Selection**:

- **Course**: the caller teaches it (Teacher role), or the caller has an Active enrollment in it (Student
  role).
- **Live**: `Status == Live` and the classroom is `Open`; ordered by `StartedAt`, then `SessionId`.
- **Upcoming**: `Status == Scheduled`, `EndsAt > now` and `StartsAt < now + 7 days`; ordered by
  `StartsAt`, then `SessionId`.

### TeacherStudent (`Enrollments/DTO`)

| Field | Type | Rule |
|-------|------|------|
| `StudentId` | Guid | unique within a result |
| `DisplayName` | string | sort key |
| `Email` | string? | as in `CourseRosterEntry`: null for teachers (014 FR-005) |
| `AvatarKey` | string? | mapped to a URL by the endpoint |
| `IsActive` | bool | account status |
| `FirstEnrolledAt` | DateTimeOffset | earliest `EnrolledAt` across the teacher's courses |
| `Courses` | list of `TeacherStudentCourse` | at least one; ordered by course title |

### TeacherStudentCourse

| Field | Type | Rule |
|-------|------|------|
| `CourseId`, `CourseTitle` | Guid, string | the teacher's course |
| `CourseStatus` | `CourseStatus` | Archived is shown as a mark |
| `EnrollmentStatus` | `EnrollmentStatus` | Active or Withdrawn (one row per course; enrollment is unique per course and student) |
| `EnrolledAt`, `WithdrawnAt` | DateTimeOffset, DateTimeOffset? | |
| `WasRemoved` | bool | `RemovedBy != null` |

### TeacherStudentFilter

| Field | Type | Rule |
|-------|------|------|
| `Search` | string? | trimmed; ≤ 100 chars; matches display name (and email for Admins), case-insensitive, partial |
| `CourseId` | Guid? | must belong to the teacher to match anything |
| `Status` | `All` / `Enrolled` / `Left` | Enrolled: ≥ 1 Active enrollment in the teacher's courses; Left: none Active |
| `Page`, `PageSize` | int | ≥ 1; 1–50, default 20 |

## State transitions

None. Start (003) is the only write reachable from these pages, and it is unchanged.
