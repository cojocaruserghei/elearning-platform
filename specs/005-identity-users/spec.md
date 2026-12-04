# Feature Specification: Identity & Users

**Feature Branch**: historical; built across several early branches and merged into `main`

**Created**: 2026-12-04

**Status**: migrated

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
200. Logging in with the same credentials returns tokens, and `GET /api/users/me` shows
`roles: ["Student"]`.

**Acceptance Scenarios**:

1. **Given** a new email and a valid password, **When** someone registers, **Then** the user is created with the Student role in one transaction, and the response is 200 with no body.
2. **Given** no display name or only whitespace, **When** someone registers, **Then** the display name is the trimmed email.
3. **Given** a password shorter than 12 characters, or without a digit, an uppercase letter or a lowercase letter, **When** someone registers, **Then** 400 with ASP.NET Identity's error descriptions.
4. **Given** an email that is already registered, **When** someone registers, **Then** 400 with Identity's "already taken" errors. This reveals that the account exists (Gap 6).
5. **Given** a successful registration, **Then** `EmailConfirmed` is false, and the user can log in straight away. This is intended: email confirmation is out of scope (see Clarifications).

---

### User Story 2 - Log in (Priority: P1)

A user logs in with email and password and receives an access token (15 minutes) and a refresh
token (7 days).

**Why this priority**: Every other feature needs an authenticated user.

**Independent Test**: `POST /api/identity/login` with a seeded admin's credentials returns 200 with
`tokenType`, `accessToken`, `expiresIn` and `refreshToken`.

**Acceptance Scenarios**:

1. **Given** an active user and the right password, **When** they log in, **Then** 200 with an ASP.NET bearer token response (written by the bearer handler, not by the route).
2. **Given** an unknown email or an inactive user, **When** they log in, **Then** 401 ProblemDetails "Invalid email or password" (no trailing period).
3. **Given** a wrong password or a locked-out user, **When** they log in, **Then** 401 ProblemDetails "Invalid email or password." (with a trailing period). The difference between 2 and 3 reveals which case applied (Gap 7).
4. **Given** 5 wrong passwords in a row, **Then** the account is locked for 15 minutes.
5. **Given** the frontend login page, **When** the API returns 401, **Then** the page shows `auth.invalidCredentials`; for any other error it shows `common.unexpectedError`. A successful login clears the query cache, stores the tokens and navigates to `/`. A user who already has a token is redirected away from the login page.

---

### User Story 3 - Stay signed in (refresh) (Priority: P1)

The client exchanges a refresh token for a new pair of tokens, as long as the user is still active
and their security stamp hasn't changed.

**Why this priority**: The access token lasts only 15 minutes.

**Independent Test**: Log in, call `POST /api/identity/refresh` with the refresh token, and receive
a new token pair (200).

**Acceptance Scenarios**:

1. **Given** a valid, unexpired refresh token for an active user whose security stamp hasn't changed, **When** it is refreshed, **Then** 200 with a new access token and refresh token.
2. **Given** an invalid or expired refresh token (expiry checked with the injected `TimeProvider`), **When** it is refreshed, **Then** 401 (challenge).
3. **Given** a user who was deactivated, or whose roles changed since the token was issued (security stamp updated), **When** they refresh, **Then** 401.
4. **Given** the frontend, **When** a non-identity request returns 401 and a refresh token is stored, **Then** the client refreshes once (shared between concurrent requests) and retries the request. If the refresh returns 400 or 401, the stored tokens are cleared. A network error keeps them.
5. **Given** a refresh, **Then** the old refresh token MUST stop working (rotation). **Today** it isn't revoked and stays usable until it expires (Gap 3).

---

### User Story 4 - See who I am (Priority: P1)

A signed-in user reads their own profile and roles. The frontend uses this for role-based routing.

**Why this priority**: The frontend's role guards depend on it.

**Independent Test**: With a valid access token, `GET /api/users/me` returns 200 with the user's ID,
email, display name and roles.

**Acceptance Scenarios**:

