---

description: "Task list for 014 User Profiles"
---

# Tasks: User Profiles

**Input**: Design documents from `specs/014-user-profiles/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/profiles-api.md](./contracts/profiles-api.md),
[contracts/users-api.md](./contracts/users-api.md), [contracts/profiles-ui.md](./contracts/profiles-ui.md),
[quickstart.md](./quickstart.md)

**Tests**: Included, for three reasons:
- Constitution Principle VI asks for unit tests on new handlers, validators and endpoints.
- SC-001 asks for endpoint tests by name: no teacher-facing response contains an email.
- The avatar pipeline (scan, decode, resize) and the password revocation can only be trusted with tests
  against real images, storage and the database (research R15).

**Organization**: Tasks are grouped by user story in the spec's order: US1, US2, US3 (all P1). US2 and
US3 share `GET /api/users/{id}/profile`: US2 builds it with the full view, US3 adds the limited view.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: The user story the task belongs to (US1–US3)
- Short forms below: `domain/` is `src/EducationPlatform.Domain/`, `app/` is
  `src/EducationPlatform.Application/`, `infra/` is `src/EducationPlatform.Infrastructure/`, `api/` is
  `src/EducationPlatform.Api/`, `web/` is `frontend/education-platform-web/src/`, `unit/` is
  `tests/EducationPlatform.UnitTests/`, `integ/` is `tests/EducationPlatform.IntegrationTests/`.
- Owners (AGENTS.md): Backend for `src/` and `tests/`, Frontend for `web/`. No Platform work (plan.md).

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddUserProfiles --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
docker compose up -d postgres redis rustfs clamav mailpit
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```

---

## Phase 1: Setup

**Purpose**: A green baseline and the approved dependency (plan.md Complexity Tracking).

- [X] T001 Confirm the baseline: `dotnet build EducationPlatform.slnx`, unit, architecture and integration tests, and `npm run lint`, `npm run test`, `npm run build` in `frontend/education-platform-web`; record the test counts
- [X] T002 Add `SkiaSharp` 3.x and `SkiaSharp.NativeAssets.Linux.NoDependencies` (same version) to `infra/EducationPlatform.Infrastructure.csproj` (research R4); no other NuGet or npm package
- [X] T003 Confirm the architecture tests still pass with the Skia reference in Infrastructure only (`tests/EducationPlatform.ArchitectureTests`), and that `SKCodec` loads on the dev machine with a one-line check in a throwaway test you then delete

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The new columns, the profile store, avatar URLs and the shared `Avatar` component that every
story needs.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Tests

