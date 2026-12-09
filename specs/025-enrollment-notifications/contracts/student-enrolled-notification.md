# Contract: "student enrolled" notification (025)

The hand-off between Backend and Frontend. It extends the existing notification contracts of 011
(`notifications-api.md`) and 022 (live delivery); no endpoint changes.

## Type

`"StudentEnrolled"` in every place a notification type appears: the notification list, the live message on
the notifications hub, and the unread count (counted like any other type).

## Payload

```json
{
  "courseId": "8b0c5f7e-3d1a-4c2e-9f61-2b7d9a0e4c11",
  "courseTitle": "Algebra 101",
  "count": 3,
  "latestStudentName": "Ana Popescu",
  "latestViaInvitation": false
}
```

Field rules: [data-model.md](../data-model.md#studentenrolledpayload-new-application). A client that does not
know the type shows the existing fallback text.

## Live delivery

- A new notification arrives as `NotificationReceived` (022 FR-001).
- A combined update arrives as `NotificationUpdated` for the same notification ID; the client already refreshes
  the count and the list on it, so the list keeps one entry.

## Display (Frontend)

| Case | English text |
|------|--------------|
| `count == 1`, `latestViaInvitation == false` | "{{student}} enrolled in {{course}}" |
| `count == 1`, `latestViaInvitation == true` | "{{student}} accepted your invitation to {{course}}" |
| `count > 1` | "{{student}} and {{others}} other students enrolled in {{course}}" (others = count − 1, plural forms in ro and ru); invitations are not mentioned |

An empty `latestStudentName` is shown as "A student" (translated).

- **Target**: `/courses/{courseId}?tab=students`.
- **Icon**: a "user added" icon.

## Email (Backend)

Template `StudentEnrolled` in en, ro and ru, sent once per notification when its 5-minute window closes, only if
the teacher is active and has email notifications on. Same three wordings as above, a link to
`{appUrl}/courses/{courseId}?tab=students`, and the unsubscribe link added by `QueueEmail` (011 FR-006).
