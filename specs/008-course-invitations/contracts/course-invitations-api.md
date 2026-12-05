# API Contract: Course Invitations

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md) | **Data model**: [../data-model.md](../data-model.md)

This is the hand-off point between the Backend and Frontend agents (AGENTS.md). All bodies are JSON
with camelCase names, and every time is an ISO 8601 UTC string. A 400 is a validation ProblemDetails.
409 and 429 use ProblemDetails with the fixed `detail` texts listed under [Error texts](#error-texts).

## Student search

### `GET /api/students?search&page&pageSize`

**Policy**: `TeacherOrAdmin`

| Query | Type | Default | Rules |
|-------|------|---------|-------|
| `search` | string | — | Required; 3–256 characters after trimming. Matches a display name containing the text, ignoring case, or an email equal to it |
| `page` | int | 1 | At least 1 |
| `pageSize` | int | 20 | 1–50 |

**200 OK**:

```json
{
  "items": [{ "id": "guid", "displayName": "Ana Popescu", "avatarUrl": null }],
  "totalCount": 1, "pageNumber": 1, "pageSize": 20, "totalPages": 1
}
```

Only active users in the Student role. Emails are never returned. **Errors**: 400 (search too short or
long, paging), 401, 403.

## Owner endpoints

**Policy**: `AuthenticatedUser`. The handler requires the Teacher role and that the caller owns the
course. Admins get 403 (FR-001).

### `POST /api/courses/{id:guid}/invitations`

**Request**: `{ "studentIds": ["guid"], "emails": ["a@example.com"] }`. Both are optional. The total
must be 1–50.

**200 OK**: one row per input, in input order.

```json
{
  "results": [
    { "studentId": "guid", "email": null, "outcome": "invited",
      "invitationId": "guid", "link": "/catalog/{courseId}?invitation={token}" },
    { "studentId": null, "email": "x@", "outcome": "invalidEmail", "invitationId": null, "link": null }
  ],
  "invited": 1,
  "skipped": 1,
  "remainingToday": 199
}
```

`outcome` is one of `invited`, `alreadyEnrolled`, `alreadyInvited`, `declined`, `invalidEmail` or
`notAStudent`. The `link` appears only on `invited` rows, and only in this response. The server keeps
just the hash.

| Status | When |
|--------|------|
| 400 | No recipients, more than 50, an empty GUID |
| 403 | Not the course's teacher (including Admins) |
| 404 | Unknown course |
| 409 | `Course is not published.`; `Course has already started.`; `Invitations changed while sending. Try again.` |
| 429 | `Daily invitation limit reached for this course.`, with the extension `remainingToday` |

### `GET /api/courses/{id:guid}/invitations?status&page&pageSize`

`status` is optional: `Pending`, `Accepted`, `Declined`, `Revoked` or `Expired`. Filtering matches the
**shown** status (data-model.md Validity). `page` and `pageSize` are 1–100, default 20.

**200 OK**:

```json
{
  "items": [{
    "invitationId": "guid", "recipientKind": "email", "studentDisplayName": null,
    "email": "a@example.com", "status": "Pending", "createdAt": "…", "respondedAt": null,
    "invitedByDisplayName": "Ion Teacher"
  }],
  "totalCount": 1, "pageNumber": 1, "pageSize": 20, "totalPages": 1
}
```

Newest first. Errors: 400, 403, 404.

### `POST /api/courses/{id:guid}/invitations/{invitationId:guid}/revoke`

**204**. Errors: 403, 404 (unknown course, or the invitation isn't in this course), 409
`Invitation is not pending.`

## Student endpoints

**Policy**: `AuthenticatedUser`. The handler requires the Student role.

### `GET /api/me/invitations`

**200 OK**:
`{ "items": [{ "invitationId", "courseId", "courseTitle", "teacherDisplayName", "sentAt" }] }`.

It lists only usable invitations matched by the caller's ID or email, newest first, at most 50. A
non-Student gets an empty list (the spec lists no failures).

### `POST /api/me/invitations/{invitationId:guid}/decline`

**204**. Errors: 403 (not a Student), 404 (not the caller's invitation), 409
`Invitation is not pending.`, or `This invitation is no longer valid.` when it's stored as Pending but
not usable.

## Anonymous endpoint

### `GET /api/invitations/{token}`

`AllowAnonymous`, rate limited to 30 per minute per IP (429 with `Retry-After`).

**200 OK**:
`{ "courseId": "guid", "courseTitle": "…", "teacherDisplayName": "…", "isUsable": true, "kind": "email" }`.

**404** for an unknown or malformed token. The response never names the recipient.

## Changed endpoint (002)

### `POST /api/courses/{id:guid}/enrollments`

**Body** (new, optional): `{ "invitationToken": "…" }`. An empty body works as before.

Behavior (research R3):
- A usable invitation for the caller, by token or matched automatically, is accepted in the same save.
  The enrollment also skips and clears a removal block.
- Without a token and with no matching invitation, the 002 rules apply unchanged.

**201** with the existing enrollment body.

New failures, on top of the 002 ones:

| Status | `detail` | When |
|--------|----------|------|
| 403 | `This invitation is for another email address.` | The token's invitation targets another student or email |
| 409 | `This invitation is no longer valid.` | Unknown token, another course's token, or not usable (Accepted, Declined, Revoked, Expired, course started or not Published) |

The existing 409 texts stay the same: already enrolled, not published, removed by staff.

## Error texts

The frontend maps each `detail` to a translation key in `lib/problem-messages.ts`, in a new
`invitations` group (research R16).

| `detail` | Key |
|----------|-----|
| `Course is not published.` | `invitations.errors.notPublished` |
| `Course has already started.` | `invitations.errors.started` |
| `Invitations changed while sending. Try again.` | `invitations.errors.concurrentChange` |
| `Daily invitation limit reached for this course.` | `invitations.errors.dailyLimit` (uses `remainingToday`) |
| `Invitation is not pending.` | `invitations.errors.notPending` |
| `This invitation is no longer valid.` | `invitations.errors.notValid` |
| `This invitation is for another email address.` | `invitations.errors.otherEmail` |

Status fallbacks follow 007's table. A 403 from an owner endpoint uses `invitations.errors.notOwner`
("Only the course's teacher can manage invitations").

## Frontend routes

| Route | Who | Notes |
|-------|-----|-------|
| `/courses/:id?tab=invitations` | Course teacher | New tab in the 007 management view; hidden for everyone else |
| `/invitations` | Students | "My invitations" |
| `/catalog/:id?invitation={token}` | Anyone | Banner from the preview; Enroll sends the token; Log in and Register keep the full URL as `returnTo` |