1. **Given** an authenticated user, **When** they call `GET /api/users/me`, **Then** 200 with `id`, `email`, `userName`, `displayName`, `emailConfirmed` and `roles`.
2. **Given** a token whose user no longer exists, **Then** 404.
3. **Given** an authenticated user, **When** they call `GET /api/identity/me`, **Then** 200 with `userId`, `isAuthenticated` and `roles` read from the token's claims. This older endpoint was added "for testing purposes" (commit `e4a9605`) and duplicates `/api/users/me` (Gap 9).
4. **Given** the frontend, **When** a route is wrapped in `ProtectedRoute`, **Then** it only checks that an access token is stored. `RoleProtectedRoute` calls `/api/users/me` and redirects to `/` if no role matches, or to `/login` if the call fails.
5. **Given** the user logs out, **Then** the frontend clears stored tokens and the query cache and navigates to `/login`, and the server MUST revoke the refresh token so it can't be used again. **Today** nothing is sent to the server (Gap 3).

---

### User Story 5 - Admin views users (Priority: P2)

An admin lists all users, page by page, and opens one user's details.

**Why this priority**: Admins need to find users before changing roles or status.

**Independent Test**: As an admin, `GET /api/users?page=1&pageSize=20` returns a page ordered by
email. `GET /api/users/{id}` returns the user's details and roles.

**Acceptance Scenarios**:

1. **Given** an admin, **When** they list users, **Then** 200 with `page`, `pageSize`, `totalCount`, `totalPages` and `items` (`id`, `email`, `userName`, `emailConfirmed`, `isActive`), ordered by email. Page is at least 1, and page size is clamped to 1–100 (default 20).
2. **Given** an admin, **When** they get a user by ID, **Then** 200 with `id`, `email`, `userName`, `emailConfirmed`, `isActive`, `lockoutEnabled`, `lockoutEnd` and `roles`. The display name isn't included (Gap 10).
3. **Given** a user ID that doesn't exist, **Then** 404.
4. **Given** a Teacher or Student, **Then** 403.

---

### User Story 6 - Admin changes roles and account status (Priority: P2)

An admin replaces a user's roles or activates and deactivates an account. The system protects
itself from losing its last administrator, and existing refresh tokens stop working.

**Why this priority**: This is how teachers and other admins are created; registration only makes
students.

**Independent Test**: As an admin, `POST /api/users/{id}/roles` with `{"roles":["Teacher"]}`
returns 200. The user's old refresh token is then refused.

**Acceptance Scenarios**:

1. **Given** an admin and a list of existing, unique, non-empty role names, **When** they set another user's roles, **Then** the roles are replaced in a serializable transaction, the security stamp is updated, and the response is 200 with `id`, `email` and `roles`.
2. **Given** an admin changing their own roles, **Then** 400 "You cannot modify your own roles."
3. **Given** an empty list, blank or duplicate names (compared case-insensitively), or a role that doesn't exist, **Then** 400 with a message.
4. **Given** the change removes Admin from the last user with the Admin role, **Then** 400 "The last administrator cannot be removed." **This counts inactive admins**, so removing Admin from the only *active* admin is allowed when an inactive admin exists (Gap 1).
5. **Given** an admin, **When** they set another user's `isActive`, **Then** the flag is saved together with a new security stamp, and the response is 200 with `id`, `email` and `isActive`. Setting the value it already has returns 200 and changes nothing.
6. **Given** an admin deactivating themselves, **Then** 400 "You cannot deactivate your own account."
7. **Given** the deactivation would leave no other active admin, **Then** 400 "The last active administrator cannot be deactivated."
8. **Given** a deactivated user, **Then** login and refresh fail. Their current access token keeps working for up to 15 minutes, which is accepted (see Clarifications).

---

### Edge Cases

