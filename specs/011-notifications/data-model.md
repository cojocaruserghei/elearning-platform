# Data Model: Notifications

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

## Notification (new, Domain: `Domain/Entities/Notification.cs`)

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Primary key; `Guid.CreateVersion7` |
| `UserId` | `Guid` | Required; the recipient; foreign key to `AspNetUsers`, cascade delete (research R13) |
| `Type` | `NotificationType` | Required; stored as `int` |
| `PayloadJson` | `string` (`jsonb`) | Required; a JSON object; at most 8,000 characters (research R4) |
| `CombineKey` | `string?` | At most 100 characters; set only for combinable types (research R7) |
| `DedupKey` | `string?` | At most 100 characters; unique when set, for example `digest:{userId}:2026-12-05` (research R6) |
| `CreatedAt` | `DateTimeOffset` | Required |
| `ReadAt` | `DateTimeOffset?` | Set once by `MarkRead` |

**Factory**: `Create(userId, type, payloadJson, createdAt, combineKey = null, dedupKey = null)`. It throws
`ArgumentException` on an empty user ID, an undefined type, a blank or oversized payload, or an
oversized key.

**Methods**:
- `MarkRead(now)`: sets `ReadAt` if it is null; does nothing on a read notification (idempotent).
- `ReplacePayload(payloadJson)`: used by the publisher when combining (research R7); refused on a read
  notification.

Payload shapes are Application records (see below), not part of the entity.

### Indexes (`Notifications`, migration `AddNotifications`)

| Index | Columns | Purpose |
|-------|---------|---------|
| `IX_Notifications_UserId_ReadAt_CreatedAt` | `UserId, ReadAt, CreatedAt` | Unread count, list, mark all read (spec Data & Migrations) |
| `IX_Notifications_DedupKey` | `DedupKey`, unique, filter `"DedupKey" IS NOT NULL` | One digest per user per day (FR-003) |
| `IX_Notifications_UserId_Type_CombineKey` | `UserId, Type, CombineKey`, filter `"CombineKey" IS NOT NULL AND "ReadAt" IS NULL` | Find the open combinable notification (FR-008) |
| `IX_Notifications_CreatedAt` | `CreatedAt` | Cleanup after 180 days (FR-009) |

## NotificationType (new, `Domain/Enums/NotificationType.cs`)

| Value | Name | Raised by | Recipients | Email (optional) |
|-------|------|-----------|------------|------------------|
| 1 | `DailyDigest` | 011 digest job | Teachers and Active students with sessions today | Yes, built in 011 |
| 2 | `SessionScheduled` | 003 create | Active students of the course | Yes, built in 011 |
| 3 | `SessionRescheduled` | 003 reschedule | Active students of the course | Yes, built in 011 |
| 4 | `SessionCancelled` | 003 cancel | Active students of the course | Yes, built in 011 |
| 5 | `MaterialAdded` | 012 (later) | Active students; combined per course within 5 minutes | Yes, built in 012 |
| 6 | `FaqUpdated` | 012 (later) | Active students | Yes, built in 012 |
| 7 | `MaterialRejected` | 012 (later) | The uploading teacher | Yes, built in 012 |
| 8 | `RecordingAvailable` | 013 (later) | Active students and the course teacher | Yes, built in 013 |
| 9 | `InvitationReceived` | 008 (later) | The invited registered student | No: 008 sends its own, not optional |

The numbers are stored; never renumber.

## NotificationPreferences (new, Domain: `Domain/Entities/NotificationPreferences.cs`)

| Field | Type | Rules |
|-------|------|-------|
| `UserId` | `Guid` | Primary key; foreign key to `AspNetUsers`, cascade delete |
| `EmailNotificationsEnabled` | `bool` | Required |
| `UpdatedAt` | `DateTimeOffset` | Required; when the choice was last made (privacy checklist CHK002) |

**Factory**: `Create(userId, emailNotificationsEnabled, now)`.

**Method**: `SetEmailNotifications(enabled, now)`: sets the value and `UpdatedAt`, even when the value
doesn't change (the user confirmed it again).

No row means `EmailNotificationsEnabled = true` (spec "Existing data"). Rows are created on the first
change, from Settings or an unsubscribe link (research R8).

## Payloads (Application: `Notifications/Payloads/`)

All are records serialized camelCase. Times are UTC `DateTimeOffset`. Free text is cut to the length
shown before it's stored (research R4).

| Record | Types | Members |
|--------|-------|---------|
| `SessionChangedPayload` | `SessionScheduled`, `SessionRescheduled`, `SessionCancelled` | `courseId`, `courseTitle`, `sessionId`, `sessionTitle`, `startsAt`, `endsAt`, `previousStartsAt?`, `previousEndsAt?` (reschedule only), `description?` (create, 280), `reason?` (reschedule and cancel, 500) |
| `DailyDigestPayload` | `DailyDigest` | `date` (`yyyy-MM-dd`), `teaching[]`, `attending[]`, each item `{ courseId, courseTitle, sessionId, sessionTitle, startsAt, endsAt }` |
| `MaterialAddedPayload` | `MaterialAdded` | `courseId`, `courseTitle`, `count`, `latestTitle` (200) |
| `CourseContentPayload` | `FaqUpdated`, `MaterialRejected` | `courseId`, `courseTitle`, `itemTitle` (200) |
| `RecordingAvailablePayload` | `RecordingAvailable` | `courseId`, `courseTitle`, `sessionId`, `sessionTitle` |
| `InvitationReceivedPayload` | `InvitationReceived` | `invitationId`, `courseId`, `courseTitle`, `invitedByName` (256) |

011 defines all six records so the frontend contract is complete; 008, 012 and 013 fill them.

## Recipient (Application: `Notifications/Recipient.cs`, from `IRecipientDirectory`)

`Recipient(Guid UserId, string Email, string DisplayName, string? PreferredLanguage, bool
EmailNotificationsEnabled)`. Returned only for users that exist and are active (research R3).

## Digest window (research R6)

For a run at time `now`:
- `D = now.UtcDateTime.Date`
- `from = D + 07:00 UTC` (inclusive), `to = D + 1 day` (exclusive)
- Sessions with `from <= StartsAt < to`, status Scheduled or Live, course not Archived
- `DedupKey = $"digest:{userId}:{D:yyyy-MM-dd}"`

## Combining rule (FR-008, research R7)

For a request with a `CombineKey`, per recipient:
- Find an unread notification with the same `UserId`, `Type` and `CombineKey`, and `CreatedAt >= now - 5
  minutes`.
- If found: add the new count to the payload's `count`, set `latestTitle`, keep `CreatedAt`.
- Otherwise: add a new notification with `count` = the request's count.

So a window starts at the first notification and lasts 5 minutes; an upload at minute 6 starts a new
notification. A notification the user has read is never changed.

## 009 change: `OutgoingEmail.UnsubscribePageUrl` (research R10)

| Field | Type | Rules |
|-------|------|-------|
| `UnsubscribePageUrl` | `string?` | At most 2048 characters; absolute URL; set only with `UnsubscribeUrl` |

Migration `AddUnsubscribePageUrl` adds the nullable column. The footer link uses it, falling back to
`UnsubscribeUrl`; the `List-Unsubscribe` header keeps using `UnsubscribeUrl`.

## Retention

- Notifications: deleted when `CreatedAt` is more than 180 days old (FR-009), by `notifications.cleanup`.
- Preferences: kept while the account exists; deleted with it (cascade).
