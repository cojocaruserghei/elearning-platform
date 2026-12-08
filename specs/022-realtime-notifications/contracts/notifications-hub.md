# Contract: Notifications Hub (022)

Backend owns this contract (AGENTS.md). The frontend mirrors it in
`src/features/notifications/realtime/notifications-hub.ts`.

## Connection

| Item | Value |
|------|-------|
| URL | `{apiBaseUrl}/hubs/notifications` |
| Auth | Bearer access token; browsers pass it as the `access_token` query parameter, which the existing middleware in `Program.cs` turns into the `Authorization` header (widened from `/hubs/classrooms` to also cover `/hubs/notifications`). |
| Policy | `[Authorize(Roles = "Admin,Teacher,Student")]`, as `ClassroomHub`. An unauthenticated negotiate gets 401. |
| User id | SignalR's default user id (the `NameIdentifier` claim), the same id as `Notification.UserId`. |
| Transports | WebSockets, falling back to long polling (as the classroom). |
| Scale-out | The existing Redis backplane; `Clients.User` reaches the user on every API instance. |

The hub has **no client-to-server methods**. A client cannot subscribe to another user: the server chooses the
recipient from the notification itself.

## Server to client

### `NotificationReceived(notification)`

Sent to `Clients.User(notification.UserId)` once the save that added the notification has committed
(research R2).

```json
{
  "id": "6f1c...",
  "type": "SessionStarted",
  "payload": {
    "courseId": "72f5...",
    "courseTitle": "Recordings QA 013",
    "sessionId": "a1b2...",
    "sessionTitle": "Week 5",
    "classroomId": "c3d4..."
  },
  "createdAt": "2026-12-08T10:00:00+00:00",
  "readAt": null
}
```

The body is exactly one `NotificationResponse`, as returned in `GET /api/me/notifications` (011
contracts/notifications-api.md): `type` is the enum name, and `payload` is the stored JSON object. Unknown types
must be tolerated by the client.

### `NotificationUpdated(notification)`

Same body. Sent when an unread notification's payload was replaced by combining (011 FR-008), after the save
commits. The client treats it like a new arrival (refresh and announce once more; research R12).

### `NotificationsRead()`

No body. Sent to the user after `POST /api/me/notifications/{id}/read` or `POST /api/me/notifications/read-all`
succeeds. The client refreshes its unread count and lists.

## Delivery guarantees

- **At most once, best effort.** A message lost while a connection is down is not replayed. On reconnect the
  client refetches the count and lists, which is the source of truth (FR-004, research R5).
- **No message for a rolled-back or failed save.**
- **Failure handling.** A send failure is logged as a warning with notification ids only (never the payload,
  token or e-mail address) and does not fail the request that created the notification.
- **Unchanged.** Email delivery, preferences and all existing endpoints and payloads stay as they are (FR-018).

## Server components

| Component | Layer | Role |
|-----------|-------|------|
| `INotificationRealtime` | Application/Notifications/Interfaces | `NotificationsCreatedAsync(IReadOnlyCollection<RealtimeNotification>)`, `NotificationsUpdatedAsync(...)`, `ReadStateChangedAsync(Guid userId)`. `RealtimeNotification` (Application/Notifications/DTO) pairs the recipient's `UserId` with the `NotificationItem`, which has no recipient of its own. |
| `NotificationPushInterceptor` | Infrastructure/Notifications | Collects added or combined notifications in `SavingChanges`, calls `INotificationRealtime` after commit, drops them on failure or rollback |
| `NotificationsHub` | Api/Hubs | The empty, authorized hub |
| `SignalRNotificationRealtime` | Api/Services | `IHubContext<NotificationsHub>`; maps `NotificationItem` to `NotificationResponse` and sends to `Clients.User` |
| `MarkNotificationReadCommandHandler`, `MarkAllNotificationsReadCommandHandler` | Application (modified) | Call `ReadStateChangedAsync` after a successful save |
