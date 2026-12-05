---

description: "Task list for Identity & Users (migrated)"
---

# Tasks: Identity & Users

**Input**: [spec.md](./spec.md), [plan.md](./plan.md)

**Status**: migrated. Tasks T001–T029 describe work **already done**, rebuilt from the code and git
history (`d8b121a` … `0d6d03a`). "Done" means the code exists. **No part of it is tested.** Tasks
T030 and later were **open gaps**; on 2026-12-05 all of them except T040 (frontend pages) were
done on the backend. The frontend side of the contract change is listed in
[contracts/identity-api.md](./contracts/identity-api.md).

## Format: `[ID] [P?] [Story] Description`

- **US1** Register · **US2** Log in · **US3** Refresh · **US4** Current user · **US5** Admin views users · **US6** Admin changes roles and status

---

## Phase 1: Setup

- [x] T001 ASP.NET Identity with `ApplicationUser : IdentityUser<Guid>` and `IdentityDbContext` (commit `d8b121a`); migration 20261129181545_InitialIdentity.cs
- [x] T002 `AddBearerToken` (access 15 min, refresh 7 days), password and lockout options in src/EducationPlatform.Infrastructure/DependencyInjection.cs (commit `ff302fb`)
- [x] T003 `IdentitySeeder`: roles in every environment, `Identity:DevelopmentUsers` in Development only, run at startup (commit `6706820`)
- [x] T004 Authorization policies `AdminOnly`, `TeacherOrAdmin`, `AuthenticatedUser` in src/EducationPlatform.Api/Program.cs (commit `43d3fbc`)

---

## Phase 2: Foundational

- [x] T005 [P] `ICurrentUser` in src/EducationPlatform.Application/Common/Interfaces/ and `CurrentUser` (claims) in src/EducationPlatform.Api/Services/CurrentUser.cs
- [x] T006 [P] `IsActive` on `ApplicationUser`, default true; migration 20261130205228_AddUserAccountStatus.cs (commit `d9aa685`)
- [x] T007 [P] `DisplayName` on `ApplicationUser` with backfill; migration 20261201164421_AddUserDisplayName.cs (commit `8e38fae`)
- [x] T008 [P] `IUserProfileRepository` and `UserProfileRepository` for display names (commit `938db57`)
- [x] T009 [P] `IdentityTeacherValidator` implementing 001's `ITeacherValidator` in src/EducationPlatform.Infrastructure/Identity/

---

## Phase 3: User Story 1 - Register (P1)

- [x] T010 [US1] `POST /api/identity/register` creates the user and adds the Student role in one transaction, in src/EducationPlatform.Api/Endpoints/Identity/RegisterEndpoint.cs (commit `471e971`)
- [x] T011 [US1] Optional display name, defaulting to the email (commit `8e38fae`)

---

## Phase 4: User Story 2 - Log in (P1)

- [x] T012 [US2] `POST /api/identity/login` minimal API with the `IsActive` check and lockout, in src/EducationPlatform.Api/Program.cs (commit `5398200`)
- [x] T013 [US2] Frontend `authApi.login`, `useLogin` and `tokenStorage` in frontend/education-platform-web/src/features/auth/ (commits `a9e8d7b`, `1da0270`)
- [x] T014 [US2] Login page with translated errors, and a redirect for users who are already logged in, in src/pages/LoginPage.tsx (commits `74c2ba8`, `b291dd4`)

---

## Phase 5: User Story 3 - Refresh (P1)

- [x] T015 [US3] `POST /api/identity/refresh` with expiry (`TimeProvider`), security-stamp and `IsActive` checks, in src/EducationPlatform.Api/Program.cs (commit `5398200`)
- [x] T016 [US3] Shared refresh and a single retry on 401 in frontend/education-platform-web/src/lib/api-client.ts (commit `7189c86`)

---

## Phase 6: User Story 4 - Current user (P1)

- [x] T017 [US4] `GET /api/identity/me` (claims only, "for testing purposes") (commit `e4a9605`)
- [x] T018 [US4] `GET /api/users/me` with profile and roles in src/EducationPlatform.Api/Endpoints/Users/GetCurrentUserEndpoint.cs (commit `9d0c4e4`)
- [x] T019 [US4] `currentUserApi` and `useCurrentUser` (5-minute stale time) (commit `5b12793`)
- [x] T020 [US4] `ProtectedRoute` and `RoleProtectedRoute` (commits `a0da262`, `b0957e0`, `0d6d03a`)
- [x] T021 [US4] `useLogout` (commit `6662cd8`)