- More than 10 login, register or refresh requests in a minute from one IP address MUST get 429 with `Retry-After` (FR-003a). Users behind a shared school network share that limit. Today there is no limit.
- Business-rule failures (editing yourself, last admin) come back as 400 FastEndpoints validation errors, not 409 ProblemDetails (Gap 5).
- There is no way to unlock a locked-out account or reset a password, either for the user or for an admin. A locked-out user waits 15 minutes. A user who forgot their password can't recover the account. Password recovery is **out of scope** for now (clarified 2026-12-04).
- There is no way for a user to change their own display name, email or password.
- Development users created by `IdentitySeeder` get an empty `DisplayName`, so they can't join a live classroom (004 returns 400) (Gap 2).
- `DisplayName` has no maximum length, either in the database (`text`) or in registration.
- Role names are matched case-insensitively in the request, but the response echoes the names as sent (for example `"teacher"`), not as stored (`"Teacher"`).
- `AddApiEndpoints()` is registered, but `MapIdentityApi` is never called. The built-in Identity endpoints aren't exposed, and the registration is left over.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Anyone MUST be able to register with an email and password. The account MUST get the Student role, and the email MUST be unique.
- **FR-001a**: A successful registration MUST log the user in, returning the same result as login (FR-004, FR-006b). *(Flow modeling 2026-12-04; not implemented yet, see Gap 15.)*
- **FR-002**: Passwords MUST be at least 12 characters and contain a digit, an uppercase letter and a lowercase letter.
- **FR-003**: Login MUST refuse unknown, inactive and locked-out users, and wrong passwords, with 401. Five failures in a row MUST lock the account for 15 minutes.
- **FR-003a**: Login, register and refresh MUST each allow at most 10 requests per minute per client IP (fixed window). Extra requests MUST get 429 with a `Retry-After` header. This is in addition to the per-account lockout. *(Clarified 2026-12-04; not implemented yet, see Gap 6.)*
- **FR-004**: A successful login MUST return an access token valid for 15 minutes and a refresh token valid for 7 days.
- **FR-005**: Refresh MUST refuse expired or invalid tokens, inactive users, and tokens issued before the user's security stamp changed.
- **FR-006**: Changing a user's roles or active status MUST update their security stamp, so existing refresh tokens stop working.
- **FR-006a**: Logout MUST revoke the user's refresh token on the server, and each refresh MUST revoke the refresh token it used (rotation). Access tokens are not revoked; they expire after 15 minutes. No per-request status check is required. *(Clarified 2026-12-04; not implemented yet, see Gap 3.)*
- **FR-006b**: The refresh token MUST travel only in an HttpOnly, Secure, SameSite cookie set by login and refresh and cleared by logout. It MUST NOT appear in a response body or in browser storage. The frontend MUST keep the access token in memory only, and get a new one through refresh after a page reload. *(Clarified 2026-12-04; not implemented yet, see Gap 12.)*
- **FR-007**: Only admins MUST be able to list users, view a user, change roles, or change active status.
- **FR-008**: An admin MUST NOT be able to change their own roles or deactivate their own account.
- **FR-009**: The system MUST NOT end up without an administrator. For deactivation this means without an *active* administrator. For role removal the check today counts any administrator (Gap 1).
- **FR-010**: Roles `Admin`, `Teacher` and `Student` MUST exist in every environment. Predefined users from `Identity:DevelopmentUsers` MUST be created **only** in Development.
- **FR-011**: `ICurrentUser` MUST give the user ID (from `NameIdentifier`), roles and authentication state from the current request's claims.
- **FR-012**: A user MUST count as a teacher for course assignment (001) only if they are active and in the Teacher role.

### Key Entities

- **ApplicationUser** (`AspNetUsers`, Infrastructure): ASP.NET `IdentityUser<Guid>` with `IsActive` (default true) and `DisplayName` (required, unbounded text). It isn't a domain entity. Other features refer to users only by `Guid`, with restricted foreign keys from Courses and Enrollments.
- **Role** (`AspNetRoles`): `IdentityRole<Guid>`. Three fixed names: Admin, Teacher, Student. A user can have several.

## Roles & Access *(mandatory)*

| Action | Anonymous | Student | Teacher | Admin | Rule |
|--------|-----------|---------|---------|-------|------|
| Register, log in, refresh | ✅ | ✅ | ✅ | ✅ | inactive users can't log in or refresh |
| `GET /api/users/me`, `GET /api/identity/me` | ❌ 401 | ✅ | ✅ | ✅ | `AuthenticatedUser` |
| List users, get a user | ❌ | ❌ 403 | ❌ 403 | ✅ | `AdminOnly` |
| Change roles, change status | ❌ | ❌ 403 | ❌ 403 | ✅ | not for themselves; last-admin rules |

