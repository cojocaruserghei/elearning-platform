# Data Model: Real-Time Notifications (022)

No schema change and no migration. Every server-side entity already exists (011); this feature adds
messages pushed to the browser and a little state kept in the browser.

## Existing (unchanged)

### Notification (Domain, 011)

| Field | Use in 022 |
|-------|------------|
| `Id` | Identifies the pushed item; the client uses it to announce each notification once. |
| `UserId` | The only recipient: pushes go to `Clients.User(UserId)` (FR-015). |
| `Type` | Chooses the toast icon and text, and whether Join is offered (`SessionStarted`). |
| `PayloadJson` | Sent as the `payload` object, as in the list API. A change while unread (combining, 011 FR-008) is pushed as `NotificationUpdated`. |
| `CreatedAt` | Catch-up after a reconnect announces only items under 60 seconds old (R12). |
| `ReadAt` | Read items are never announced; read changes send `NotificationsRead`. |

`SessionStartedPayload` (017) already carries `CourseId`, `CourseTitle`, `SessionId`, `SessionTitle` and
`ClassroomId`, everything Join needs.

### Live-now list (018, `GET /api/me/live-now`)

Used as is to decide whether a "session started" list entry offers Join: the entry's `payload.sessionId` is in
`live[].sessionId` (R11). The list holds only sessions the caller teaches or is actively enrolled in.

## New: pushed messages (server to client)

Defined in [contracts/notifications-hub.md](contracts/notifications-hub.md).

| Message | Sent when | Body |
|---------|-----------|------|
| `NotificationReceived` | A `Notification` was added and the save committed | `NotificationMessage` |
| `NotificationUpdated` | An unread notification's payload was replaced (combined) and the save committed | `NotificationMessage` |
| `NotificationsRead` | One or all of the user's notifications were marked read | none |

`NotificationMessage` has the same shape as one item of `GET /api/me/notifications` (`NotificationResponse`):
`id`, `type`, `payload` (object), `createdAt`, `readAt`.

## New: browser state (frontend only, never sent to the server)

### Notification toast (in memory, per tab)

| Field | Rule |
|-------|------|
| `notification` | The `NotificationMessage` it announces. |
| `remainingMs` | Starts at 5000; counts down only while the toast is neither hovered nor focused; back to 5000 when hover or focus ends (FR-007). |
| order | Newest first; at most 3; a fourth removes the oldest (FR-009). |

Closed by: timeout, its close button (stays unread), clicking it or Join (marks read and navigates).

### Announced ids (in memory, per tab)

The notification ids this tab has toasted, so a push and a catch-up never toast twice. Keep the last 100.

### Sound setting (`localStorage`, per browser)

Key `edu-notification-sound`, value `on` or `off`; missing means `on` (FR-011). Other tabs follow it through the
`storage` event.

### Sound record (`localStorage`, per browser, read and written under the Web Lock `edu-notification-sound`)

`{ lastPlayedAt: number, recentIds: string[] }`. A sound plays only if the id is not in `recentIds` (last 50
kept) and `now - lastPlayedAt >= 2000` (FR-010, R8).

### Classroom presence (`localStorage`, per browser)

Key `edu-classroom-open`, a timestamp written every 5 seconds while a classroom or the watch page is joined and
removed on leaving. A classroom is open while the stamp is under 12 seconds old (FR-012, R9).