- [X] T004 [P] Unit tests for `StorageKeys.AvatarOriginal` and `StorageKeys.Avatar` (data-model.md "Storage keys": server-built, never from a file name, empty IDs refused) in `unit/Application/Common/Storage/StorageKeysTests.cs`
- [X] T005 [P] Unit tests for `AvatarUrls.For` (null key → null; a key → `IFileStorage.GetStreamUrl(key, "image/webp", AvatarLinkMinutes)`) and for the `ProfileOptions` validator (every value positive: data-model.md `ProfileOptions.AvatarMaxBytes`, `ProfileOptions.AvatarMaxPixels`, `ProfileOptions.AvatarSize`, `ProfileOptions.AvatarLinkMinutes` and `ProfileOptions.PendingRescanAfterMinutes`) in `unit/Application/Profiles/AvatarUrlsTests.cs` and `unit/Infrastructure/Profiles/ProfileOptionsValidatorTests.cs`
- [X] T006 [P] Integration tests for `UserProfileStore` against PostgreSQL: `GetAsync`, `GetLimitedAsync` (selects only the four limited columns), `UpdateDetailsAsync` (data-model.md `ApplicationUser.Bio` and `ApplicationUser.PreferredLanguage` round trip, a missing user → false), the avatar methods and every invariant of data-model.md "ApplicationUser" (`ApplicationUser.AvatarKey`, `ApplicationUser.PendingAvatarKey`, `ApplicationUser.AvatarScanStatus`), `CompleteAvatarAsync` with a stale pending key throws `ConcurrencyConflictException`, each write changes `ConcurrencyStamp`, `GetStalePendingAsync`, and `GetLimitedAsync` returning an inactive user (it doesn't filter on `IsActive`, spec Edge Cases), in `integ/Profiles/UserProfileStoreTests.cs`
- [X] T007 [P] Integration test that the migration gives existing users data-model.md `ApplicationUser.CreatedAt` equal to the migration time and leaves the other new columns null, that the column has no default afterwards, and that the check constraints refuse a data-model.md `ApplicationUser.PreferredLanguage` of `de` and a data-model.md `ApplicationUser.AvatarScanStatus` of 4, in `integ/Persistence/AddUserProfilesMigrationTests.cs`

### Implementation

- [X] T008 [P] Add `AvatarScanStatus` (`Pending = 1`, `Clean = 2`, `Rejected = 3`) in `domain/Enums/AvatarScanStatus.cs` (data-model.md "AvatarScanStatus")
- [X] T009 [P] Add `AvatarOriginal(userId, uploadId)` and `Avatar(userId, uploadId)` to `app/Common/Storage/StorageKeys.cs` (data-model.md "Storage keys")
- [X] T010 [P] Add `ProfileRules` (`MaxBioLength = 500`, the languages from `EmailLanguages.All`, the allowed avatar extensions) in `app/Profiles/ProfileRules.cs` and `ProfileOptions` (section `Profiles`: data-model.md `ProfileOptions.AvatarMaxBytes`, `ProfileOptions.AvatarMaxPixels`, `ProfileOptions.AvatarSize`, `ProfileOptions.AvatarLinkMinutes` and `ProfileOptions.PendingRescanAfterMinutes`) in `app/Profiles/Services/ProfileOptions.cs`, with its validator in `infra/Profiles/ProfileOptionsValidator.cs`
- [X] T011 [P] Add the read models `UserProfile`, `LimitedUserProfile` and `AvatarState` in `app/Profiles/Models/` (data-model.md "Read models"; `LimitedUserProfile` has only `Id`, `DisplayName`, `AvatarKey`, `Bio`) and declare `IUserProfileStore` in `app/Profiles/Interfaces/IUserProfileStore.cs` (data-model.md "Interfaces") (depends on T008)
- [X] T012 Add the six properties to `infra/Identity/ApplicationUser.cs`: data-model.md `ApplicationUser.Bio`, `ApplicationUser.PreferredLanguage`, `ApplicationUser.CreatedAt`, `ApplicationUser.AvatarKey`, `ApplicationUser.PendingAvatarKey` and `ApplicationUser.AvatarScanStatus` (depends on T008)
- [X] T013 Map the new columns in `infra/Persistence/Configurations/ApplicationUserConfiguration.cs`: lengths and nullability of data-model.md `ApplicationUser.Bio`, `ApplicationUser.PreferredLanguage`, `ApplicationUser.AvatarKey` and `ApplicationUser.PendingAvatarKey`; data-model.md `ApplicationUser.AvatarScanStatus` as `int`; data-model.md `ApplicationUser.CreatedAt` required; the check constraints `CK_AspNetUsers_PreferredLanguage` and `CK_AspNetUsers_AvatarScanStatus` (depends on T012)
- [X] T014 Create migration `AddUserProfiles` in `infra/Persistence/Migrations/` (research R9): add data-model.md `ApplicationUser.CreatedAt` with `defaultValueSql: "now()"`, then `AlterColumn` to drop the default in the same `Up`; check `Down` drops everything it added (depends on T013)
- [X] T015 Implement `UserProfileStore` over `EducationPlatformDbContext` in `infra/Identity/UserProfileStore.cs`: one method per change (data-model.md "Interfaces"), each setting a new `ConcurrencyStamp`; `CompleteAvatarAsync` and `RejectAvatarAsync` act only when data-model.md `ApplicationUser.PendingAvatarKey` still equals the given key; map `DbUpdateConcurrencyException` to `ConcurrencyConflictException` (research R1) (depends on T011, T013)
- [X] T016 [P] Add `AvatarUrls` in `app/Profiles/Services/AvatarUrls.cs` (research R5) (depends on T010)
- [X] T017 Set data-model.md `ApplicationUser.CreatedAt` from `TimeProvider` in `IdentityService.CreateStudentAsync` (`infra/Identity/IdentityService.cs`) and for created users in `infra/Identity/IdentitySeeder.cs`; extend `UserAccount` (`app/Identity/DTO/UserAccount.cs`) with `AvatarKey`, `CreatedAt` and `PreferredLanguage` and fill them in `FindByIdAsync` and `ListAsync` (data-model.md "Changed Application records") (depends on T012)
- [X] T018 Register `IUserProfileStore`, `AvatarUrls` and `ProfileOptions` (bound to `Profiles`, validated on start) in `infra/DependencyInjection.cs`; add the `Profiles` defaults to `api/appsettings.json` (depends on T010, T015, T016)
- [X] T019 [P] Add `<Avatar name avatarUrl size />` with the initials fallback and `onError` fallback (contracts/profiles-ui.md "Shared") in `web/components/ui/Avatar.tsx`, with `web/components/ui/Avatar.test.tsx` (initials of one and two words, image shown, image error → initials)
- [X] T020 [P] Add `web/features/profiles/types.ts` (`MyProfile`, `UpdateMyProfileRequest`, `AvatarStatus`, `FullUserProfile`, `LimitedUserProfile` discriminated by `view`) matching contracts/profiles-api.md, and `avatarUrl` and `preferredLanguage` to `CurrentUser` in `web/features/auth/types.ts` (contracts/users-api.md)

**Checkpoint**: build, unit, architecture tests and T006–T007 pass; the migration applies locally.

---

## Phase 3: User Story 1 - Edit my profile (Priority: P1) 🎯 MVP

**Goal**: Any user changes their display name, bio, language, avatar and password on `/settings`; the
language reaches the UI and their emails.

**Independent Test**: quickstart scenarios 1–11: change the language to ro and upload an avatar on
`/settings`; the UI switches to Romanian, the avatar appears in the top bar, and the next email is in
Romanian.

### Tests for User Story 1

- [X] T021 [P] [US1] Handler and validator tests for `GetMyProfile` (success, `NotFound`) and `UpdateMyProfile` (success trims and stores; data-model.md `ApplicationUser.Bio` empty → null and the 501-character limit; data-model.md `ApplicationUser.PreferredLanguage` null, en, ro, ru accepted and `de` refused; display name 1–256 after trimming; `NotFound`) in `unit/Application/Profiles/GetMyProfileQueryHandlerTests.cs`, `UpdateMyProfileCommandHandlerTests.cs` and `UpdateMyProfileCommandValidatorTests.cs`
- [X] T022 [P] [US1] Tests for `AvatarImageType` (JPEG, PNG, WebP magic bytes; mismatch; unknown extension; empty) in `unit/Application/Profiles/AvatarImageTypeTests.cs`
- [X] T023 [P] [US1] Handler tests for `UploadMyAvatar` (success stores the original under `StorageKeys.AvatarOriginal`, starts the upload and enqueues `ProcessAvatarUploadJob` in one transaction, and queues the previous pending original for deletion; each `Error`: `EmptyFile`, `TooLarge`, `TypeNotAllowed`, `ContentMismatch`, `NotFound`; a failed save deletes the stored original) and `RemoveMyAvatar` (clears data-model.md `ApplicationUser.AvatarKey`, `ApplicationUser.PendingAvatarKey` and `ApplicationUser.AvatarScanStatus`, enqueues `DeleteStoredFileJob` per key that was set, no avatar is still success) in `unit/Application/Profiles/UploadMyAvatarCommandHandlerTests.cs` and `RemoveMyAvatarCommandHandlerTests.cs`
- [X] T024 [P] [US1] Job tests for `ProcessAvatarUploadJobHandler` (research R3): stale upload deletes its original and stops; scanner unavailable rethrows; infected → `RejectAvatarAsync`, original deleted, signature logged only; processor rejection (`Unreadable`, `FormatMismatch`, `TooLarge`) → rejected; clean → WebP stored under `StorageKeys.Avatar`, `CompleteAvatarAsync`, original and previous avatar deleted; `ConcurrencyConflictException` on complete deletes the new file; and `RescanPendingAvatarsJob` re-enqueues stale pending uploads, in `unit/Application/Profiles/ProcessAvatarUploadJobHandlerTests.cs` and `RescanPendingAvatarsJobTests.cs`
- [X] T025 [P] [US1] Tests for `SkiaAvatarImageProcessor` with images generated in the test: JPEG, PNG and WebP become a 256×256 WebP; a landscape image is center-cropped; an EXIF orientation 6 JPEG comes out upright; the output has no EXIF; a header over `AvatarMaxPixels` is `TooLarge` before decoding; a truncated file is `Unreadable`; a PNG declared as JPEG is `FormatMismatch`, in `unit/Infrastructure/Images/SkiaAvatarImageProcessorTests.cs`
- [X] T026 [P] [US1] Handler and validator tests for `ChangeMyPassword` (research R7): `Changed` revokes all refresh tokens and issues a new pair; `WrongPassword`, `Rejected` and `NotFound` map to their `Error` values and revoke nothing; the validator applies `MustBeAValidPassword` and refuses new = current, in `unit/Application/Profiles/ChangeMyPasswordCommandHandlerTests.cs` and `ChangeMyPasswordCommandValidatorTests.cs`
- [X] T027 [P] [US1] Integration tests in `integ/Identity/ChangePasswordTests.cs`: `IdentityService.ChangePasswordAsync` changes the hash and the security stamp; a wrong current password changes nothing and doesn't count toward lockout; `AuthTokenService.RevokeAllAsync` revokes every token, an old refresh token is then refused and the new one works
- [X] T028 [P] [US1] Endpoint tests for the five `/api/me/*` endpoints (policy `AuthenticatedUser`, every `Error` → status of contracts/profiles-api.md, 202 body of the upload, 413 from `Content-Length` over 2 MB + 64 KB, the refresh cookie set on a password change, the `IdentityRateLimiting` policy on the password endpoint) in `unit/Api/Endpoints/Profiles/`
- [X] T029 [P] [US1] Tests that `GetCurrentUser` returns `avatarUrl` and `preferredLanguage` (`unit/Application/Identity/GetCurrentUserQueryHandlerTests.cs`), that registration stores a valid `preferredLanguage` and refuses others (`unit/Application/Identity/RegisterCommandValidatorTests.cs`), and that `RecipientDirectory` returns data-model.md `ApplicationUser.PreferredLanguage` as `Recipient.PreferredLanguage` (`integ/Notifications/RecipientDirectoryTests.cs`)

### Implementation for User Story 1

- [X] T030 [P] [US1] Use case `GetMyProfile` (Query, Handler, Result, Error `NotFound`) in `app/Profiles/UseCases/Queries/GetMyProfile/`, returning `UserProfile` plus the avatar status (depends on T015)
- [X] T031 [P] [US1] Use case `UpdateMyProfile` (Command, Validator, Handler, Result, Error `NotFound`) in `app/Profiles/UseCases/Commands/UpdateMyProfile/`: validator per data-model.md `ApplicationUser.Bio` and `ApplicationUser.PreferredLanguage` and `IdentityRules.MaxDisplayNameLength`; trims, stores empty bio as null (research R11) (depends on T015)
- [X] T032 [P] [US1] Add `AvatarImageType` (sniff and map extension → type, reusing 012's magic bytes for jpg, jpeg, png, webp) in `app/Profiles/Services/AvatarImageType.cs`, and declare `IAvatarImageProcessor` with `AvatarImageResult` in `app/Profiles/Interfaces/IAvatarImageProcessor.cs` (data-model.md "Interfaces")
- [X] T033 [US1] Use case `UploadMyAvatar` in `app/Profiles/UseCases/Commands/UploadMyAvatar/` (research R2): size ≤ `AvatarMaxBytes`, type check, store the original, `StartAvatarUploadAsync` + enqueue `ProcessAvatarUploadJob` + save in one transaction, queue the previous pending original's deletion, delete the stored original when the save fails (depends on T009, T015, T032)
- [X] T034 [P] [US1] Use case `RemoveMyAvatar` in `app/Profiles/UseCases/Commands/RemoveMyAvatar/` (research R14), reusing 012's `DeleteStoredFileJob` (depends on T015)
- [X] T035 [US1] Implement `SkiaAvatarImageProcessor` in `infra/Images/SkiaAvatarImageProcessor.cs` (research R4): `SKCodec` header and format check, `AvatarMaxPixels` guard before decode, EXIF orientation, center crop, resize to `AvatarSize` with high-quality sampling, WebP quality 85 (depends on T002, T032)
- [X] T036 [US1] Add `ProcessAvatarUploadJob(UserId, UploadId)` and its handler in `app/Profiles/Jobs/` (research R3), and the recurring `RescanPendingAvatarsJob` (every 15 minutes, `PendingRescanAfterMinutes`) in `app/Profiles/Jobs/RescanPendingAvatarsJob.cs`; register the job with maxAttempts 10, the recurring job, and `IAvatarImageProcessor` in `infra/DependencyInjection.cs` (depends on T015, T033, T035)
- [X] T037 [US1] Add `ChangePasswordAsync` returning `PasswordChangeOutcome` to `app/Identity/Interfaces/IIdentityService.cs` and `app/Identity/DTO/PasswordChangeOutcome.cs`, implemented with `UserManager.ChangePasswordAsync` in `infra/Identity/IdentityService.cs`; add `RevokeAllAsync(userId)` to `app/Identity/Interfaces/IAuthTokenService.cs` and `infra/Identity/AuthTokenService.cs` (one `ExecuteUpdateAsync`)
- [X] T038 [US1] Use case `ChangeMyPassword` (Command, Validator, Handler, Result with the new `AuthTokens`, Error `WrongPassword`, `Rejected` with messages, `NotFound`) in `app/Profiles/UseCases/Commands/ChangeMyPassword/`; never log the passwords (depends on T037)
- [X] T039 [US1] Add `avatarUrl` and `preferredLanguage` to `GET /api/users/me`: `GetCurrentUser` result and `api/Endpoints/Users/DTO/CurrentUserResponse.cs` (contracts/users-api.md) (depends on T016, T017)
- [X] T040 [US1] Read data-model.md `ApplicationUser.PreferredLanguage` into `Recipient.PreferredLanguage` in `infra/Notifications/RecipientDirectory.cs` and update the comment in `app/Notifications/Recipient.cs`; add the optional `preferredLanguage` to registration (`app/Identity/UseCases/Commands/Register/`, `IIdentityService.CreateStudentAsync`, `api/Endpoints/Identity/DTO/RegisterRequest.cs`) (research R8) (depends on T012)
- [X] T041 [US1] Endpoints in `api/Endpoints/Profiles/` with DTOs in `DTO/`: `GetMyProfileEndpoint`, `UpdateMyProfileEndpoint`, `UploadMyAvatarEndpoint` (`AllowFileUploads`, `RequestSizeLimit` and the 413 filter as in 012), `RemoveMyAvatarEndpoint`, `ChangeMyPasswordEndpoint` (`IdentityRateLimiting`, `RefreshTokenCookie.Issue`, 204); map every `Error` per contracts/profiles-api.md (depends on T030, T031, T033, T034, T038)
- [X] T042 [P] [US1] Add `web/features/profiles/api/profile-api.ts` (the five `/api/me/*` calls through `api-client`; the avatar upload as `FormData`) and the hooks `useMyProfile` (polls every 2 s while `avatarStatus === 'Pending'`, stops after 2 minutes), `useUpdateMyProfile`, `useUploadAvatar`, `useRemoveAvatar`, `useChangePassword` in `web/features/profiles/hooks/`; invalidate the current-user query after profile and avatar changes (depends on T020)
- [X] T043 [US1] Add `ProfileForm`, `AvatarEditor` and `PasswordForm` in `web/features/profiles/components/` (contracts/profiles-ui.md "/settings": read-only email and date, `CharacterCounter` for the bio, client-side 2 MB and extension checks, Pending and Rejected states, Remove with `ConfirmDialog`, password rules and confirm field, toasts), with tests for validation, the pending → clean and pending → rejected flows and the password form in `web/features/profiles/components/*.test.tsx` (depends on T019, T042)
- [X] T044 [US1] Rework `web/pages/SettingsPage.tsx` into the four sections of contracts/profiles-ui.md (Profile, Avatar, Password, Notifications) (depends on T043)
- [X] T045 [US1] Add `web/i18n/language-sync.ts` (research R8: apply `preferredLanguage` once per sign-in; else saved choice, else browser language, else `en`), call it from the app shell, change the `lng` fallback in `web/i18n/index.ts` to the browser language; make the `AppHeader` language picker save the choice with `PUT /api/me/profile` for signed-in users and show `<Avatar>` next to the name in `web/components/layout/AppHeader.tsx`; send `preferredLanguage` from the registration page in `web/pages/RegisterPage.tsx` and `web/features/auth/hooks/use-register.ts`, with `preferredLanguage` on `RegisterRequest` in `web/features/auth/types.ts`; tests in `web/i18n/language-sync.test.ts` (depends on T019, T042)
- [X] T046 [US1] Add the `profile.*` and `settings.*` keys (contracts/profiles-ui.md "States" and every label) to `web/i18n/locales/{en,ro,ru}/translation.json`

**Checkpoint**: US1 works on its own: quickstart scenarios 1–11.

---

## Phase 4: User Story 2 - Admin views a student (Priority: P1)

**Goal**: An Admin finds any user on `/users`, opens their full profile with every enrollment, and acts
on it.

**Independent Test**: quickstart scenarios 12–14: as the Admin, open a student's profile, see three
enrollments with statuses, remove them from one course and lift the block again, in under a minute.

### Tests for User Story 2

- [X] T047 [P] [US2] Handler tests for `GetUserProfile` full view: self → Full; Admin → Full for any user; Admin + Teacher → Full; a student caller for another user → `NotFound`; a missing user → `NotFound`, in `unit/Application/Profiles/GetUserProfileQueryHandlerTests.cs`
- [X] T048 [P] [US2] Endpoint tests: `GetUserProfileEndpoint` (policy `AuthenticatedUser`, Full → `UserProfileResponse` with `view: "Full"`, `NotFound` → 404) in `unit/Api/Endpoints/Profiles/GetUserProfileEndpointTests.cs`; `UserResponse` has `displayName` (FR-009), `avatarUrl` and `createdAt` in `unit/Api/Endpoints/Users/GetUserEndpointTests.cs` and `ListUsersEndpointTests.cs`; `MyEnrollmentResponse` has `isBlocked` in `unit/Api/Endpoints/Enrollments/GetStudentEnrollmentsEndpointTests.cs`

### Implementation for User Story 2

- [X] T049 [US2] Use case `GetUserProfile` (Query, Validator, Handler, Result with `View` and either `UserProfile` or `LimitedUserProfile`, Error `NotFound`) in `app/Profiles/UseCases/Queries/GetUserProfile/`, with the self and Admin rules of research R6; the teacher branch returns `NotFound` until T057 (depends on T015)
- [X] T050 [US2] `GetUserProfileEndpoint` (`GET /api/users/{id:guid}/profile`) and `DTO/UserProfileResponse.cs` in `api/Endpoints/Profiles/` (contracts/profiles-api.md) (depends on T049)
- [X] T051 [P] [US2] Add `avatarUrl` and `createdAt` to `api/Endpoints/Users/DTO/UserResponse.cs` (built with `AvatarUrls`) and `isBlocked` to `api/Endpoints/Enrollments/DTO/MyEnrollmentResponse.cs` (contracts/users-api.md) (depends on T016, T017)
- [X] T052 [P] [US2] Extend `web/features/users/` for the Admin list: `listUsers`, `updateUserRoles`, `updateUserStatus`, `unlockUser` in `api/users-api.ts`, types in `types.ts`, hooks `useUsers(params)` and the three mutations in `hooks/`; add `getUserProfile` and `useUserProfile(id)`, `useUserEnrollments(id, page)` to `web/features/profiles/` (depends on T020)
- [X] T053 [US2] Add `web/pages/UsersPage.tsx` (contracts/profiles-ui.md "/users": debounced search, role and status filters, paged table with `<Avatar>`) behind `RoleProtectedRoute` for Admin in `web/App.tsx`, and a Users sidebar entry for Admins in `web/components/layout/navigation.ts` (depends on T019, T052)
- [X] T054 [US2] Add `web/pages/UserProfilePage.tsx` and `ProfileHeader`, `EnrollmentHistory`, `ProfileActions` in `web/features/profiles/components/` (contracts/profiles-ui.md "/users/:id": full header, Admin role/status/unlock actions, enrollment table with Remove (`DELETE /api/courses/{id}/enrollments/{studentId}`) and Lift block (`POST …/unblock`) row actions, 404 state), the `/users/:id` route for Admin and Teacher in `web/App.tsx`, the `users.*` keys in en/ro/ru, and tests for the full view and the row actions (depends on T052)

**Checkpoint**: US2 works on its own: quickstart scenarios 12–14.

---

## Phase 5: User Story 3 - Teacher views a student (Priority: P1)

**Goal**: A teacher opens a student from their roster and sees name, avatar, bio and all enrollments,
never an email; unlinked users are 404.

**Independent Test**: quickstart scenarios 15–17: as a teacher, open a student from your roster; you see
their name, avatar, bio and all their courses, but no email.

### Tests for User Story 3

- [X] T055 [P] [US3] Handler tests for the limited branch of `GetUserProfile`: a teacher linked through an Active, Withdrawn or removed enrollment → Limited via `GetLimitedAsync`; a deactivated student linked to the teacher → Limited (spec Edge Cases); unlinked student, another teacher, or a missing user → `NotFound`; the handler never calls `GetAsync` for a teacher, in `unit/Application/Profiles/GetUserProfileQueryHandlerTests.cs`
- [X] T056 [P] [US3] SC-001 endpoint tests: for a teacher caller, serialize the responses of `GET /api/users/{id}/profile`, `GET /api/users/{id}/enrollments`, `GET /api/courses/{id}/enrollments` and `GET /api/students` and assert there is no `email` property and no `@`, in `unit/Api/Endpoints/Profiles/TeacherResponsesHaveNoEmailTests.cs`; and a test that `LimitedUserProfileResponse` declares no email, language, date, role or status property

### Implementation for User Story 3

- [X] T057 [US3] Add the teacher branch to `GetUserProfileQueryHandler` using `IEnrollmentRepository.IsStudentLinkedToTeacherAsync` and `IUserProfileStore.GetLimitedAsync` (research R6), and `DTO/LimitedUserProfileResponse.cs` with `view: "Limited"` mapped in `GetUserProfileEndpoint` (depends on T049, T050)
- [X] T058 [US3] Add `AvatarKey` to `CourseRosterEntry` (`app/Enrollments/DTO/CourseRosterEntry.cs`, data-model.md "Changed Application records") and select data-model.md `ApplicationUser.AvatarKey` in `GetRosterAsync` (`infra/Persistence/Repositories/EnrollmentRepository.cs`); add `avatarUrl` to `api/Endpoints/Enrollments/DTO/CourseRosterEntryResponse.cs` (depends on T016)
- [X] T059 [US3] Show `<Avatar>` and link each name to `/users/{studentId}` in `web/features/enrollments/components/StudentsTab.tsx`; update its types for `avatarUrl` (depends on T019)
- [X] T060 [US3] Make `UserProfilePage` render the limited view (no email area at all) and the teacher actions. The page loads the teacher's courses with `GET /api/courses` (teachers get only their own); Remove shows on a row only when its `courseId` is one of them and the enrollment is Active. "Invite to another course" offers a picker of the teacher's own `Published` courses, without those the student has an Active enrollment in, sends `POST /api/courses/{id}/invitations` with `studentIds` and shows the 008 outcome; a 409 `CourseStarted` shows "This course has already started" and leaves the picker open (research R12), in `web/features/profiles/components/ProfileActions.tsx`; tests for the limited view (no email field) and the invite flow; keys in en/ro/ru (depends on T054)

**Checkpoint**: All three stories work: quickstart scenarios 15–19.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T061 [P] Add an "Avatars" section to `docs/storage-and-scanning.md` (Platform): the key layout, scan-then-resize, signed URLs, the 15-minute sweep, and the `Profiles` settings (data-model.md "Settings")
- [X] T062 [P] Update `specs/005-identity-users/spec.md`: Gap 2 (empty display names can now be fixed on `/settings`), Gap 10 (display name is returned; pinned by T048), Gap 11 (admin user pages and profile page built in 014)
- [X] T063 Run `dotnet format EducationPlatform.slnx` (normalize line endings of new files with `dotnet format whitespace EducationPlatform.slnx`), then the quality gates: build, unit, architecture and integration tests; `npm run lint`, `npm run test`, `npm run build`
- [X] T064 Run [quickstart.md](./quickstart.md) scenarios 1–19 and record results, deviations and anything not verified in an "Implementation Notes" section of `specs/014-user-profiles/spec.md`

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)** → **Foundational (Phase 2)** → user stories.
- **US1 (Phase 3)** needs Phase 2 only.
- **US2 (Phase 4)** needs Phase 2 only; it can run in parallel with US1.
- **US3 (Phase 5)** needs US2's `GetUserProfile` handler and endpoint (T049, T050) and `UserProfilePage`
  (T054); T058–T059 need only Phase 2.
- **Polish (Phase 6)** after the stories you ship.

### Within each story

- Tests first and failing, then Application use cases, then Infrastructure, then endpoints, then the UI.
- Backend endpoint shapes (contracts/) before the matching frontend API module.

### Story completion order

```text
Phase 1 → Phase 2 ─┬─▶ US1 (Phase 3) ───────────────┐
                   └─▶ US2 (Phase 4) ─▶ US3 (Phase 5)┴─▶ Phase 6
```

## Parallel Examples

### Phase 2

```text
T004, T005, T006, T007 (tests) together; T008, T009, T010, T019, T020 together.
```

### User Story 1

```text
Tests:          T021, T022, T023, T024, T025, T026, T027, T028, T029
Use cases:      T030, T031, T032, T034 (T033 after T032)
Infrastructure: T035 and T037 alongside the use cases
Frontend:       T042 as soon as contracts/profiles-api.md is fixed; T043–T046 after it
```

### User Story 2

```text
T047, T048 (tests); T051 and T052 alongside T049–T050.
```

### User Story 3

```text
T055, T056 (tests); T058 and T059 alongside T057.
```

## Implementation Strategy

### MVP first (User Story 1)

1. Phases 1–2.
2. Phase 3 (US1): every user can fix their name, language, avatar and password. Validate with quickstart
   scenarios 1–11, including the Romanian email (SC-002).
3. Stop and demo.

### Incremental delivery

1. US1 → self-service profile, language in emails.
2. US2 → Admin user list and full profiles with removal and lift block (SC-003).
3. US3 → teacher's limited view and invitations (SC-001).
4. Polish: docs, 005 gaps, quality gates, quickstart.

### Notes

- Never log passwords, signed URLs or malware signatures shown to users (the signature goes to the log
  only, research R3).
- Don't change `specs/*/checklists/`.
- Commit only when asked.
