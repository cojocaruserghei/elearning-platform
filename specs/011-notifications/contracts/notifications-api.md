# Contract: Notifications API

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md) | **Data model**: [../data-model.md](../data-model.md)

This is the hand-off point between Backend and Frontend (AGENTS.md). Backend owns every shape below.
JSON is camelCase. Times are ISO 8601 UTC. Errors are RFC 7807 problem details, as elsewhere in the API.

The spec's API Surface writes the list query as `?page&pageSize`. The API uses `pageNumber` and
`pageSize`, like the other paged endpoints (002 roster, 005 users).

## `GET /api/me/notifications`

**Policy**: `AuthenticatedUser`. Only the caller's notifications.

**Query**: `pageNumber` (≥ 1, default 1), `pageSize` (1–50, default 20).

**200**:

```json
{
  "items": [
    {
      "id": "0193…",
      "type": "SessionRescheduled",
      "payload": {
        "courseId": "…", "courseTitle": "Algebra I",
        "sessionId": "…", "sessionTitle": "Linear equations",
        "startsAt": "2026-12-06T15:00:00Z", "endsAt": "2026-12-06T16:00:00Z",
        "previousStartsAt": "2026-12-05T15:00:00Z", "previousEndsAt": "2026-12-05T16:00:00Z",
        "reason": "Teacher is ill"
      },
      "createdAt": "2026-12-05T09:12:00Z",
      "readAt": null
    }
  ],
  "totalCount": 37,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 2
}
```

- `type` is the `NotificationType` name (data-model.md). The frontend must show a generic text for a
  type it doesn't know yet, never fail.
- `payload` is the stored JSON object as it is (data-model.md "Payloads").
- Order: newest first (`createdAt` descending, then `id` descending).

**400**: `pageNumber` or `pageSize` out of range.

## `GET /api/me/notifications/unread-count`

**Policy**: `AuthenticatedUser`.

**200**: `{ "count": 3 }`. The count is exact; the client shows "99+" above 99.

## `POST /api/me/notifications/{id}/read`

**Policy**: `AuthenticatedUser`.

**204**: marked read, or it was already read.

**404**: no notification with this ID **for the caller**. Another user's notification is also 404
(research R11).

## `POST /api/me/notifications/read-all`

**Policy**: `AuthenticatedUser`.

**204**: every unread notification of the caller is now read (possibly none).

## `GET /api/me/notification-preferences`

**Policy**: `AuthenticatedUser`.

**200**: `{ "emailNotificationsEnabled": true, "updatedAt": null }`. `updatedAt` is null when the user
has never changed it.

## `PUT /api/me/notification-preferences`

**Policy**: `AuthenticatedUser`.

**Request**: `{ "emailNotificationsEnabled": false }`. The field is required.

**204**: saved.

**400**: the field is missing or not a boolean.

## `POST /api/notifications/unsubscribe?token=…`

**Policy**: anonymous. **Rate limit**: 10 requests per minute per client IP (policy
`unsubscribe`; research R10).

**Request**: the token in the query string. The body is empty, or the form body
`List-Unsubscribe=One-Click` that mail clients send (RFC 8058). Both are accepted.

**204**: the token verified. Email notifications are now off for the token's user, `updatedAt` is set.
Also 204 when they were already off, or the user no longer exists.

**400**: any token that doesn't verify (malformed, tampered, signed with an unknown key). The problem
detail is always the same: title "Invalid unsubscribe link". Nothing changes.

**429**: rate limit reached.

The endpoint never says whether a user exists, and never logs the token.

## Frontend routes using this API

| Route | Auth | Uses |
|-------|------|------|
| Header bell (every authenticated page) | yes | unread count (polled), list page 1 with `pageSize=20` on open, mark read, read all |
| `/notifications` | yes | list (paged), mark read, read all |
| `/settings` (Notifications section) | yes | get and put preferences |
| `/unsubscribe?token=…` | no | unsubscribe (on button click, research R10) |

Target routes for a clicked notification are in research R5.