Policies (defined in `Program.cs`, used by every feature): `AdminOnly` = role Admin; `TeacherOrAdmin`
= role Teacher or Admin; `AuthenticatedUser` = any authenticated user.

## Business Rules & State Transitions

- **Account status**: Active ⇄ Inactive, changed only by an admin. Both directions update the security stamp.
- **Lockout**: after 5 failed passwords the account is locked for 15 minutes and unlocks by itself. This applies to new users too.
- **Roles**: the admin sends the full list of roles; the handler works out what to add and remove. At least one role is required.
- **Last administrator**: role removal checks for any other admin; deactivation checks for any other *active* admin. Both checks run in a serializable transaction.
- **Token invalidation**: only refresh tokens are invalidated (by the security stamp). Access tokens are self-contained and stay valid until they expire.

## API Surface

Login and refresh are minimal-API routes in `Program.cs`. Everything else is a FastEndpoints class.
No endpoint in this feature uses a `DTO/` folder (allowed as an older exception by constitution
Principle IV). Responses are anonymous objects.

| Operation | Route | Policy | Success | Failures |
|-----------|-------|--------|---------|----------|
| Register | `POST /api/identity/register` | anonymous | 200, no body | 400 Identity errors |
| Log in | `POST /api/identity/login` | anonymous | 200 bearer token response | 401 ProblemDetails |
| Refresh | `POST /api/identity/refresh` | anonymous | 200 bearer token response | 401 (bare challenge) |
| Claims (legacy) | `GET /api/identity/me` | `AuthenticatedUser` | 200 `{userId, isAuthenticated, roles}` | 401 |
| Current user | `GET /api/users/me` | `AuthenticatedUser` | 200 profile and roles | 401, 404 |
| List users | `GET /api/users?page&pageSize` | `AdminOnly` | 200 page | 401, 403 |
| Get user | `GET /api/users/{id:guid}` | `AdminOnly` | 200 details and roles | 401, 403, 404 |
| Set roles | `POST /api/users/{id:guid}/roles` | `AdminOnly` | 200 `{id, email, roles}` | 400 (rules), 401, 403, 404 |
| Set status | `PUT /api/users/{id:guid}/status` | `AdminOnly` | 200 `{id, email, isActive}` | 400 (rules), 401, 403, 404 |

Setting roles uses `POST` and setting status uses `PUT`, although both replace a value (Gap 9).

## Data & Migrations

| Migration | Change |
|-----------|--------|
| `20261129181545_InitialIdentity` | ASP.NET Identity tables with `Guid` keys |
| `20261130205228_AddUserAccountStatus` | `AspNetUsers.IsActive`, not null, default true |
| `20261201164421_AddUserDisplayName` | `AspNetUsers.DisplayName`, not null `text`, filled from Email, then UserName, then `'Student'` |

