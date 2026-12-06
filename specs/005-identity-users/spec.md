# Feature Specification: Identity & Users

**Feature Branch**: historical; built across several early branches and merged into `main`

**Created**: 2026-12-04

**Status**: migrated; gaps fixed on the backend 2026-12-05 (frontend side open, see [contracts/identity-api.md](./contracts/identity-api.md))

**Input**: Reverse-engineered from existing code. Sources:
- `src/EducationPlatform.Api/Program.cs` (login and refresh routes, authorization policies, seeding)
- `src/EducationPlatform.Api/Endpoints/{Identity,Users}/`
- `src/EducationPlatform.Api/Services/CurrentUser.cs`
- `src/EducationPlatform.Infrastructure/Identity/`
- `src/EducationPlatform.Infrastructure/DependencyInjection.cs` (Identity, bearer token and password options)
- `frontend/education-platform-web/src/{features/auth,pages/LoginPage.tsx,lib/api-client.ts}`

There are **no tests** for this feature, so every behavior below comes from reading the code. None
of it has been checked by running it.

**Used by**: every other feature. `ICurrentUser` and the `AdminOnly`, `TeacherOrAdmin` and
`AuthenticatedUser` policies come from here.
- [001-course-management](../001-course-management/spec.md): `ITeacherValidator` (an active user in the Teacher role).
- [004-live-classrooms](../004-live-classrooms/spec.md): `IUserProfileRepository` (display name) and the `access_token` query-string middleware for the hub.

> This spec describes what the system **does today**. The most serious problems are
> [Known Gaps](#known-gaps) #1 (the system can be left without an active admin) and #3 (logout
> and refresh revoke nothing on the server, so a refresh token stays usable for 7 days).

## Clarifications

### Session 2026-12-04

