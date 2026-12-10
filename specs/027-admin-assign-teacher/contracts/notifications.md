# Contract: Teacher-Change Notifications (027)

Two new notification types in the existing list, count, read and live-delivery operations (011, 022). No new
endpoint.

## Types

| `type` | Recipient | Payload | Opens |
|--------|-----------|---------|-------|
| `CourseAssigned` | The new teacher | `{ "courseId": "...", "courseTitle": "Algebra 101" }` | `/courses/{courseId}` |
| `CourseUnassigned` | The former teacher | `{ "courseId": "...", "courseTitle": "Algebra 101" }` | nothing: shown as plain text, not a link |

Both are created in the same save as the change, never combined, and delivered live with the 022 toast and sound.
Deactivated or missing users get nothing.

## Text (en; ro and ru translated)

| Type | In-app and toast | Email subject |
|------|------------------|---------------|
| `CourseAssigned` | "Algebra 101 was assigned to you" | "You are now the teacher of Algebra 101" |
| `CourseUnassigned` | "Algebra 101 was moved to another teacher" | "Algebra 101 was moved to another teacher" |

## Email

Sent when the recipient's email notifications are on (011 FR-005), in their preferred language, with the
unsubscribe link (011 FR-006). Templates `CourseAssigned` and `CourseUnassigned`, each in en, ro and ru, as
subject, text and HTML. `CourseAssigned` links to `{appUrl}/courses/{courseId}`; `CourseUnassigned` has no course
link. Neither email names the Admin or the other teacher.

## Frontend mapping

`src/features/notifications/`: add both names to `notificationTypes` in `types.ts` with a
`CourseTeacherChangedPayload` type; text in `notification-text.ts`; targets in `notification-target.ts`
(`CourseUnassigned` returns no target); icons in `notification-icons.ts`. Older clients show the existing
fallback for unknown types.
