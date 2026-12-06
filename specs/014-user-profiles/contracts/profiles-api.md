# Contract: Profiles API

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md)

FastEndpoints classes in `src/EducationPlatform.Api/Endpoints/Profiles/`, DTOs in `DTO/`. JSON is
camelCase; enums are strings in their C# spelling. Validation failures are 400 `ValidationProblem` with
field errors, as in 005. Other errors use `ProblemDetails` with `extensions.error` set to the `Error` value.
Every endpoint uses the `AuthenticatedUser` policy; the access rules are in the handlers.

## `GET /api/me/profile`

The caller's own full profile (US1 AC1).

```json
{
  "id": "0b6e…",
  "displayName": "Ana Popescu",
  "email": "ana@example.com",
  "avatarUrl": "https://storage…/users/0b6e…/avatars/01J…webp?X-Amz-…",
  "avatarStatus": "Clean",
  "bio": "Chemistry student.",
  "preferredLanguage": "ro",
  "createdAt": "2026-11-30T20:52:28Z",
  "roles": ["Student"],
  "isActive": true
}
```

- `avatarUrl`: null when there is no avatar; valid for 60 minutes (research R5).
- `avatarStatus`: null (never uploaded), `Pending`, `Clean` or `Rejected` (research R3). `Pending` with a
  non-null `avatarUrl` means the old avatar is shown while the new one is scanned.
- `bio` and `preferredLanguage` may be null.

| Error | Status |
|-------|--------|
| `NotFound` (account deleted between sign-in and the call) | 404 |

## `PUT /api/me/profile`

```json
{ "displayName": "Ana Popescu", "bio": "Chemistry student.", "preferredLanguage": "ro" }
```

- `displayName`: required, 1–256 characters after trimming.
- `bio`: optional, ≤ 500 characters after trimming; empty or whitespace → null.
- `preferredLanguage`: null, `en`, `ro` or `ru`.

204 on success (US1 AC2).

| Error | Status |
|-------|--------|
| validation | 400 with field errors `displayName`, `bio`, `preferredLanguage` |
| `NotFound` | 404 |

## `PUT /api/me/avatar`

`multipart/form-data` with one part `file`. Bodies over 2 MB + 64 KB get 413 before the form is read.

202 on success:

```json
{ "avatarStatus": "Pending" }
```

| Error | Status | `extensions.error` |
|-------|--------|--------------------|
| no file or empty file | 400 | `EmptyFile` |
| file > 2 MB | 400 | `TooLarge` |
| extension not jpg, jpeg, png or webp | 400 | `TypeNotAllowed` |
| first bytes don't match the extension | 400 | `ContentMismatch` |
| body over the request limit | 413 | `PayloadTooLarge` |
| `NotFound` | 404 | |

Infected or unreadable images are not refused here; the job sets `avatarStatus` to `Rejected` (research
R3), and the client learns it from `GET /api/me/profile`.

## `DELETE /api/me/avatar`

204, also when there is no avatar (research R14). The current and any pending file are deleted in the
background.

| Error | Status |
|-------|--------|
| `NotFound` | 404 |

## `POST /api/me/password`

```json
{ "currentPassword": "…", "newPassword": "…" }
```

Rate limited by the `IdentityRateLimiting` policy (429 above 10 per minute per client).

204 on success. The response sets a new HttpOnly refresh-token cookie (same cookie as `POST /api/identity/login`);
every other refresh token of the user is revoked (research R7). The current access token stays valid until
it expires.

| Error | Status |
|-------|--------|
| validation (new password per 005 FR-002, new = current) | 400 with field errors `newPassword` |
| `WrongPassword` | 400 with field error `currentPassword` |
| `Rejected` (an Identity password validator refused it) | 400 with field errors `newPassword` |
| `NotFound` | 404 |
| rate limit | 429 |

The request body and the passwords are never logged.

## `GET /api/users/{id:guid}/profile`

Who gets what (research R6):

| Caller | Response |
|--------|----------|
| self, Admin (also Admin + Teacher) | full profile, the shape of `GET /api/me/profile` without `avatarStatus` |
| Teacher linked to the user through an enrollment in one of their courses | limited profile |
| anyone else | 404 |

Limited profile:

```json
{
  "id": "0b6e…",
  "displayName": "Ana Popescu",
  "avatarUrl": "https://storage…",
  "bio": "Chemistry student.",
  "view": "Limited"
}
```

Full profiles carry `"view": "Full"`, so the client picks the layout without guessing from missing fields.
The limited response type has no email, language, registration date, roles or status properties
(SC-001).

| Error | Status |
|-------|--------|
| `NotFound` (missing user, or the caller may not see it) | 404 |

## `GET /api/users/{id:guid}/enrollments?page&pageSize` (002, one additive field)

Reused as the profile's enrollment list. Same access rule as above (Admin any, linked teacher, else 404).
Rows (`MyEnrollmentResponse`): enrollment ID, course ID, title, description, course status, enrollment
status, `enrolledAt`, `withdrawnAt`. 014 adds `isBlocked`: a staff removal is a `Withdrawn` enrollment
with `isBlocked: true`, and `withdrawnAt` is its removal date (002 FR-006b). No email. See
[users-api.md](./users-api.md).