---

## Phase 7: User Story 5 - Admin views users (P2)

- [x] T022 [P] [US5] `GET /api/users` with paging (page size 1–100), ordered by email, in src/EducationPlatform.Api/Endpoints/Users/ListUsersEndpoint.cs (commit `4a33e48`)
- [x] T023 [P] [US5] `GET /api/users/{id}` with lockout fields and roles in src/EducationPlatform.Api/Endpoints/Users/GetUserEndpoint.cs (commit `4a33e48`)

---

## Phase 8: User Story 6 - Admin changes roles and status (P2)

- [x] T024 [US6] `POST /api/users/{id}/roles`: replace roles, block editing yourself, last-admin check, in src/EducationPlatform.Api/Endpoints/Users/UpdateUserRolesEndpoint.cs (commit `4a33e48`)
- [x] T025 [US6] Update the security stamp when roles change (commits `c51d608`, `bde485d`)
- [x] T026 [US6] Serializable transaction around the role change and the last-admin check
- [x] T027 [US6] `PUT /api/users/{id}/status`: block deactivating yourself, last *active* admin check, in src/EducationPlatform.Api/Endpoints/Users/UpdateUserStatusEndpoint.cs (commit `e8577b7`)
- [x] T028 [US6] Save `IsActive` and the new security stamp together
- [x] T029 [US6] Refuse inactive users at login and refresh (commit `d9aa685`)

**Checkpoint**: all six stories exist on the API, and stories 2–4 also exist in the frontend.
**Nothing is checked by tests.**

---

## Phase 9: Open Gaps (found during migration)

