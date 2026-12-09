# Data Model: Enrollment Notifications for Teachers (025)

No table or column changes. The existing `Notifications` table (011) stores the new type.

## NotificationType (existing enum, Domain)

| Value | Name | New |
|-------|------|-----|
| 1–10 | existing types | |
| 11 | `StudentEnrolled` | yes |

Stored as an integer, so no migration.

## StudentEnrolledPayload (new, Application)

Stored as the notification's JSON payload (camelCase, 011 `NotificationPayloads.JsonOptions`).

| Field | Type | Rule |
|-------|------|------|
| `courseId` | GUID | The course the student enrolled in. |
| `courseTitle` | string | The course title when the notification was created or last combined. |
| `count` | int, ≥ 1 | Number of enrollments folded into this notification. |
| `latestStudentName` | string, may be empty | The latest student's display name, cut to the display-name limit (256); empty when the student has none, and the client then shows "A student". Never the email or user name. |
| `latestViaInvitation` | bool | True when the latest student enrolled by accepting an invitation. |

**Combining** (`ICombinablePayload.CombineWith`): `count` = previous `count` + 1; the other fields take the new
values.

## Notification row for this type (existing entity)

| Field | Value |
|-------|-------|
| `UserId` | The course's `TeacherId` at the time of enrollment (FR-008). |
| `Type` | `StudentEnrolled` |
| `CombineKey` | `student-enrolled:{courseId}` |
| `CreatedAt` | Enrollment time from `TimeProvider`; starts the 5-minute window. |
| `ReadAt` | null until read; a read row is never combined into (research R4). |

**Lifecycle**: created unread → possibly updated by later enrollments while unread and within 5 minutes →
read by the teacher → deleted after 180 days (011 FR-009).

## SendStudentEnrolledEmailJob (new, Application)

| Field | Type | Rule |
|-------|------|------|
| `NotificationId` | GUID | The notification created for the first enrollment of the window. |
| `UserId` | GUID | The teacher. |

Scheduled for `CreatedAt + 5 minutes`; runs once, up to 3 attempts (015).

## StudentEnrolledEmail (new, Application email model)

`RecipientName`, `CourseId`, `CourseTitle`, `Count`, `LatestStudentName`, `LatestViaInvitation`; template name
`StudentEnrolled`.