- Q: When a user is deactivated or logs out, how soon must their tokens stop working? → A: At the next refresh. Logout revokes the refresh token, every refresh rotates it, and access tokens may run out their 15 minutes.
- Q: Where should the browser keep the tokens? → A: The access token in memory only, and the refresh token in an HttpOnly, Secure, SameSite cookie that scripts can't read.
- Q: Must a new user confirm their email before logging in? → A: No. Email confirmation is out of scope until the platform can send email.
- Q: How many login, register and refresh attempts per IP address before a 429? → A: 10 per minute per IP, counted separately for each endpoint, with a `Retry-After` header.
- Q: How does a user who forgot their password get back into their account? → A: Out of scope for now. There's no self-service or admin-driven recovery, and this is a known limitation.
- Q: Does registering log the user in? → A: Yes. Register returns the same result as login (access token, and the refresh cookie once FR-006b is built), so the public catalog flow (006) continues without a second login. *(Flow modeling 2026-12-04.)*
- Q: Where do profile fields (avatar, bio, preferred language, registration date) and the user pages belong? → A: In [014-user-profiles](../014-user-profiles/spec.md), which also takes over Gaps 10 and 11. *(Flow modeling 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Register as a student (Priority: P1)

Anyone can create an account with an email, a password and an optional display name. New accounts
always get the Student role.

**Why this priority**: Without self-registration, students can't use the platform.

**Independent Test**: `POST /api/identity/register` with a new email and a valid password returns
200 with an access token and the refresh cookie, and `GET /api/users/me` with that token shows
`roles: ["Student"]`.

**Acceptance Scenarios**:

1. **Given** a new email and a valid password, **When** someone registers, **Then** the user is created with the Student role in one transaction and logged in: 200 with the same body and cookie as login (FR-001a).
2. **Given** no display name or only whitespace, **When** someone registers, **Then** the display name is the trimmed email.
3. **Given** a password shorter than 12 characters, or without a digit, an uppercase letter or a lowercase letter, or a display name over 256 characters, **When** someone registers, **Then** 400 ProblemDetails with field errors.
4. **Given** an email that is already registered (in any case), **When** someone registers, **Then** 400 with `errors.email` "An account with this email already exists." This reveals that the account exists; registration logs the user in, so it can't be hidden, and the rate limit (FR-003a) slows down guessing.
5. **Given** a successful registration, **Then** `EmailConfirmed` is false, and the user can log in straight away. This is intended: email confirmation is out of scope (see Clarifications).

---

### User Story 2 - Log in (Priority: P1)

A user logs in with email and password and receives an access token (15 minutes) and a refresh
token (7 days).

**Why this priority**: Every other feature needs an authenticated user.

**Independent Test**: `POST /api/identity/login` with a seeded admin's credentials returns 200 with
`tokenType`, `accessToken` and `expiresIn`, and sets the `ep_refresh_token` cookie.

**Acceptance Scenarios**:

1. **Given** an active user and the right password, **When** they log in, **Then** 200 with `{ tokenType: "Bearer", accessToken, expiresIn: 900 }` and the HttpOnly refresh cookie. The refresh token is never in the body (FR-006b).
2. **Given** an unknown email, an inactive user, a wrong password or a locked-out user, **When** they log in, **Then** 401 ProblemDetails "Invalid email or password." in every case. Unknown emails cost one password hash too, so timing doesn't reveal them.
3. **Given** a locked-out user, **When** an admin calls `POST /api/users/{id}/unlock`, **Then** the lockout ends and the failed-login count resets.
4. **Given** 5 wrong passwords in a row, **Then** the account is locked for 15 minutes.
5. **Given** the frontend login page, **When** the API returns 401, **Then** the page shows `auth.invalidCredentials`; for any other error it shows `common.unexpectedError`. A successful login clears the query cache, stores the tokens and navigates to `/`. A user who already has a token is redirected away from the login page.

---

### User Story 3 - Stay signed in (refresh) (Priority: P1)

The client exchanges a refresh token for a new pair of tokens, as long as the user is still active
and their security stamp hasn't changed.

**Why this priority**: The access token lasts only 15 minutes.

**Independent Test**: Log in, call `POST /api/identity/refresh` with the refresh cookie, and receive a
new access token and a new cookie (200). The old cookie value is then refused (401).

**Acceptance Scenarios**:

1. **Given** a valid, unexpired refresh cookie for an active user whose security stamp hasn't changed, **When** it is refreshed, **Then** 200 with a new access token and a new refresh cookie.
2. **Given** a missing, unknown, expired or revoked refresh token, **When** it is refreshed, **Then** 401 ProblemDetails "Session expired." and the cookie is cleared.
3. **Given** a user who was deactivated, or whose roles changed since the token was issued (security stamp updated), **When** they refresh, **Then** 401.
4. **Given** the frontend, **When** a non-identity request returns 401 and a refresh token is stored, **Then** the client refreshes once (shared between concurrent requests) and retries the request. If the refresh returns 400 or 401, the stored tokens are cleared. A network error keeps them.
5. **Given** a refresh, **Then** the old refresh token stops working (rotation). Two requests with the same token at the same time: only one succeeds.

---

### User Story 4 - See who I am (Priority: P1)

A signed-in user reads their own profile and roles. The frontend uses this for role-based routing.

**Why this priority**: The frontend's role guards depend on it.

**Independent Test**: With a valid access token, `GET /api/users/me` returns 200 with the user's ID,
email, display name and roles.

**Acceptance Scenarios**:

1. **Given** an authenticated user, **When** they call `GET /api/users/me`, **Then** 200 with `id`, `email`, `userName`, `displayName`, `emailConfirmed` and `roles`.
2. **Given** a token whose user no longer exists, **Then** 404.
3. `GET /api/identity/me` was removed on 2026-12-05 (it duplicated `/api/users/me`, and nothing used it).
4. **Given** the frontend, **When** a route is wrapped in `ProtectedRoute`, **Then** it only checks that an access token is stored. `RoleProtectedRoute` calls `/api/users/me` and redirects to `/` if no role matches, or to `/login` if the call fails.
5. **Given** the user logs out, **When** the client calls `POST /api/identity/logout` with the cookie, **Then** the refresh token is revoked on the server and the cookie is cleared (204). The frontend doesn't call it yet (see the contract).

---

### User Story 5 - Admin views users (Priority: P2)

An admin lists all users, page by page, and opens one user's details.

**Why this priority**: Admins need to find users before changing roles or status.

**Independent Test**: As an admin, `GET /api/users?search=&role=&status=&page=1&pageSize=20` returns a page ordered by
email. `GET /api/users/{id}` returns the user's details and roles.

**Acceptance Scenarios**:

1. **Given** an admin, **When** they list users, **Then** 200 with `page`, `pageSize`, `totalCount`, `totalPages` and `items` (`UserResponse`: `id`, `email`, `userName`, `displayName`, `emailConfirmed`, `isActive`, `lockoutEnd`, `roles`), ordered by email. `search` matches part of the email or display name, `role` and `status` (`active`/`inactive`) filter. Page must be at least 1 and page size 1–100 (default 20); other values are 400.
2. **Given** an admin, **When** they get a user by ID, **Then** 200 with the same `UserResponse`, including the display name.
3. **Given** a user ID that doesn't exist, **Then** 404.
4. **Given** a Teacher or Student, **Then** 403.

---

### User Story 6 - Admin changes roles and account status (Priority: P2)

An admin replaces a user's roles or activates and deactivates an account. The system protects
itself from losing its last administrator, and existing refresh tokens stop working.

**Why this priority**: This is how teachers and other admins are created; registration only makes
students.

**Independent Test**: As an admin, `PUT /api/users/{id}/roles` with `{"roles":["Teacher"]}`
returns 200. The user's old refresh token is then refused.

**Acceptance Scenarios**:

1. **Given** an admin and a list of existing, unique, non-empty role names, **When** they set another user's roles, **Then** the roles are replaced in a serializable transaction, the security stamp is updated if anything changed, and the response is 200 `UserResponse` with the stored role names.
2. **Given** an admin changing their own roles, **Then** 403 ProblemDetails "You can't change your own roles."
3. **Given** an empty list, blank or duplicate names (compared case-insensitively), or a role that doesn't exist, **Then** 400 ProblemDetails with field errors.
4. **Given** the change removes Admin while no *other active* admin exists, **Then** 409 ProblemDetails "Last active administrator." Inactive admins don't count.
5. **Given** an admin, **When** they set another user's `isActive`, **Then** the flag is saved together with a new security stamp, and the response is 200 `UserResponse`. Setting the value it already has returns 200 and changes nothing.
6. **Given** an admin deactivating themselves, **Then** 403 ProblemDetails "You can't deactivate your own account."
7. **Given** the deactivation would leave no other active admin, **Then** 409 ProblemDetails "Last active administrator." Two admins changing the same user at once: the loser gets 409 "User was changed by another request."
8. **Given** a deactivated user, **Then** login and refresh fail. Their current access token keeps working for up to 15 minutes, which is accepted (see Clarifications).

---

### Edge Cases

- More than 10 login, register or refresh requests in a minute from one IP address get 429 with `Retry-After` (FR-003a). Users behind a shared school network share that limit, and behind a reverse proxy every client shares the proxy's address until forwarded headers are configured.
- Business-rule failures come back as ProblemDetails: 403 for editing yourself, 409 for the last active admin.
- An admin can unlock a locked-out account. There is no password reset, for the user or for an admin; password recovery is **out of scope** for now (clarified 2026-12-04).
- There is no way for a user to change their own display name, email or password.
- Development users get their display name from `Identity:DevelopmentUsers:{n}:DisplayName`, or the email. Existing dev users with an empty name are filled in at startup.
- `DisplayName` is at most 256 characters, in the database and in registration.
- Role names are matched case-insensitively in the request; responses show the stored names (`Teacher`).
- The built-in Identity API endpoints are not registered (`AddSignInManager()` replaces `AddApiEndpoints()`).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Anyone MUST be able to register with an email and password. The account MUST get the Student role, and the email MUST be unique.
- **FR-001a**: A successful registration MUST log the user in, returning the same result as login (FR-004, FR-006b). *(Flow modeling 2026-12-04; done 2026-12-05.)*
- **FR-002**: Passwords MUST be at least 12 characters and contain a digit, an uppercase letter and a lowercase letter.
- **FR-003**: Login MUST refuse unknown, inactive and locked-out users, and wrong passwords, with 401. Five failures in a row MUST lock the account for 15 minutes.
- **FR-003a**: Login, register and refresh MUST each allow at most 10 requests per minute per client IP (fixed window). Extra requests MUST get 429 with a `Retry-After` header. This is in addition to the per-account lockout. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-004**: A successful login MUST return an access token valid for 15 minutes and a refresh token valid for 7 days.
- **FR-005**: Refresh MUST refuse expired or invalid tokens, inactive users, and tokens issued before the user's security stamp changed.
- **FR-006**: Changing a user's roles or active status MUST update their security stamp, so existing refresh tokens stop working.
- **FR-006a**: Logout MUST revoke the user's refresh token on the server, and each refresh MUST revoke the refresh token it used (rotation). Access tokens are not revoked; they expire after 15 minutes. No per-request status check is required. *(Clarified 2026-12-04; done 2026-12-05.)*
- **FR-006b**: The refresh token MUST travel only in an HttpOnly, Secure, SameSite cookie set by login and refresh and cleared by logout. It MUST NOT appear in a response body or in browser storage. The frontend MUST keep the access token in memory only, and get a new one through refresh after a page reload. *(Clarified 2026-12-04; backend done 2026-12-05, frontend open, see Gap 12.)*
- **FR-007**: Only admins MUST be able to list users, view a user, change roles, or change active status.
- **FR-008**: An admin MUST NOT be able to change their own roles or deactivate their own account.
- **FR-009**: The system MUST NOT end up without an *active* administrator, by role removal or by deactivation. Inactive admins don't count.
- **FR-010**: Roles `Admin`, `Teacher` and `Student` MUST exist in every environment. Predefined users from `Identity:DevelopmentUsers` MUST be created **only** in Development.
- **FR-011**: `ICurrentUser` MUST give the user ID (from `NameIdentifier`), roles and authentication state from the current request's claims.
- **FR-012**: A user MUST count as a teacher for course assignment (001) only if they are active and in the Teacher role.

### Key Entities

- **ApplicationUser** (`AspNetUsers`, Infrastructure): ASP.NET `IdentityUser<Guid>` with `IsActive` (default true) and `DisplayName` (required, at most 256 characters). It isn't a domain entity. Other features refer to users only by `Guid`, with restricted foreign keys from Courses and Enrollments.
- **RefreshToken** (`RefreshTokens`, Infrastructure): one issued refresh token, stored as a SHA-256 hash with the user's security stamp, expiry and revocation time.
- **Role** (`AspNetRoles`): `IdentityRole<Guid>`. Three fixed names: Admin, Teacher, Student. A user can have several.

## Roles & Access *(mandatory)*

| Action | Anonymous | Student | Teacher | Admin | Rule |
|--------|-----------|---------|---------|-------|------|
| Register, log in, refresh, log out | ✅ | ✅ | ✅ | ✅ | inactive users can't log in or refresh; 10 per minute per IP |
| `GET /api/users/me` | ❌ 401 | ✅ | ✅ | ✅ | `AuthenticatedUser` |
| List users, get a user | ❌ | ❌ 403 | ❌ 403 | ✅ | `AdminOnly` |
| Change roles, change status, unlock | ❌ | ❌ 403 | ❌ 403 | ✅ | not for themselves; last-active-admin rule |

Policies (defined in `Program.cs`, used by every feature): `AdminOnly` = role Admin; `TeacherOrAdmin`
= role Teacher or Admin; `AuthenticatedUser` = any authenticated user.

## Business Rules & State Transitions

- **Account status**: Active ⇄ Inactive, changed only by an admin. Both directions update the security stamp.
- **Lockout**: after 5 failed passwords the account is locked for 15 minutes and unlocks by itself, or when an admin unlocks it. This applies to new users too.
- **Roles**: the admin sends the full list of roles; the handler works out what to add and remove. At least one role is required.
- **Last administrator**: role removal and deactivation both require another *active* admin. Both checks run in a serializable transaction; a transaction that loses to another one changes nothing and returns 409.
- **Token invalidation**: refresh tokens are stored as SHA-256 hashes in `RefreshTokens` with the user's security stamp at issue time. A refresh token stops working when it is used (rotation), revoked by logout, expired (7 days), or when the user's stamp changed (roles or status). Access tokens are self-contained and stay valid until they expire (15 minutes).

## API Surface

All endpoints are FastEndpoints classes that send MediatR commands and queries from
`Application/Identity/UseCases`. Request and response types are in `Endpoints/Identity/DTO/` and
`Endpoints/Users/DTO/`. The full contract, with the frontend changes it needs, is in
[contracts/identity-api.md](./contracts/identity-api.md).

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Register | `POST /api/identity/register` | anonymous, rate-limited | 200 `TokenResponse` + refresh cookie | 400, 429 |
| Log in | `POST /api/identity/login` | anonymous, rate-limited | 200 `TokenResponse` + refresh cookie | 400, 401 ProblemDetails, 429 |
| Refresh | `POST /api/identity/refresh` (cookie) | anonymous, rate-limited | 200 `TokenResponse` + new cookie | 401 ProblemDetails, 429 |
| Log out | `POST /api/identity/logout` (cookie) | anonymous | 204, cookie cleared | none |
| Current user | `GET /api/users/me` | `AuthenticatedUser` | 200 profile and roles | 401, 404 |
| List users | `GET /api/users?search&role&status&page&pageSize` | `AdminOnly` | 200 page of `UserResponse` | 400, 401, 403 |
| Get user | `GET /api/users/{id:guid}` | `AdminOnly` | 200 `UserResponse` | 401, 403, 404 |
| Set roles | `PUT /api/users/{id:guid}/roles` | `AdminOnly` | 200 `UserResponse` | 400, 401, 403, 404, 409 |
| Set status | `PUT /api/users/{id:guid}/status` | `AdminOnly` | 200 `UserResponse` | 400, 401, 403, 404, 409 |
| Unlock | `POST /api/users/{id:guid}/unlock` | `AdminOnly` | 204 | 401, 403, 404 |

`GET /api/identity/me` was removed. Roles use `PUT`, like status, because the body replaces the value.

## Data & Migrations

| Migration | Change |
|-----------|--------|
| `20261129181545_InitialIdentity` | ASP.NET Identity tables with `Guid` keys |
| `20261130205228_AddUserAccountStatus` | `AspNetUsers.IsActive`, not null, default true |
| `20261201164421_AddUserDisplayName` | `AspNetUsers.DisplayName`, not null `text`, filled from Email, then UserName, then `'Student'` |
| `20261205105059_IdentityRefreshTokensAndDisplayNameLimit` | `AspNetUsers.DisplayName` becomes `varchar(256)` (longer names are shortened first); new `RefreshTokens` table (`TokenHash` char(64) unique, `SecurityStamp`, `CreatedAt`, `ExpiresAt`, `RevokedAt`, cascade from the user) |

The tables live in `EducationPlatformDbContext`, which extends
`IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.

## Frontend Experience

- **Login page** (`/login`, `pages/LoginPage.tsx`): email and password form with translated labels and errors; redirects users who already have a token.
- **Tokens**: **today** (frontend not yet updated) stored in `localStorage` under `education-platform-access-token` and `education-platform-refresh-token`. Required: the access token in memory and the refresh token in an HttpOnly cookie (FR-006b, Gap 12).
- **Refresh**: built into `lib/api-client.ts`. It runs once per batch of 401 responses and never for `/api/identity/*` paths.
- **Guards**: `ProtectedRoute` (token present) and `RoleProtectedRoute` (roles from `useCurrentUser`, cached for 5 minutes).
- **Logout**: `useLogout` clears tokens and the cache, then navigates to `/login`.
- **Built later**: the registration page in 006; the admin user list (`/users`), a user's profile (`/users/:id`) and the user's own profile on `/settings` in 014 (Gap 11).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A seeded admin can log in and reach an admin-only route without a manual token step.
- **SC-002**: A refresh token stops working immediately after the user's roles or status change.
- **SC-003**: No sequence of admin actions leaves the system without an active administrator. Met 2026-12-05 (integration tests `IdentityServiceRoleTests`, `IdentityServiceStatusTests`).
- **SC-004**: A deactivated or logged-out user loses all API access within one access-token lifetime (15 minutes). After logout or a refresh, the previous refresh token is refused every time it is tried.

## Assumptions

- Bearer tokens are ASP.NET's opaque data-protection tokens, not JWTs. They can only be read by API instances that share the data-protection keys. `AddDataProtection()` uses the default key store, so several API instances would need shared keys.
- Development users and their passwords come from user secrets (`docs/SecretsInits`), never from committed `appsettings` files.
- Email confirmation is **out of scope** until the platform can send email (clarified 2026-12-04). Password recovery (self-service or by an admin) is out of scope as a known limitation (clarified 2026-12-04). Two-factor authentication is also out of scope.
- The client is a browser SPA on another origin (`Frontend` CORS policy). Access tokens travel in the `Authorization` header (or the `access_token` query string for the hub). Once FR-006b is in place, the refresh cookie needs credentialed CORS (`AllowCredentials` with an explicit origin) and protection against cross-site requests on the refresh and logout endpoints.

## Known Gaps

### Open

12. **The frontend still stores tokens in `localStorage`.** The backend side of FR-006b is done: the refresh token is only in the HttpOnly cookie, so today's frontend gets no refresh token and the user must log in again after 15 minutes or a page reload. The Frontend agent's changes are listed in [contracts/identity-api.md](./contracts/identity-api.md).
16. **The rate limit sees the proxy, not the client, behind a reverse proxy.** Forwarded headers are not configured (Platform work). *(Found 2026-12-05.)*
17. **The refresh cookie is `SameSite=Strict`,** so the SPA and the API must be on the same site (any port of `localhost`, or subdomains of one domain). A cross-site deployment would need `SameSite=None` plus a CSRF check on refresh and logout. *(Found 2026-12-05.)*
18. **Reuse of a rotated refresh token is refused but not treated as theft.** Revoking all of the user's tokens on reuse would also log out a second browser tab that refreshed at the same moment. *(Found 2026-12-05.)*

### Resolved (2026-12-05)

1. Last active admin: role removal now counts only active admins (T030).
2. Seeded users get a display name (T031). Since 014 every user can fix an empty or wrong display name on `/settings`.
3. Refresh tokens are revoked by logout and rotated on refresh (T033).
4. Use cases live in `Application/Identity` behind `IIdentityService` and `IAuthTokenService` (T034).
5. Business-rule failures are 403 or 409 ProblemDetails; refresh failures are 401 ProblemDetails (T035).
6. Login, register and refresh are rate-limited. The duplicate-email message stays: registration logs the user in, so the email can't be kept secret (T036).
7. One login failure message, and a dummy password hash for unknown users (T037).
8. Tests: identity service, tokens, seeder, teacher validator and rate limiter against PostgreSQL; handlers, validators, endpoints and `CurrentUser` in unit tests (T032).
9. `/api/identity/me` removed, `DTO/` types, `PUT` roles, stored role names (T038).
10. Search, role and status filters, display names and roles in the list and detail, admin unlock (T039). 014 adds the avatar and registration date, and its unit tests pin that the display name is returned (014 T048).
13. `AddApiEndpoints()` replaced with `AddSignInManager()` (T042).
14. `DisplayName` limited to 256 characters (T043).
15. Register returns the login result (T044).
11. The frontend pages: registration in 006; the admin user list, user profile and own profile in 014 (2026-12-06).

> The admin pages and the profile page (Gap 11) were built in [014-user-profiles](../014-user-profiles/spec.md). The registration page is in [006-public-course-catalog](../006-public-course-catalog/spec.md).