The tables live in `EducationPlatformDbContext`, which extends
`IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.

## Frontend Experience

- **Login page** (`/login`, `pages/LoginPage.tsx`): email and password form with translated labels and errors; redirects users who already have a token.
- **Tokens**: **today** stored in `localStorage` under `education-platform-access-token` and `education-platform-refresh-token`. Required: the access token in memory and the refresh token in an HttpOnly cookie (FR-006b, Gap 12).
- **Refresh**: built into `lib/api-client.ts`. It runs once per batch of 401 responses and never for `/api/identity/*` paths.
- **Guards**: `ProtectedRoute` (token present) and `RoleProtectedRoute` (roles from `useCurrentUser`, cached for 5 minutes).
- **Logout**: `useLogout` clears tokens and the cache, then navigates to `/login`.
- **Not built**: a registration page, an admin user-management page, a profile page (Gap 11).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A seeded admin can log in and reach an admin-only route without a manual token step.
- **SC-002**: A refresh token stops working immediately after the user's roles or status change.
- **SC-003**: No sequence of admin actions leaves the system without an active administrator. **Not met today** (Gap 1).
- **SC-004**: A deactivated or logged-out user loses all API access within one access-token lifetime (15 minutes). After logout or a refresh, the previous refresh token is refused every time it is tried.

## Assumptions

- Bearer tokens are ASP.NET's opaque data-protection tokens, not JWTs. They can only be read by API instances that share the data-protection keys. `AddDataProtection()` uses the default key store, so several API instances would need shared keys.
- Development users and their passwords come from user secrets (`docs/SecretsInits`), never from committed `appsettings` files.
- Email confirmation is **out of scope** until the platform can send email (clarified 2026-12-04). Password recovery (self-service or by an admin) is out of scope as a known limitation (clarified 2026-12-04). Two-factor authentication is also out of scope.
- The client is a browser SPA on another origin (`Frontend` CORS policy). Access tokens travel in the `Authorization` header (or the `access_token` query string for the hub). Once FR-006b is in place, the refresh cookie needs credentialed CORS (`AllowCredentials` with an explicit origin) and protection against cross-site requests on the refresh and logout endpoints.

## Known Gaps

1. **The system can be left without an active admin.** `UpdateUserRolesEndpoint` counts every other user in the Admin role, including inactive ones. If admin A is active and admin B is inactive, removing Admin from A succeeds, and nobody can administer the system. `UpdateUserStatusEndpoint` already checks `IsActive`; the roles check should do the same.
2. **Seeded development users have an empty display name.** `IdentitySeeder` doesn't set `DisplayName`. The migration's backfill only ran for users that existed at the time, so on a fresh database the dev admin and teachers can't join a live classroom (004 returns 400).
3. **Refresh tokens aren't revoked.** Logout only clears the browser, so the refresh token stays valid for 7 days, and refreshing doesn't revoke the old refresh token. FR-006a requires both. Access tokens staying valid for up to 15 minutes after deactivation or a role change is **accepted** (clarified 2026-12-04).
4. **Use-case logic lives in Api.** Login and refresh are minimal APIs in `Program.cs`. Register, role and status changes call `UserManager`, `RoleManager` and the `DbContext` directly from endpoints. There are no Command/Handler/Validator/Result/Error folders, which goes against constitution Principles III and IV.
5. **Business-rule failures return 400.** "Last administrator" and "cannot modify yourself" are sent as validation errors. Other features return 409 or 403 with ProblemDetails for the same kind of failure.
6. **Registration is wide open.** There's no rate limiting (FR-003a requires 10 per minute per IP), and the duplicate-email error tells the caller the account exists. (No email confirmation is intended; see Clarifications.)
7. **Login reveals which case failed.** The 401 message differs by a trailing period between "no such user or inactive" and "wrong password or locked out". The unknown-user path also returns faster because it skips password hashing.
8. **No tests.** None of the 9 endpoints, the seeder, `CurrentUser`, `IdentityTeacherValidator` or `UserProfileRepository` is tested. The last-admin and security-stamp rules are the riskiest code with no coverage.
9. **API inconsistencies.** `/api/identity/me` duplicates `/api/users/me`. Roles use `POST` while status uses `PUT`. There are no `DTO/` request or response types. The roles response echoes role names as sent.
10. **The admin user views are thin.** The list has no search, role filter, display name or roles. The detail view has no display name. There's no admin unlock. (Password reset is out of scope; see Clarifications.)
11. **The frontend is missing pages.** There's no registration page, admin user management or profile page.
12. **Tokens are stored in `localStorage`,** where any script on the page (for example after an XSS bug) can read them. FR-006b requires the access token in memory and the refresh token in an HttpOnly cookie.
13. **Leftover registration.** `AddApiEndpoints()` is configured but never mapped.
14. **`DisplayName` has no length limit,** in the database or in registration. `ClassroomMessages.SenderDisplayName` copies it into a 256-character column, so a user who registers with a longer name can't save chat messages.
15. **Register doesn't log in.** `RegisterEndpoint` returns 200 with no tokens. FR-001a requires the
    login result.

> Gaps 10 and 11 (display name in user responses, user search, admin user pages, profile page) are now
> specified in [014-user-profiles](../014-user-profiles/spec.md). The registration page is in
> [006-public-course-catalog](../006-public-course-catalog/spec.md).
