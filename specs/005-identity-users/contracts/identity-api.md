# Contract: Identity & Users API (005, changed 2026-12-05)

The Backend agent changed this contract first (T033–T044). The Frontend agent now updates
`features/auth/types.ts`, `features/auth/token-storage.ts`, `features/auth/api/auth-api.ts` and
`lib/api-client.ts` to match (see **Frontend changes** below).

All error bodies are ProblemDetails (`application/problem+json`): `{ title, status, detail }`, or
`{ title, status, errors: { field: [message] } }` for 400.

## Session endpoints (anonymous)

| Operation | Route | Request | Success | Failures |
|-----------|-------|---------|---------|----------|
| Register | `POST /api/identity/register` | `{ email, password, displayName? }` | 200 `TokenResponse` + refresh cookie | 400 (validation; `errors.email` when the email is taken), 429 |
| Log in | `POST /api/identity/login` | `{ email, password }` | 200 `TokenResponse` + refresh cookie | 400 (empty fields), 401 "Invalid email or password." for every failure, 429 |
| Refresh | `POST /api/identity/refresh` | no body; the refresh cookie | 200 `TokenResponse` + **new** refresh cookie | 401 "Session expired." (cookie cleared), 429 |
| Log out | `POST /api/identity/logout` | no body; the refresh cookie | 204, cookie cleared | none |

`TokenResponse`:

```json
{ "tokenType": "Bearer", "accessToken": "…", "expiresIn": 900 }
```

There is **no `refreshToken` in any response body** (FR-006b).

**Refresh cookie**: `ep_refresh_token`, `HttpOnly; Secure; SameSite=Strict; Path=/api/identity`,
expires after 7 days. Each refresh revokes the cookie's token and sets a new one (rotation); an old
token is refused with 401. Logout revokes it on the server.

**Rate limit** (FR-003a): login, register and refresh each allow 10 requests per minute per client IP.
The 11th gets 429 with a `Retry-After` header (seconds).

**CORS**: the `Frontend` policy already allows credentials for the configured origins
(`Cors:AllowedOrigins`). The browser only sends and stores the cookie when the request uses
`credentials: 'include'`, and only when the SPA and the API are the same *site* (for example
`localhost:5173` and `localhost:5253`, or `app.example.com` and `api.example.com`), because the cookie is
`SameSite=Strict`.

## Removed

- `GET /api/identity/me` (the frontend used `/api/users/me` only).
- `POST /api/users/{id}/roles` → now `PUT` (see below).
- `refreshToken` in the login and refresh response bodies, and the `{ refreshToken }` refresh body.

## User endpoints

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Current user | `GET /api/users/me` | `AuthenticatedUser` | 200 `{ id, email, userName, displayName, emailConfirmed, roles }` (unchanged) | 401, 404 |
| List users | `GET /api/users?search&role&status&page&pageSize` | `AdminOnly` | 200 `{ items: UserResponse[], page, pageSize, totalCount, totalPages }` | 400, 401, 403 |
| Get user | `GET /api/users/{id}` | `AdminOnly` | 200 `UserResponse` | 401, 403, 404 |
| Set roles | `PUT /api/users/{id}/roles` `{ roles: string[] }` | `AdminOnly` | 200 `UserResponse` | 400, 401, 403, 404, 409 |
| Set status | `PUT /api/users/{id}/status` `{ isActive }` | `AdminOnly` | 200 `UserResponse` | 400, 401, 403, 404, 409 |
| Unlock | `POST /api/users/{id}/unlock` | `AdminOnly` | 204 | 401, 403, 404 |

`UserResponse`: `{ id, email, userName, displayName, emailConfirmed, isActive, lockoutEnd, roles }`.
`roles` are the stored names (`Admin`, `Teacher`, `Student`), whatever case was sent.

List filters: `search` matches part of the email or display name, ignoring case. `role` is one of the
three roles. `status` is `active` or `inactive`. `page` ≥ 1, `pageSize` 1–100 (default 1 and 20);
other values are 400 (they used to be clamped).

Rule failures (FR-008, FR-009), now ProblemDetails instead of 400:

| Case | Status | Title |
|------|--------|-------|
| Admin changes their own roles | 403 | "You can't change your own roles." |
| Admin deactivates themselves | 403 | "You can't deactivate your own account." |
| Change would leave no active admin | 409 | "Last active administrator." |
| Two admins changed the same user at once | 409 | "User was changed by another request." |
| Unknown role name | 400 | `errors.roles` |

## Frontend changes (Frontend agent)

1. `features/auth/types.ts`: remove `refreshToken` from `TokenResponse`; remove `RefreshTokenRequest`;
   add `RegisterRequest { email, password, displayName? }`.
2. `features/auth/token-storage.ts`: keep the access token in memory only (a module variable); drop
   both `localStorage` keys, and remove any old values once on startup.
3. `features/auth/api/auth-api.ts`: `refresh()` and a new `logout()` take no body; add `register()`.
4. `lib/api-client.ts`: send `credentials: 'include'` on `/api/identity/*` calls (login, register,
   refresh, logout). Try a refresh when the in-memory token is missing (for example after a page
   reload), not only when a stored refresh token exists. Treat 401 from refresh as "logged out".
5. `useLogout`: call `POST /api/identity/logout` before clearing the cache.
6. `ProtectedRoute`: "has a token" now means "has an in-memory token, or a refresh succeeded".

Until these land, the current frontend still logs in and works, but it gets no refresh token, so the
user must log in again after 15 minutes or a page reload.
