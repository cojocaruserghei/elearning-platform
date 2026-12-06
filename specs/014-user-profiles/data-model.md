# Data Model: User Profiles (014)

## ApplicationUser (EXTENSION, Infrastructure, table `AspNetUsers`)

Existing: `Id`, `Email`, `UserName`, `DisplayName` (required, ≤ 256), `IsActive`, Identity columns
(`SecurityStamp`, `ConcurrencyStamp`, lockout, ...).

New columns (research R1, R9):

| Field | Type | Null | Rules |
|-------|------|------|-------|
| `Bio` | `varchar(500)` | yes | plain text, trimmed; empty → null; ≤ 500 characters (`ProfileRules.MaxBioLength`) |
| `PreferredLanguage` | `varchar(2)` | yes | `en`, `ro` or `ru` (`EmailLanguages.All`); check constraint `CK_AspNetUsers_PreferredLanguage` |
| `CreatedAt` | `timestamptz` | no | set from `TimeProvider` at registration and seeding; existing rows get the migration time |
| `AvatarKey` | `varchar(200)` | yes | key of the current clean 256×256 WebP, `users/{userId}/avatars/{uploadId}.webp` |
| `PendingAvatarKey` | `varchar(200)` | yes | key of the original waiting for its scan, `users/{userId}/avatars/{uploadId}/original` |
| `AvatarScanStatus` | `integer` (`AvatarScanStatus`) | yes | state of the latest upload; check constraint `CK_AspNetUsers_AvatarScanStatus` (1, 2, 3) |

Invariants (kept by `UserProfileStore`, research R1):

- `AvatarScanStatus = Pending` ⇔ `PendingAvatarKey` is not null.
- `AvatarScanStatus = Clean` ⇒ `AvatarKey` is not null and `PendingAvatarKey` is null.
- `AvatarScanStatus = Rejected` ⇒ `PendingAvatarKey` is null; `AvatarKey` is the previous avatar or null.
- Every write sets a new `ConcurrencyStamp`.

### AvatarScanStatus (NEW, `Domain/Enums`)

| Value | Name | Meaning |
|-------|------|---------|
| 1 | `Pending` | an upload is waiting for its scan and resize; the old avatar (or initials) is shown |
| 2 | `Clean` | the latest upload is the current avatar |
| 3 | `Rejected` | the latest upload was infected or not a readable image; the old avatar stays |

### State transitions

```text
(none) ──upload──▶ Pending ──scan clean + resized──▶ Clean
                    │  ▲                                │
                    │  └──────────upload────────────────┤
                    ├──infected / unreadable──▶ Rejected ──upload──▶ Pending
                    └──remove──▶ (none)          Clean/Rejected ──remove──▶ (none)
```

Upload while Pending replaces `PendingAvatarKey`; the older job finds a different key and deletes its own
original (research R2, R3).

## Read models (NEW, `Application/Profiles/Models`)

**UserProfile** (full view: self and Admin)

| Field | Source |
|-------|--------|
| `Id` | `Id` |
| `DisplayName` | `DisplayName` |
| `Email` | `Email` |
| `AvatarKey` | `AvatarKey` (turned into `avatarUrl` by `AvatarUrls`) |
| `AvatarScanStatus` | `AvatarScanStatus` (only shown to self) |
| `Bio` | `Bio` |
| `PreferredLanguage` | `PreferredLanguage` |
| `CreatedAt` | `CreatedAt` |
| `Roles` | role names |
| `IsActive` | `IsActive` |

**LimitedUserProfile** (teacher view): `Id`, `DisplayName`, `AvatarKey`, `Bio`. No other field exists on
the type (research R6, SC-001).

**AvatarState**: `UserId`, `AvatarKey`, `PendingAvatarKey`, `AvatarScanStatus`, used by the upload, remove
and job handlers.

## Changed Application records

| Record | Change |
|--------|--------|
| `Identity/DTO/UserAccount` | + `AvatarKey`, `CreatedAt`, `PreferredLanguage` (list, detail, `/users/me`) |
| `Enrollments/DTO/CourseRosterEntry` | + `AvatarKey` |
| `Notifications/Recipient` | `PreferredLanguage` now read from the column (was always null) |

## Interfaces

**IUserProfileStore** (NEW, `Application/Profiles/Interfaces`):

| Method | Purpose |
|--------|---------|
| `GetAsync(userId)` → `UserProfile?` | full view |
| `GetLimitedAsync(userId)` → `LimitedUserProfile?` | teacher view; selects only its four columns |
| `UpdateDetailsAsync(userId, displayName, bio, language)` → bool | false when the user is missing |
| `GetAvatarStateAsync(userId)` → `AvatarState?` | |
| `StartAvatarUploadAsync(userId, pendingKey)` → `AvatarState?` before the change | sets Pending; null when the user is missing |
| `CompleteAvatarAsync(userId, pendingKey, avatarKey)` → `AvatarState?` before the change | only when `PendingAvatarKey == pendingKey`; else null (a newer upload, a removal, or a missing user) |
| `RejectAvatarAsync(userId, pendingKey)` → bool | only when the pending key still matches |
| `RemoveAvatarAsync(userId)` → `AvatarState?` before removal | null when the user is missing |
| `ListPendingAsync(max)` → `AvatarState` list | for `RescanPendingAvatarsJob`, which reads the upload time from the version 7 `uploadId` in the key |

**IAvatarImageProcessor** (NEW): `Task<AvatarImageResult> ProcessAsync(Stream original, AvatarImageKind
expected, CancellationToken)`; the result is either the WebP bytes or a rejection reason (`Unreadable`,
`FormatMismatch`, `TooLarge`).

**IIdentityService** (CHANGED): + `ChangePasswordAsync(userId, currentPassword, newPassword)` →
`PasswordChangeOutcome` (`Changed`, `WrongPassword`, `Rejected` with messages, `NotFound`).

**IAuthTokenService** (CHANGED): + `RevokeAllAsync(userId)`.

## Storage keys (`StorageKeys`, CHANGED)

| Method | Key |
|--------|-----|
| `AvatarOriginal(userId, uploadId)` | `users/{userId}/avatars/{uploadId}/original` |
| `Avatar(userId, uploadId)` | `users/{userId}/avatars/{uploadId}.webp` |

## Settings (`ProfileOptions`, section `Profiles`)

| Setting | Default | Meaning |
|---------|---------|---------|
| `AvatarMaxBytes` | 2 097 152 | upload limit (FR-006) |
| `AvatarMaxPixels` | 4096 | max width and height before decoding |
| `AvatarSize` | 256 | output square size |
| `AvatarLinkMinutes` | 60 | signed URL lifetime |
| `PendingRescanAfterMinutes` | 10 | sweep threshold |

## Jobs

| Job | Trigger | Max attempts |
|-----|---------|--------------|
| `ProcessAvatarUploadJob(UserId, UploadId)` | upload | 10 |
| `RescanPendingAvatarsJob` | recurring, every 15 minutes | default |
| `DeleteStoredFileJob(key)` (012, reused) | replaced, removed, rejected or stale files | 012 setting |