These are **not done**. Each one points to a gap in [spec.md](./spec.md#known-gaps).

- [X] T030 **CRITICAL** [US6] Write a test showing that removing Admin from the only active admin succeeds while an inactive admin exists, then count only **active** admins in `UpdateUserRolesEndpoint` (Gap 1)
  - Done 2026-12-05: `IdentityService.SetRolesAsync` counts only active admins; test `SetRoles_RemovingAdminFromTheOnlyActiveAdmin_IsRefusedEvenWithAnInactiveAdmin` failed first, then passed.
- [X] T031 [P] Set `DisplayName` in `IdentitySeeder` (from configuration, or the email), and fill it in for existing dev users whose name is empty (Gap 2)
  - Done: optional `Identity:DevelopmentUsers:{n}:DisplayName`, else the email; empty names are filled in on the next start (`IdentitySeederTests`).
- [X] T032 [P] Tests before any refactor: register, login (inactive, locked out, wrong password), refresh (expired, changed stamp, inactive), role and status rules, `CurrentUser`, `IdentityTeacherValidator`, seeder. Use integration tests where `UserManager` is hard to mock (Gap 8)
  - Done: integration tests on real PostgreSQL (`tests/.../Identity/`: identity service, tokens, seeder, teacher validator, rate limiter) and unit tests for handlers, validators, endpoints and `CurrentUser`.
- [X] T033 Add a server-side logout that revokes the refresh token, and rotate refresh tokens on every refresh. Access tokens stay at 15 minutes, with no per-request check (FR-006a, decided 2026-12-04) (Gap 3)
  - Done: `RefreshTokens` table (hash only), `AuthTokenService` redeems a token once (rotation) and `POST /api/identity/logout` revokes it.
- [X] T034 Move the logic into Application use cases behind an `IIdentityService` interface: Register, Login, Refresh, GetCurrentUser, ListUsers, GetUser, UpdateUserRoles, UpdateUserStatus, each with Command or Query, Handler, Validator, Result and Error. Turn login and refresh into FastEndpoints classes. Do this after T032 (Gap 4)
  - Done: `Application/Identity/UseCases` (Register, Login, RefreshTokens, Logout, GetCurrentUser, GetUser, ListUsers, UpdateUserRoles, UpdateUserStatus, UnlockUser) behind `IIdentityService` and `IAuthTokenService`; all endpoints are FastEndpoints classes. Logout has no Result/Error: it cannot fail.
- [X] T035 Return 409 (last admin) and 403 or 409 (editing yourself) with ProblemDetails, and refresh failures as 401 ProblemDetails. Update the frontend at the same time if it reads these errors (Gap 5)
  - Done (backend): 403 for editing yourself, 409 for last active admin and concurrent changes, 401 ProblemDetails for refresh. The frontend does not read these yet; see [contracts/identity-api.md](./contracts/identity-api.md).
- [X] T036 [P] Rate-limit login, register and refresh to 10 per minute per IP each, returning 429 with `Retry-After` (ASP.NET `AddRateLimiter`). Email confirmation is out of scope (FR-003a, decided 2026-12-04) (Gap 6)
  - Done: `IdentityRateLimiting` (per endpoint and IP, fixed window), 429 ProblemDetails with `Retry-After`. Behind a proxy it needs forwarded headers (Platform).
- [X] T037 [P] Use one 401 message for every login failure, and consider a dummy password hash for unknown users so timing doesn't reveal them (Gap 7)
  - Done: one 401 message; unknown emails verify against a dummy hash. Locked-out users still skip hashing (accepted: the lockout is per account, and the message is the same).
- [X] T038 [P] Remove `GET /api/identity/me` once nothing uses it, add `DTO/` request and response types, use `PUT` for roles (or record why `POST` is kept), and return stored role names. Contract change: Backend first, then Frontend (Gap 9)
  - Done (backend): `/api/identity/me` removed (unused by the frontend), `DTO/` types, roles use `PUT`, responses return stored role names.
- [X] T039 [US5] Add a search (email or display name), a role filter, display names and roles to the user list and detail, and an admin unlock endpoint. Password reset is out of scope (decided 2026-12-04). Display name and search are now part of [014](../014-user-profiles/spec.md) FR-009 (Gap 10)
  - Done (backend): `search`, `role`, `status` filters; display name and roles in list and detail; `POST /api/users/{id}/unlock`.
- [ ] T040 Registration page with `returnTo`: specified in [006](../006-public-course-catalog/spec.md) and built there (006 T055, `src/pages/RegisterPage.tsx`). Admin user-management and profile pages: specified in [014](../014-user-profiles/spec.md) (Gap 11)
- [X] T041 Move the refresh token into an HttpOnly, Secure, SameSite cookie (set by login and refresh, cleared by logout), keep the access token in memory, and allow credentialed CORS for the frontend origin. Backend changes the contract first, then Frontend updates `token-storage.ts` and `api-client.ts` (FR-006b, decided 2026-12-04) (Gap 12)
  - Done (backend): `ep_refresh_token` cookie (HttpOnly, Secure, SameSite=Strict, Path=/api/identity); no refresh token in bodies; CORS already allowed credentials. **Frontend changes still open**, listed in [contracts/identity-api.md](./contracts/identity-api.md).
- [X] T042 [P] Remove `.AddApiEndpoints()` from DependencyInjection.cs, or record why it's kept (Gap 13)
  - Done: replaced with `AddSignInManager()` (needed for the lockout-aware password check).
- [X] T043 [P] Limit `DisplayName` to 256 characters in configuration (with a migration) and in register validation (Gap 14)
  - Done: `varchar(256)` with migration `IdentityRefreshTokensAndDisplayNameLimit` (shortens longer names first) and register validation.
- [X] T044 Register returns the login result (FR-001a): reuse the login token issuing, and set the refresh cookie once T041 is done. Update the contract first, then the frontend register flow (flow modeling 2026-12-04) (Gap 15)
  - Done (backend): register returns `TokenResponse` and sets the cookie. The frontend register flow is part of T040.

---

## Dependencies & Execution Order

- **Start with T030** (small, critical, test first). T031 can run at the same time.
- Do T032 before T034, T035 and T038, so refactors are covered by tests.
- Build T033 and T041 together: the refresh cookie and its revocation share the same logout and refresh endpoints.
- T035 and T038 change the API contract: the Backend agent goes first, then the Frontend agent updates `features/auth/types.ts`.
- T040 depends on T038 (stable contracts) and on 007 (course management UI, frontend patterns).
- T043 needs an EF migration in src/EducationPlatform.Infrastructure/Persistence/Migrations/.

## Notes

- Quality gates for any gap fix: `dotnet format`, `dotnet build`, unit tests, architecture tests. Also `npm run lint` and `npm run build` when the frontend changes.
- Never commit development passwords. They belong in user secrets (`docs/SecretsInits`).
