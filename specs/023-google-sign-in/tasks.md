---

description: "Task list for 023 Google Sign-In"
---

# Tasks: Google Sign-In

**Input**: Design documents from `/specs/023-google-sign-in/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/google-sign-in-api.md, contracts/ui.md, quickstart.md

**Tests**: Included. Constitution Principle VI asks for handler, validator and endpoint tests. The plan adds:
- integration tests for the new identity methods and the atomic login + outbox save, against `PostgresFixture`;
- Vitest tests for the host check, the button, the failure message and the completion page.

**Organization**: Tasks are grouped by user story. US1 (create an account) is the MVP and builds the whole
round trip. US2 (sign in again) and US3 (connect an existing account) each add one branch to the same handler,
so they touch the same files and run one after the other.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Application | `src/EducationPlatform.Application/Identity/{Interfaces,Emails,UseCases/Commands/GoogleSignIn,UseCases/Queries/GetExternalProviders}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/{Identity,Email/Templates/GoogleAccountConnected}/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/{Endpoints/Identity,Endpoints/Identity/DTO,Services}/`, `Program.cs` |
| Unit tests | `tests/EducationPlatform.UnitTests/{Application/Identity,Api/Endpoints/Identity}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/Identity/` |
| Frontend | `frontend/education-platform-web/src/{features/auth/{api,hooks,components},lib,pages,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: the package, the configuration shape and the shared constants.

- [X] T001 Add `Microsoft.AspNetCore.Authentication.Google` 11.0.0 to `src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj` (plan Complexity Tracking, research R1)
- [X] T002 [P] Create `GoogleSignInOptions` (section `Authentication:Google`, `ClientId`, `ClientSecret`, `IsConfigured` when both are non-empty) in `src/EducationPlatform.Infrastructure/Identity/GoogleSignInOptions.cs` (research R8)
- [X] T003 [P] Create `ExternalLoginProviders` with the constant `Google = "Google"` in `src/EducationPlatform.Application/Identity/ExternalLoginProviders.cs` (data-model.md External sign-in connection.LoginProvider)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: authentication schemes, identity service methods, the command's shape, the redirect helper and the
frontend plumbing that every story uses.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests for the foundation

- [X] T004 [P] Integration tests in `tests/EducationPlatform.IntegrationTests/Identity/IdentityServiceExternalLoginTests.cs` (use `IdentityTestHost`): `FindByLoginAsync` finds by (`Google`, key) and returns null otherwise; `CreateStudentWithLoginAsync` creates a Student with no password, `EmailConfirmed = true`, the given display name and language, plus the login; a duplicate e-mail or duplicate login returns a duplicate failure, not an exception; the created account is in the Student role; `AddLoginAsync` adds the login; `HasLoginAsync` reports a Google login (data-model.md ApplicationUser.Role, ApplicationUser.PasswordHash, ApplicationUser.EmailConfirmed, ApplicationUser.DisplayName, ApplicationUser.PreferredLanguage, External sign-in connection.ProviderKey)
- [X] T005 [P] Unit tests in `tests/EducationPlatform.UnitTests/Application/Identity/GoogleSignInCommandValidatorTests.cs`: `ProviderKey` required and length, `Email` required, format and length, `PreferredLanguage` only `en`/`ro`/`ru` or empty (data-model.md GoogleSignInCommand.ProviderKey, GoogleSignInCommand.Email, GoogleSignInCommand.PreferredLanguage)
- [X] T006 [P] Unit tests in `tests/EducationPlatform.UnitTests/Api/Endpoints/Identity/GoogleSignInRedirectsTests.cs`: `SafeReturnTo` keeps `/courses?page=2` and turns `https://x`, `//x`, `/\x`, control characters and over 2048 characters into `/`; `From` maps anything but `register` to `login`; `Failure(from, code)` builds `/login?google=cancelled` and `/register?google=conflict` (contracts/google-sign-in-api.md)

### Implementation for the foundation

- [X] T007 In `src/EducationPlatform.Infrastructure/DependencyInjection.cs`, change `AddAuthentication()` to `AddAuthentication(IdentityConstants.BearerScheme)` so the bearer scheme stays the default when more schemes are added (research R2). Run the existing unit and architecture tests to confirm nothing changes.
- [X] T008 In `src/EducationPlatform.Infrastructure/DependencyInjection.cs`, add `AddGoogleSignIn(this IServiceCollection, IConfiguration)`: bind `GoogleSignInOptions`; register `IExternalSignInProviders`; when configured, add the cookie scheme `IdentityConstants.ExternalScheme` (`ep_external`, `HttpOnly`, `Secure`, `SameSite=Lax`, path `/api/identity/google`, 5 minutes, no sliding) and the Google scheme (`SignInScheme` = external, `CallbackPath = /api/identity/google/callback`, `SaveTokens = false`, scopes `openid email profile`, `ClaimActions.MapJsonKey("email_verified", "email_verified")`). Leave `OnRemoteFailure` to T024 (research R2, R7, R9; data-model.md Transient state)
- [X] T009 [P] Create `IExternalSignInProviders` (`IReadOnlyList<string> Configured`) in `src/EducationPlatform.Application/Identity/Interfaces/IExternalSignInProviders.cs` and its implementation reading `GoogleSignInOptions` in `src/EducationPlatform.Infrastructure/Identity/ExternalSignInProviders.cs`
- [X] T010 Add to `src/EducationPlatform.Application/Identity/Interfaces/IIdentityService.cs` and implement with `UserManager` in `src/EducationPlatform.Infrastructure/Identity/IdentityService.cs`: `FindByLoginAsync(provider, key)`, `FindByEmailAsync(email)` if missing (returning id, active flag, display name, preferred language), `CreateStudentWithLoginAsync(email, displayName, language, provider, key)`, `AddLoginAsync(userId, provider, key)`, `HasLoginAsync(userId, provider)`. Duplicates are returned as a result, not thrown. `ProviderDisplayName` = `Google`; a created account gets the Student role (data-model.md ApplicationUser.Role; External sign-in connection.LoginProvider, External sign-in connection.ProviderKey, External sign-in connection.ProviderDisplayName; ApplicationUser.Email, ApplicationUser.PasswordHash, ApplicationUser.EmailConfirmed, ApplicationUser.DisplayName, ApplicationUser.PreferredLanguage, ApplicationUser.IsActive). Make T004 pass.
- [X] T011 [P] Create `GoogleSignInCommand`, `GoogleSignInCommandValidator`, `GoogleSignInResult` (`Tokens`, `Outcome`), `GoogleSignInOutcome` (`SignedIn`, `Created`, `Connected`) and `GoogleSignInError` (`EmailNotVerified`, `AccountDeactivated`, `AlreadyConnected`) in `src/EducationPlatform.Application/Identity/UseCases/Commands/GoogleSignIn/` (data-model.md GoogleSignInCommand.ProviderKey, GoogleSignInCommand.Email, GoogleSignInCommand.EmailVerified, GoogleSignInCommand.DisplayName, GoogleSignInCommand.PreferredLanguage, GoogleSignInResult.Outcome, GoogleSignInError). Make T005 pass.
- [X] T012 [P] Create `GoogleSignInRedirects` (failure codes `cancelled`, `unverified`, `deactivated`, `conflict`, `unavailable`, `rate-limited`; `From`, `SafeReturnTo`, `Failure`, `Complete(returnTo)` → `/auth/google/complete?returnTo=…`) and property item keys in `src/EducationPlatform.Api/Endpoints/Identity/GoogleSignInRedirects.cs` (research R7). Make T006 pass.
- [X] T013 Call `builder.Services.AddGoogleSignIn(builder.Configuration)` in `src/EducationPlatform.Api/Program.cs`
- [X] T014 [P] Frontend: add `ExternalProvider` and `ExternalProvidersResponse` to `frontend/education-platform-web/src/features/auth/types.ts` and `getExternalProviders()` (anonymous, through `api-client`) to `frontend/education-platform-web/src/features/auth/api/auth-api.ts` (contracts/ui.md Providers)
- [X] T015 [P] Frontend: export `refreshAccessToken` from `frontend/education-platform-web/src/lib/api-client.ts` without changing its behaviour (contracts/ui.md Completion page)
- [X] T016 [P] Frontend: `isGoogleSignInHost(hostname)` in `frontend/education-platform-web/src/features/auth/google-host.ts` with tests in `frontend/education-platform-web/src/features/auth/google-host.test.ts` (IPv4, `[::1]`, `::1` → false; `localhost`, `app.example.com` → true) (research R10)
- [X] T017 Frontend: `useExternalProviders()` in `frontend/education-platform-web/src/features/auth/hooks/use-external-providers.ts` (key `['auth', 'external-providers']`, `staleTime: Infinity`, one retry) (depends on T014)

**Checkpoint**: the app builds and behaves exactly as before (SC-005); Google is registered only when configured.

---

## Phase 3: User Story 1 - Create an account with Google (Priority: P1) 🎯 MVP

**Goal**: a visitor with no account presses "Continue with Google" on sign-up or sign-in and arrives signed in as
a new Student.

**Independent Test**: quickstart S1, S4.1, S4.4, S4.5 and S5.

### Tests for User Story 1

- [X] T018 [P] [US1] Handler tests in `tests/EducationPlatform.UnitTests/Application/Identity/GoogleSignInCommandHandlerTests.cs`: unverified e-mail → `EmailNotVerified` and nothing created; new e-mail → `CreateStudentWithLoginAsync` with the Google name (the e-mail when the name is empty) and the language (`en` when missing), tokens issued, outcome `Created`, no e-mail enqueued; a duplicate on create re-runs the lookup once (data-model.md ApplicationUser.DisplayName, ApplicationUser.PreferredLanguage, GoogleSignInResult.Outcome)
- [X] T019 [P] [US1] Endpoint tests in `tests/EducationPlatform.UnitTests/Api/Endpoints/Identity/GoogleSignInEndpointsTests.cs`: `GetExternalProvidersEndpoint` returns `["Google"]` or `[]`; `start` redirects with `unavailable` when not configured and challenges otherwise with `from`, `returnTo` and `language` in the properties; `complete` with no external cookie → `/login?google=cancelled`; `complete` when Google is not configured → `/login?google=unavailable` without authenticating; a validation failure (no e-mail) → `/<from>?google=cancelled`; success sets the refresh cookie, signs out the external scheme and redirects to `/auth/google/complete?returnTo=…`; `EmailNotVerified` → `/<from>?google=unverified`
- [X] T020 [P] [US1] Rate-limit test in `tests/EducationPlatform.IntegrationTests/Identity/IdentityRateLimitingTests.cs`: the 11th request in a minute to `/api/identity/google/start` gets 302 to `/login?google=rate-limited`; other identity paths still get the JSON 429
- [X] T021 [P] [US1] Vitest tests in `frontend/education-platform-web/src/features/auth/components/GoogleSignInButton.test.tsx`: hidden when providers are empty, loading, failed or the host is an IP; the link has `from`, `returnTo` and `language`; after a click it shows the working state and ignores further clicks; `pageshow` resets it
- [X] T022 [P] [US1] Vitest tests in `frontend/education-platform-web/src/pages/GoogleSignInCompletePage.test.tsx`: refreshes once (Strict Mode), then navigates to the safe `returnTo`; on failure goes to `/login?google=cancelled`
- [X] T023 [P] [US1] Vitest tests in `frontend/education-platform-web/src/features/auth/components/GoogleSignInError.test.tsx`: each known code shows its message in `role="alert"` and removes `google` from the address; an unknown code shows nothing

### Implementation for User Story 1

- [X] T024 [US1] In `AddGoogleSignIn` (`src/EducationPlatform.Infrastructure/DependencyInjection.cs`), add `OnRemoteFailure`: redirect to `/<from>?google=cancelled` (`unavailable` for a token-endpoint or user-info failure), `from` from the properties or `login`, log only the failure type, `HandleResponse()` (research R7, R11)
- [X] T025 [US1] Implement `GoogleSignInCommandHandler` in `src/EducationPlatform.Application/Identity/UseCases/Commands/GoogleSignIn/GoogleSignInCommandHandler.cs` with research R5 steps 1, 4 and 5 (unverified, create, issue tokens) and the one-time retry on duplicate; log the outcome and user id only (research R11). Make T018 pass.
- [X] T026 [P] [US1] Create `GetExternalProvidersQuery`, handler and result in `src/EducationPlatform.Application/Identity/UseCases/Queries/GetExternalProviders/`
- [X] T027 [P] [US1] Create DTOs `ExternalProvidersResponse` and `GoogleSignInStartRequest` (`From`, `ReturnTo`, `Language`) in `src/EducationPlatform.Api/Endpoints/Identity/DTO/`
- [X] T028 [US1] Create `GetExternalProvidersEndpoint` (`GET /api/identity/external-providers`, anonymous) in `src/EducationPlatform.Api/Endpoints/Identity/GetExternalProvidersEndpoint.cs`
- [X] T029 [US1] Create `GoogleSignInStartEndpoint` (`GET /api/identity/google/start`, anonymous, identity rate-limit policy): unavailable redirect when not configured; else store `from`, safe `returnTo`, `language` and `RedirectUri = /api/identity/google/complete` in `AuthenticationProperties` and challenge Google, in `src/EducationPlatform.Api/Endpoints/Identity/GoogleSignInStartEndpoint.cs`
- [X] T030 [US1] Create `GoogleSignInCompleteEndpoint` (`GET /api/identity/google/complete`, anonymous, identity rate-limit policy): if `IExternalSignInProviders` lists no Google, redirect to `/login?google=unavailable` first (the external scheme is not registered then); otherwise authenticate `IdentityConstants.ExternalScheme`, always sign it out, read `sub`, `email`, `email_verified` (`bool.TryParse`, missing = false) and `name`, send the command, map success to `RefreshTokenCookie.Issue` + redirect, each `GoogleSignInError` to its code and a validation failure to `cancelled`, in `src/EducationPlatform.Api/Endpoints/Identity/GoogleSignInCompleteEndpoint.cs` (contracts/google-sign-in-api.md complete). Make T019 pass.
- [X] T031 [US1] In `src/EducationPlatform.Api/Services/IdentityRateLimiting.cs`, make `WriteRejectionAsync` redirect (302) to `/login?google=rate-limited` for paths under `/api/identity/google/` and keep the JSON 429 elsewhere. Make T020 pass.
- [X] T032 [P] [US1] Add the `auth.google.*` keys (contracts/ui.md Translations) to `frontend/education-platform-web/src/i18n/locales/en/translation.json`, `ro/translation.json` and `ru/translation.json`
- [X] T033 [US1] Create `GoogleSignInButton` in `frontend/education-platform-web/src/features/auth/components/GoogleSignInButton.tsx` (contracts/ui.md GoogleSignInButton; Google "G" logo inline SVG). Make T021 pass.
- [X] T034 [US1] Create `GoogleSignInError` in `frontend/education-platform-web/src/features/auth/components/GoogleSignInError.tsx` (contracts/ui.md failure message). Make T023 pass.
- [X] T035 [US1] Create `GoogleSignInCompletePage` in `frontend/education-platform-web/src/pages/GoogleSignInCompletePage.tsx` and its public route `/auth/google/complete` in `frontend/education-platform-web/src/App.tsx`. Make T022 pass.
- [X] T036 [US1] Add the error message, the button and the "or" divider above the form in `frontend/education-platform-web/src/pages/RegisterPage.tsx` (`from="register"`) and `frontend/education-platform-web/src/pages/LoginPage.tsx` (`from="login"`, `returnTo` from `safeReturnTo`); the forms stay unchanged

**Checkpoint**: quickstart S1 passes; failures (S4.1, S4.4, S4.5) and button visibility (S5) behave.

---

## Phase 4: User Story 2 - Sign in with Google (Priority: P1)

**Goal**: an account already connected to Google signs in with it, lands on the page it asked for, and is refused
when deactivated.

**Independent Test**: quickstart S2 and S4.2.

### Tests for User Story 2

- [X] T037 [US2] Extend `tests/EducationPlatform.UnitTests/Application/Identity/GoogleSignInCommandHandlerTests.cs`: found by login → tokens, outcome `SignedIn`, the platform e-mail unchanged even when Google's differs; found by login but deactivated → `AccountDeactivated`, no tokens; no login, deactivated account with the same e-mail → `AccountDeactivated`, nothing created; an account in password lockout (5 wrong passwords) still signs in with Google (spec edge case "Too many attempts") (data-model.md ApplicationUser.IsActive, ApplicationUser.Email)
- [X] T038 [P] [US2] Extend `tests/EducationPlatform.UnitTests/Api/Endpoints/Identity/GoogleSignInEndpointsTests.cs`: `AccountDeactivated` → `/<from>?google=deactivated`; `returnTo` from `start` reaches the success redirect

### Implementation for User Story 2

- [X] T039 [US2] Add research R5 step 2 (find by login; deactivated check) and the deactivated check of step 3 for an e-mail match to `src/EducationPlatform.Application/Identity/UseCases/Commands/GoogleSignIn/GoogleSignInCommandHandler.cs`. Make T037 and T038 pass.

**Checkpoint**: quickstart S2 and S4.2 pass; US1 still passes.

---

## Phase 5: User Story 3 - Use Google with an existing password account (Priority: P2)

**Goal**: a verified Google e-mail that matches an existing account connects it (any role), sends one warning
e-mail, and the password keeps working.

**Independent Test**: quickstart S3 and S4.3.

### Tests for User Story 3

- [X] T040 [US3] Extend `tests/EducationPlatform.UnitTests/Application/Identity/GoogleSignInCommandHandlerTests.cs`: e-mail match with no Google login → the e-mail is enqueued **before** `AddLoginAsync`, outcome `Connected`, the role is unchanged; e-mail match that already has a Google login with another key → `AlreadyConnected`, nothing added or enqueued; a later sign-in found by login enqueues nothing
- [X] T041 [P] [US3] Integration test in `tests/EducationPlatform.IntegrationTests/Identity/IdentityServiceExternalLoginTests.cs`: an outbox message enqueued and then `AddLoginAsync` commit together (both rows present after one call; neither after a forced failure)
- [X] T042 [P] [US3] Extend `tests/EducationPlatform.UnitTests/Api/Endpoints/Identity/GoogleSignInEndpointsTests.cs`: `AlreadyConnected` → `/<from>?google=conflict`

### Implementation for User Story 3

- [X] T043 [P] [US3] Create `GoogleAccountConnectedEmail` (template `GoogleAccountConnected`; `AccountEmail`, `DisplayName`, `ConnectedAt`) in `src/EducationPlatform.Application/Identity/Emails/GoogleAccountConnectedEmail.cs`, following `CourseInvitationEmail` (data-model.md GoogleAccountConnectedEmail.AccountEmail, GoogleAccountConnectedEmail.DisplayName, GoogleAccountConnectedEmail.ConnectedAt)
- [X] T044 [P] [US3] Create the templates `src/EducationPlatform.Infrastructure/Email/Templates/GoogleAccountConnected/{en,ro,ru}.{subject,html,txt}.liquid` using the shared layout; content per contracts/ui.md Warning e-mail (no link)
- [X] T045 [US3] Add research R5 step 3 (connect: `HasLoginAsync` check → `AlreadyConnected`; enqueue `GoogleAccountConnectedEmail` in the account's language, `en` if unset, then `AddLoginAsync`) to `src/EducationPlatform.Application/Identity/UseCases/Commands/GoogleSignIn/GoogleSignInCommandHandler.cs` (data-model.md ApplicationUser.PreferredLanguage). Make T040, T041 and T042 pass.

**Checkpoint**: quickstart S3 and S4.3 pass; one e-mail per connected account (SC-006).

---

## Phase 6: Polish & Quality Gates

- [X] T046 [P] Platform: add empty `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret` to `.env.example`, and a short Google setup note (from quickstart Prerequisites) in `docs/google-sign-in.md`
- [X] T047 [P] (No change needed: `EmailTemplateSetTests` discovers every message type, so `GoogleAccountConnected` is covered automatically.) If an e-mail template catalog test lists the templates, add `GoogleAccountConnected` to it in `tests/EducationPlatform.UnitTests/` or `tests/EducationPlatform.IntegrationTests/Email/`
- [X] T048 Review the new code's logs against research R11: no e-mail address, name, `sub`, code, `state` or token in any log line
- [X] T049 Run the backend gates: `dotnet format EducationPlatform.slnx --verify-no-changes`, `dotnet build`, unit, architecture and integration tests (SC-005: existing login and register tests pass unchanged)
- [X] T050 Run the frontend gates from `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`
- [ ] T051 Walk through quickstart S1–S6 with a real Google OAuth client on `http://localhost:5173`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none.
- **Foundational (Phase 2)**: after Setup. Blocks all stories. T007 first, then T008; T010 before the handler.
- **US1 (Phase 3)**: after Foundational. It is the MVP and builds the endpoints, the SPA pages and the handler.
- **US2 (Phase 4)** and **US3 (Phase 5)**: after US1, because they extend the handler and the endpoint tests in
  the same files. Run them one after the other (US2 first, then US3).
- **Polish (Phase 6)**: after the stories you ship.

### Within Each Story

- Tests first, and they fail before the implementation.
- Application (handler, query) before Api endpoints; Api contract before the frontend mirrors it.
- Backend and frontend tasks of one story can run in parallel once Foundational is done.

### Ownership (AGENTS.md)

- **Backend agent**: T001–T013, T018–T020, T024–T031, T037–T045, T047–T049.
- **Frontend agent**: T014–T017, T021–T023, T032–T036, T050.
- **Platform agent**: T046.
- Backend publishes `contracts/google-sign-in-api.md` behaviour first; Frontend mirrors it in `types.ts` and
  `auth-api.ts`.

---

## Parallel Example: Foundational

```text
T004 IdentityServiceExternalLoginTests     T005 validator tests     T006 redirect helper tests
T009 IExternalSignInProviders              T011 command shape        T012 GoogleSignInRedirects
T014 frontend types + api                  T015 export refresh       T016 host check
```

## Parallel Example: User Story 1

```text
Backend:  T018 handler tests | T019 endpoint tests | T020 rate-limit test | T026 query | T027 DTOs
Frontend: T021 button tests  | T022 completion page tests | T023 error tests | T032 translations
```

## Parallel Example: User Story 3

```text
T041 atomic save test | T042 conflict mapping test | T043 e-mail model | T044 templates
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 1 and Phase 2.
2. Phase 3: a new visitor can sign up with Google end to end.
3. Stop and validate with quickstart S1, S4 and S5.

### Incremental Delivery

1. US1 → new accounts with Google.
2. US2 → returning Google users, deactivation, `returnTo`.
3. US3 → existing accounts connect automatically, with the warning e-mail.
4. Polish → secrets template, docs, gates, full quickstart.

## Notes

- [P] tasks touch different files and do not depend on unfinished tasks.
- Never commit the Google client id or secret; they live in User Secrets (research R8).
- No migration: `AspNetUserLogins` already exists (data-model.md).

### Implementation notes (2026-12-08)

- `GoogleSignInButton` renders the "or" divider with the button, so a page without Google shows neither. The
  start URL helper lives in `features/auth/google-host.ts` (fast-refresh lint rule).
- The handler implements research R5 steps 2 to 4 together (T025, T039, T045 land in one file).
- `IdentityService.AddLoginAsync` and `CreateStudentWithLoginAsync` clear the change tracker when they lose a race,
  so a queued warning e-mail cannot be stored by a later save.
- T051 (the walk-through with a real Google OAuth client) needs the client id and secret in User Secrets; see
  `docs/google-sign-in.md`.

