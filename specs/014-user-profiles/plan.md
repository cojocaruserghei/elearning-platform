# Implementation Plan: User Profiles

**Branch**: `014-user-profiles` (not created yet; work continues on `develop`) | **Date**: 2026-12-06 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/014-user-profiles/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

Every user gets a profile they manage on `/settings`, Admins get a user list and a full profile page, and
teachers get a limited profile of the students linked to their courses, without any email.

- **Data**: `AspNetUsers` gains `Bio`, `PreferredLanguage`, `CreatedAt`, `AvatarKey`, `PendingAvatarKey`
  and `AvatarScanStatus` (research R1). Application reaches them through a new `IUserProfileStore`, never
  through `UserManager` in endpoints (FR-007).
- **Self-service**: `GET`/`PUT /api/me/profile`, `PUT`/`DELETE /api/me/avatar`, `POST /api/me/password`
  (R2, R7). A password change rotates the security stamp, revokes every refresh token, and gives the
  current session a new refresh cookie.
- **Avatars**: the upload is checked by magic bytes and stored as a pending original; a job scans it with
  ClamAV, then decodes, crops and re-encodes it to a 256×256 WebP with SkiaSharp (R3, R4). Until then the
  old avatar or initials stay. Avatars are served through 1-hour signed storage URLs (R5).
- **Viewing others**: `GET /api/users/{id}/profile` returns a full view to Admins and a limited view to a
  teacher linked to the student; everyone else gets 404 (R6). The two views are separate response types,
  so the limited one can't carry an email (SC-001). `GET /api/users/{id}/enrollments` (002) is reused.
- **Language**: stored per user, applied to the UI after sign-in and used by 009/011 emails (R8).
- **Frontend**: `/settings` sections, `/users` (Admin), `/users/:id` (Admin and Teacher), a shared
  `Avatar` component in the top bar, the user list, the profile and the course roster (R12, R13).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, ASP.NET Identity, FastEndpoints 9, MediatR 15, FluentValidation 12,
EF Core 11 + Npgsql, Hangfire (015 jobs), `AWSSDK.S3` and `Azure.Storage.Blobs` (012 `IFileStorage`),
ClamAV through `IMalwareScanner` (012); frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5,
React Router 7, i18next.
**New dependencies**: NuGet `SkiaSharp` and `SkiaSharp.NativeAssets.Linux.NoDependencies` in
Infrastructure, for decoding and resizing avatars (R4). No new npm package.

