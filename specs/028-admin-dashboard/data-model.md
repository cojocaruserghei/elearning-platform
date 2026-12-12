# Data Model: Admin Dashboard

**Feature**: [spec.md](spec.md) | **Research**: [research.md](research.md)

No entity, table, column or index is added (plan: Schema change No). Everything below is a read model computed from
existing data on each request and never stored. Together, `DashboardCounts`, `CourseSizeGroup`, `TopCourseRow` and `PeriodCount` are the spec's "Dashboard summary" entity.

## Sources (existing)

| Source | Columns used | Used for |
|--------|--------------|----------|
| `Courses` | `Id`, `Title`, `Status`, `TeacherId` | status counts, size groups, top 5 |
| `Enrollments` | `CourseId`, `StudentId`, `Status`, `EnrolledAt` | enrolled students, size groups, top 5, trend |
| Identity users | `Id`, `DisplayName`, `IsActive`, `CreatedAt` | student totals, teacher name, registrations |
| Identity user roles and roles | role name `Student` | who is a student |
| `SessionRecordings` | `Status`, `DurationSeconds` | recording time and count |
| `CourseMaterials` | `SizeBytes`, `ScanStatus` | document count and size |

## Application read models (`Application/AdminDashboard/Models`)

### DashboardCounts

Returned by `IAdminDashboardReadRepository.GetCountsAsync`.

| Field | Type | Rule |
|-------|------|------|
| `DraftCourses` | int | courses with `Status = Draft` |
| `PublishedCourses` | int | `Status = Published` |
| `ArchivedCourses` | int | `Status = Archived` |
| `ActiveStudents` | int | users with `IsActive` and the `Student` role |
| `EnrolledStudents` | int | of those, users with at least one `Active` enrollment |
| `ReadyRecordings` | int | recordings with `Status = Ready` |
| `RecordedSeconds` | long | sum of `DurationSeconds` of Ready recordings (the database requires one) |
| `Documents` | int | materials with `ScanStatus <> Infected` |
| `DocumentBytes` | long | sum of `SizeBytes` of those materials |

Derived on the record: `TotalCourses = Draft + Published + Archived`;
`NotEnrolledStudents = ActiveStudents − EnrolledStudents` (never negative).

### CourseSizeGroup

| Field | Type | Rule |
|-------|------|------|
| `Key` | enum `None`, `Small`, `Medium`, `Large` | 0; 1–10; 11–50; 51 or more Active enrollments |
| `CourseCount` | int | Published and Archived courses in the group; 0 if none |

Always four groups, in that order. Each Published or Archived course is in exactly one; the counts add up to
`PublishedCourses + ArchivedCourses`. Input: `GetActiveEnrollmentCountsAsync` returns one integer per Published or
Archived course (0 included).

### TopCourseRow

Returned by `GetTopCoursesAsync(5)`.

| Field | Type | Rule |
|-------|------|------|
| `CourseId` | Guid | |
| `Title` | string | |
| `Status` | `CourseStatus` | Published or Archived |
| `TeacherDisplayName` | string | always present: a course's teacher is a required reference |
| `EnrolledStudents` | int | Active enrollments, at least 1 |

Order: `EnrolledStudents` descending, then `Title` ascending, then `CourseId`. At most 5 rows; fewer when fewer
courses have students; none when no course has any. The API adds `rank` (1–5) in that order.

### TrendRange (enum)

| Value | Unit | Periods | First period |
|-------|------|---------|--------------|
| `Last30Days` (default) | day | 30 | today − 29 days |
| `Last12Weeks` | ISO week (Monday start) | 12 | this week's Monday − 11 weeks |
| `Last12Months` | month | 12 | first day of this month − 11 months |

"Today", "this week" and "this month" are in the Admin's time zone at the `TimeProvider`'s current time.

### PeriodCount

| Field | Type | Rule |
|-------|------|------|
| `PeriodStart` | `DateOnly` | local start date of the period in the Admin's time zone |
| `Enrollments` | int | enrollments whose `EnrolledAt` falls in the period, any status |
| `Registrations` | int | users with the `Student` role whose `CreatedAt` falls in the period, active or not |

### TrendPeriod, TrendCounts

`TrendPeriods.Build` returns one `TrendPeriod` per period: `Date` (`DateOnly`, local) and `StartsAt` (the UTC instant
that day starts). `GetTrendCountsAsync(periodStarts)` takes those instants and returns `TrendCounts`: for each series, a
count by the period's index in the list. It leaves out periods without data; `TrendPeriods.Fill` shows those as 0. Totals for the range are the sums of each series.

## Validation rules

| Input | Rule | Failure |
|-------|------|---------|
| `range` | a string that parses (case-insensitive) to one of the three `TrendRange` values; missing = `Last30Days` | 400 validation problem |
| `timeZone` | required, at most 64 characters, found by `TimeZoneInfo.TryFindSystemTimeZoneById` | 400 validation problem |
| caller | has the Admin role | `Forbidden` → 403 (also blocked earlier by the `AdminOnly` policy) |

## State transitions

None. The dashboard reads only; the statuses it counts are changed by their own features (001, 002, 005, 012,
013).
