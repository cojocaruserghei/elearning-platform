# Implementation Plan: Identity & Users

**Branch**: historical (merged into `main`) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Reverse-engineered from the existing implementation. **Status: migrated.**

## Summary

Accounts, sign-in and user administration are built on ASP.NET Core Identity with its bearer-token
scheme: opaque access tokens for 15 minutes and refresh tokens for 7 days. Login and refresh are
minimal-API routes in `Program.cs`. Registration, the current-user endpoints and admin user
management are FastEndpoints classes that call `UserManager` directly. Nothing goes through
Application use cases. Changing roles or status updates the security stamp, so refresh tokens stop
working. Other features use this one through `ICurrentUser`, three authorization policies,
`ITeacherValidator` and `IUserProfileRepository`. The frontend has a login page, token storage,
automatic refresh and route guards.

## Technical Context

**Language/Version**: C# on .NET 11; TypeScript 6 / React 19 for the frontend part

**Primary Dependencies**:
- ASP.NET Core Identity (`AddIdentityCore<ApplicationUser>`, `AddRoles<IdentityRole<Guid>>`, EF stores)
- `AddBearerToken(IdentityConstants.BearerScheme)` with data protection
- FastEndpoints 9 (FastEndpoints JWT auth is turned off: `EnableJWTBearerAuth = false`)
- Frontend: TanStack Query 5, React Router 7, i18next

**Storage**: PostgreSQL `AspNet*` tables in `EducationPlatformDbContext` (migrations
`20261129181545_InitialIdentity`, `20261130205228_AddUserAccountStatus`,
`20261201164421_AddUserDisplayName`)

**Testing**: **none**

**Target Platform**: Web API and React SPA

**Project Type**: Web application (backend and frontend)

**Layers touched**: Application (interfaces only), Infrastructure, Api, frontend

**Schema change**: Yes, 3 migrations

**Size**: about 26 source files (~880 lines, not counting migrations), 0 tests

**Configuration**:
- Password: at least 12 characters, with a digit, an uppercase letter and a lowercase letter. Unique email.
- Lockout: 5 attempts, 15 minutes, on for new users.
- Tokens: access 15 minutes, refresh 7 days.
- `Identity:DevelopmentUsers:{n}:{Email,Password,Role,DisplayName}` in user secrets (`DisplayName` optional, defaults to the email) (Development only; see `docs/SecretsInits`).

## Update 2026-12-05 (gaps T030–T044)

- **Application**: `Identity/` with `IIdentityService`, `IAuthTokenService`, `IdentityRules`, DTOs, and
  use cases Register, Login, RefreshTokens, Logout, UpdateUserRoles, UpdateUserStatus, UnlockUser,
  GetCurrentUser, GetUser, ListUsers.
- **Infrastructure**: `IdentityService` (UserManager, the last-active-admin rule inside a serializable
  transaction), `AuthTokenService` (bearer access tokens from the scheme's own protector; refresh
  tokens in `RefreshTokens`), `AddPlatformIdentity()` (also used by the integration tests),
  `AddSignInManager()` instead of `AddApiEndpoints()`, one migration.
- **Api**: FastEndpoints for every route (no minimal APIs left in `Program.cs`), `DTO/` folders,
  `RefreshTokenCookie`, `IdentityProblems`, `IdentityRateLimiting`.
- **Tests**: `tests/EducationPlatform.IntegrationTests/Identity/` and unit tests under
  `Application/Identity`, `Api/Endpoints/Identity`, `Api/Endpoints/Users`, `Api/Services`.
- Constitution III, IV and VI are now met for this feature. VII still waits on the frontend changes in
  [contracts/identity-api.md](./contracts/identity-api.md).

## Constitution Check

Checked against `.specify/memory/constitution.md` v1.0.1:

- [x] **I. Layers**: `ApplicationUser` and the seeder are in Infrastructure. Application only declares `ICurrentUser`, `IUserProfileRepository` and `ITeacherValidator`. The architecture tests pass. But the Api endpoints use Infrastructure types (`ApplicationUser`, `EducationPlatformDbContext`) directly.
- [~] **II. Domain**: users aren't domain entities. That's a reasonable choice for Identity, but rules like "last admin" have no domain or application home.
- [ ] **III. Use cases**: **no use-case folders.** All logic sits in endpoints and `Program.cs` (Gap 4).
- [ ] **IV. Endpoints**: the endpoints aren't thin, and business rules return 400 instead of 409 ProblemDetails (Gap 5). No `DTO/` folders; the constitution lists `Identity/` and `Users/` as older exceptions.
- [x] **V. Persistence**: Identity's EF stores, 3 migrations, data backfilled in `AddUserDisplayName`.
- [ ] **VI. Tests**: **none** (Gap 8).
- [~] **VII. Frontend**: the login flow follows the rules (`api-client`, TanStack Query, translated text). Registration, admin and profile pages are missing (Gap 11).
- [x] **VIII. Realtime**: not applicable. The `access_token` middleware for the hub lives in `Program.cs`.
- [x] **Quality gates**: build, format and architecture tests pass. They don't cover this feature's behavior.