**Storage**: PostgreSQL 17 (`AspNetUsers` columns); the 012 bucket for avatars under
`users/{userId}/avatars/`, not counted in any course quota.

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`), Testcontainers integration tests
(PostgreSQL, RustFS, ClamAV where 012 already uses it), NetArchTest; Vitest for the frontend; a manual
run through [quickstart.md](./quickstart.md).

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**:
- **Domain**: `AvatarScanStatus` enum only. The profile lives on `ApplicationUser`, which is an
  Infrastructure Identity type (see Complexity Tracking).
- **Application**: new `Profiles/` feature (store interface, read models, rules, six use cases, the avatar
  job and sweep, `AvatarUrls`); `IIdentityService.ChangePasswordAsync`; `IAuthTokenService.RevokeAllAsync`;
  `UserAccount` and `CourseRosterEntry` gain the avatar key; `GetCurrentUser` gains language and avatar.
- **Infrastructure**: `ApplicationUser` fields, `UserProfileStore`, `SkiaAvatarImageProcessor`,
  `IdentityService` and `AuthTokenService` additions, `RecipientDirectory` (language), seeder and
  registration set `CreatedAt`, EF configuration, migration `AddUserProfiles`, job registrations.
- **Api**: `Endpoints/Profiles/` (six endpoints with `DTO/`); additive fields on `GET /api/users/me`,
  `GET /api/users`, `GET /api/users/{id}` and the course roster.
- **Web**: `features/profiles`, `features/users` (Admin list), `components/ui/Avatar.tsx`, `SettingsPage`
  sections, `UsersPage`, `UserProfilePage`, top bar, i18n language sync, roster avatars, translations.
- **Platform**: none. Storage, ClamAV and Hangfire already run from 012 and 015.

**Schema change**: Yes. Migration `AddUserProfiles`: six nullable or defaulted columns on `AspNetUsers`
and two check constraints. See [data-model.md](./data-model.md).

**Performance Goals**:
- SC-003: an Admin finds a student and removes them from a course in under a minute: `/users` searches by
  name or email (existing index-free `ILIKE` on a small table), the profile lists enrollments with a
  Remove action in place.
- An avatar is ready within seconds of the upload: one ClamAV scan of ≤ 2 MB and one Skia resize.
- Signing avatar URLs is local HMAC work: a 100-row roster page signs at most 100 URLs per request.

**Constraints**:
- No teacher-facing response contains an email (FR-005, SC-001).
- Avatars: JPEG, PNG or WebP, ≤ 2 MB, ≤ 4096×4096 pixels, scanned before decoding (FR-006, R3, R4).
- A failed scan never replaces the current avatar; the scanner failing keeps the upload Pending (fail
  closed, 012 R6).
- Access tokens are stateless and live 15 minutes, so a password change ends other sessions at their next
  refresh, within 15 minutes (R7).

**Scale/Scope**: Hundreds to a few thousand users; one avatar per user; profile reads on page load only.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**:
  - `IUserProfileStore`, `IAvatarImageProcessor` and the read models live in Application and use only BCL
    types and Application records. `ApplicationUser`, `UserManager` and SkiaSharp stay in Infrastructure.
  - The avatar job and the use cases see bytes and keys, never an SKBitmap or an Identity type.
- [x] **II. Domain**: no new Domain entity. `ApplicationUser` stays an Identity class in Infrastructure,
  as 005 left it; its profile rules (bio length, language set, avatar state changes) are enforced in one
  place, `UserProfileStore`, through methods named after each change, not by setting properties from
  handlers. Justified in Complexity Tracking.
- [x] **III. Use cases**: one folder per use case under `Application/Profiles/UseCases/`
  (`GetMyProfile`, `UpdateMyProfile`, `UploadMyAvatar`, `RemoveMyAvatar`, `ChangeMyPassword`,
  `GetUserProfile`), each with Result and Error. Jobs follow the 015 `IJob`/`IJobHandler` pattern.
  `TimeProvider` and `ICurrentUser` are injected.
- [x] **IV. Endpoints**: one class per action in `Api/Endpoints/Profiles/`, DTOs in `DTO/`; all use
  `AuthenticatedUser`, and the access rules (self, Admin, linked teacher) are in the handlers. Every
  `Error` value is mapped ([contracts/profiles-api.md](./contracts/profiles-api.md)).
- [x] **V. Persistence**: `ApplicationUserConfiguration` gains the columns; `UserProfileStore` implements
  the Application interface; migration `AddUserProfiles`.
- [x] **VI. Tests**: unit tests for every handler, validator and error, the endpoints (including an
  "no email in teacher responses" test per endpoint, SC-001), the image processor and the avatar job;
  integration tests for the store, the migration defaults and the password change revocation (R15).
- [x] **VII. Frontend**: `features/profiles/{api,hooks,components}` and `types.ts`, pages in `src/pages`,
  `RoleProtectedRoute` for `/users`, TanStack Query through `api-client`, en/ro/ru keys.
- [x] **VIII. Realtime and external services**: no realtime change. ClamAV and storage are used through
  the 012 interfaces; emails keep going through the outbox with the stored language.
- [x] **Quality gates**: `dotnet format`, build, unit, architecture and integration tests; `npm run lint`,
  `npm run test` and `npm run build`.

**Re-check after Phase 1**: still passing. The design added `PendingAvatarKey` to FR-001's list (R1), a
rejected-avatar state the settings page polls (R3), and avatar URLs on four existing responses (R13); none
changes a gate.

## Project Structure

### Documentation (this feature)

```text
specs/014-user-profiles/
├── plan.md              # This file
├── research.md          # R1–R15
├── data-model.md        # ApplicationUser columns, read models, interfaces
├── quickstart.md        # Manual end-to-end scenarios
├── contracts/
│   ├── profiles-api.md  # /api/me/*, /api/users/{id}/profile
│   ├── users-api.md     # changed responses: /api/users, /api/users/me, roster
│   └── profiles-ui.md   # /settings, /users, /users/:id, Avatar
└── tasks.md             # /speckit-tasks (not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   └── Enums/AvatarScanStatus.cs                                     # NEW
├── EducationPlatform.Application/
│   ├── Common/Storage/StorageKeys.cs                                 # MODIFIED: avatar keys
│   ├── Identity/Interfaces/{IIdentityService,IAuthTokenService}.cs   # MODIFIED: ChangePasswordAsync, RevokeAllAsync
│   ├── Identity/DTO/UserAccount.cs                                   # MODIFIED: AvatarKey, CreatedAt, PreferredLanguage
│   ├── Identity/UseCases/Queries/GetCurrentUser/…                    # MODIFIED (result carries the new fields)
│   ├── Enrollments/DTO/CourseRosterEntry.cs                          # MODIFIED: AvatarKey
│   └── Profiles/                                                     # NEW
│       ├── Interfaces/{IUserProfileStore,IAvatarImageProcessor}.cs
│       ├── Models/{UserProfile,LimitedUserProfile,AvatarState}.cs
│       ├── Services/{AvatarUrls,AvatarImageType,ProfileOptions}.cs
│       ├── ProfileRules.cs
│       ├── Jobs/{ProcessAvatarUploadJob,ProcessAvatarUploadJobHandler,RescanPendingAvatarsJob}.cs
│       └── UseCases/
│           ├── Commands/{UpdateMyProfile,UploadMyAvatar,RemoveMyAvatar,ChangeMyPassword}/
│           └── Queries/{GetMyProfile,GetUserProfile}/
├── EducationPlatform.Infrastructure/
│   ├── Identity/ApplicationUser.cs                                   # MODIFIED: six properties
│   ├── Identity/UserProfileStore.cs                                  # NEW
│   ├── Identity/{IdentityService,AuthTokenService,IdentitySeeder}.cs # MODIFIED
│   ├── Images/SkiaAvatarImageProcessor.cs                            # NEW
│   ├── Notifications/RecipientDirectory.cs                           # MODIFIED: PreferredLanguage
│   ├── Persistence/Repositories/EnrollmentRepository.cs              # MODIFIED: roster avatar key
│   ├── Persistence/Configurations/ApplicationUserConfiguration.cs    # MODIFIED
│   ├── Persistence/Migrations/<timestamp>_AddUserProfiles.cs         # NEW
│   ├── EducationPlatform.Infrastructure.csproj                       # MODIFIED: SkiaSharp
│   └── DependencyInjection.cs                                        # MODIFIED: store, processor, jobs
├── EducationPlatform.Api/
│   ├── Endpoints/Profiles/                                           # NEW
│   │   ├── GetMyProfileEndpoint.cs, UpdateMyProfileEndpoint.cs, UploadMyAvatarEndpoint.cs
│   │   ├── RemoveMyAvatarEndpoint.cs, ChangeMyPasswordEndpoint.cs, GetUserProfileEndpoint.cs
│   │   └── DTO/
│   ├── Endpoints/Users/DTO/{UserResponse,CurrentUserResponse}.cs     # MODIFIED: additive fields
│   └── Endpoints/Enrollments/DTO/CourseRosterEntryResponse.cs        # MODIFIED: avatarUrl

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/Profiles/…HandlerTests.cs, …ValidatorTests.cs, ProcessAvatarUploadJobHandlerTests.cs
│   ├── Infrastructure/Images/SkiaAvatarImageProcessorTests.cs
│   └── Api/Endpoints/Profiles/…EndpointTests.cs                      # includes the SC-001 email checks
└── EducationPlatform.IntegrationTests/
    ├── Profiles/UserProfileStoreTests.cs
    └── Identity/ChangePasswordTests.cs                               # stamp, refresh-token revocation