## Project Structure

### Documentation (this feature)

```text
specs/005-identity-users/
├── spec.md
├── plan.md
└── tasks.md
```

### Source Code

```text
src/EducationPlatform.Application/Common/Interfaces/
├── ICurrentUser.cs                                 # UserId, IsAuthenticated, Roles, IsInRole
└── IUserProfileRepository.cs                       # GetDisplayNameAsync (used by 004)
                                                    # ITeacherValidator is declared by Courses (001)

src/EducationPlatform.Infrastructure/
├── Identity/ApplicationUser.cs                     # IdentityUser<Guid> + IsActive, DisplayName
├── Identity/IdentitySeeder.cs                      # roles everywhere; dev users in Development only
├── Identity/IdentityTeacherValidator.cs            # active and in the Teacher role
├── Persistence/Repositories/UserProfileRepository.cs
├── Persistence/EducationPlatformDbContext.cs       # IdentityDbContext<...>, IsActive default true
├── Persistence/Migrations/{InitialIdentity,AddUserAccountStatus,AddUserDisplayName}
└── DependencyInjection.cs                          # AddBearerToken, AddIdentityCore options

src/EducationPlatform.Api/
├── Program.cs                                      # policies, seeding at startup,
│                                                   # access_token middleware, login, refresh
├── Services/CurrentUser.cs                         # ICurrentUser from HttpContext claims
├── Endpoints/Identity/
│   ├── RegisterEndpoint.cs                         # POST /api/identity/register
│   ├── MeEndpoint.cs                               # GET  /api/identity/me (legacy)
│   └── LoginRequest.cs, RefreshTokenRequest.cs, RegisterRequest.cs
└── Endpoints/Users/
    ├── GetCurrentUserEndpoint.cs                   # GET  /api/users/me
    ├── ListUsersEndpoint.cs                        # GET  /api/users
    ├── GetUserEndpoint.cs                          # GET  /api/users/{id}
    ├── UpdateUserRolesEndpoint.cs                  # POST /api/users/{id}/roles
    ├── UpdateUserStatusEndpoint.cs                 # PUT  /api/users/{id}/status
    └── *Request.cs

frontend/education-platform-web/src/
├── features/auth/
│   ├── api/{auth-api,current-user-api}.ts
│   ├── hooks/{use-login,use-logout,use-current-user}.ts
│   ├── components/{ProtectedRoute,RoleProtectedRoute}.tsx
│   ├── token-storage.ts                            # localStorage
│   └── types.ts
├── pages/LoginPage.tsx
└── lib/api-client.ts                               # shared refresh and retry on 401
```

**Structure Decision**: Identity is treated as infrastructure. There is no `Users` folder in
Application. This keeps ASP.NET Identity types out of the inner layers, but it leaves the business
rules (last admin, editing yourself) in the endpoints.

## Key Technical Decisions (as found)

1. **ASP.NET bearer tokens, not JWT.** `AddBearerToken` issues opaque tokens protected with data protection. The refresh route rebuilds the principal and calls `Results.SignIn`, which lets the bearer handler write the token response.
2. **Custom login and refresh instead of `MapIdentityApi`.** Both add an `IsActive` check that the built-in endpoints don't have. Refresh uses the injected `TimeProvider` for the expiry check.
3. **The security stamp is the revocation mechanism.** Role and status changes call `UpdateSecurityStampAsync`, then `UpdateAsync`. `ValidateSecurityStampAsync` refuses older refresh tokens.
4. **Serializable transactions for the last-admin rule,** so two admins can't demote each other at the same time.
5. **Registration always creates a Student.** Teachers and admins are made only by an admin changing roles (or by the dev seeder).
6. **Roles are seeded at startup in every environment.** Dev users come from configuration, and the seeder throws if that configuration is incomplete or names an unknown role.
7. **The frontend shares one refresh.** A module-level promise lets concurrent 401s wait for a single refresh call. Tokens are cleared only on a 400 or 401 from refresh, not on network errors.

## Complexity Assessment

- **Moderate.** There are few files, but the code is security-sensitive and spread across `Program.cs`, Infrastructure, Api and the frontend.
- **Risk.** No tests, plus three security gaps (Gaps 1, 3 and 7) in code every request depends on.
- **Duplication.** Each identity-result failure repeats the same pattern (rollback, `AddError` for each error, send errors) about eight times across the role and status endpoints.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Login and refresh as minimal APIs in `Program.cs` (Principles III and IV) | Probably because the bearer handler writes the response through `SignIn`, which fits minimal APIs more naturally | Not justified as permanent: FastEndpoints can return `SignIn` too. Tracked as T034 |
| Logic in user-management endpoints (Principle III) | Not justified. `UserManager` lives in Infrastructure, so this needs an Application interface first | Tracked as T034 |
| Business rules returned as 400 (Principle IV) | Not justified | Tracked as T035 |