frontend/education-platform-web/src/
├── components/ui/Avatar.tsx (+ test)                                  # NEW
├── components/layout/AppHeader.tsx                                    # MODIFIED: avatar, saved language
├── i18n/index.ts, i18n/language-sync.ts                               # MODIFIED / NEW
├── features/profiles/{api,hooks,components}/, types.ts                # NEW
├── features/users/{api,hooks,components}/, types.ts                   # MODIFIED: Admin list
├── features/auth/types.ts                                             # MODIFIED: CurrentUser fields
├── features/enrollments/components/StudentsTab.tsx                    # MODIFIED: avatar, profile link
├── pages/{SettingsPage,UsersPage,UserProfilePage}.tsx                 # MODIFIED / NEW / NEW
├── App.tsx, components/layout/navigation.ts                           # MODIFIED: routes, Users nav
└── i18n/locales/{en,ro,ru}/translation.json                           # MODIFIED
```

**Structure Decision**: The standard four layers plus the SPA. `Application/Profiles/` is its own feature
folder next to `Identity/`, because the profile has its own use cases, job and access rules; account
administration (roles, status, unlock, list) stays in `Identity/`. `ApplicationUser` stays in
`Infrastructure/Identity`, reached only through `IUserProfileStore` and `IIdentityService`.

**Agents** (AGENTS.md): Backend owns `src/` and `tests/`; Frontend owns `frontend/education-platform-web/`.
Platform has nothing to change: the native Skia library ships inside the NuGet package. The contracts in
`contracts/` are the hand-off.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Profile state on `ApplicationUser` (Infrastructure) instead of a sealed Domain entity (Principle II) | FR-001 puts the fields on `ApplicationUser`; 005 already keeps `IsActive` and `DisplayName` there | A separate `UserProfile` Domain entity and table would split one user across two rows, need a join on every roster and recipient query, and still leave `DisplayName` on the Identity user. The rules are kept in one class, `UserProfileStore` (R1) |
| New NuGet dependency `SkiaSharp` (+ Linux native assets) | FR-006 requires a server-side resize to 256×256; the BCL has no image codec | ImageSharp needs a commercial license above the Six Labors revenue threshold; Magick.NET and NetVips bring a much larger native surface or a system install (R4) |
| Signed avatar URLs on list responses (roster, user list) | `<img>` can't send a bearer token, and avatars are personal data | A public-read prefix makes every avatar reachable forever by anyone with the link; an authenticated image endpoint would need cookie auth, which the API doesn't have (R5) |

## Open points for tasks

- Classroom tiles (spec "Used by" 004) wait for the classroom frontend (004 Gap 12). 014 makes avatar URLs
  available on the profile and roster only; the classroom join response is not changed (R13).
- The course details page shows no teacher today (the course DTO has no teacher name), so 014 adds no
  teacher avatar there (R13).
- The `/students` navigation entry stays a placeholder; teachers reach profiles from the course roster.
