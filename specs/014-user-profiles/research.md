# Research: User Profiles (014)

Each section records one decision: what was chosen, why, and what else was considered. The plan's
Technical Context had no open NEEDS CLARIFICATION items; the choices the spec left to the plan (FR-006
avatar serving) and the unconfirmed assumptions in the spec's Clarifications are settled here.

## R1. Where the profile lives

**Decision**: Add the FR-001 columns to `ApplicationUser` (`AspNetUsers`), plus `PendingAvatarKey`:

| Column | Purpose |
|--------|---------|
| `Bio` | plain text, ≤ 500 |
| `PreferredLanguage` | `en`, `ro`, `ru` or null |
| `CreatedAt` | registration time |
| `AvatarKey` | the current, clean, resized avatar |
| `PendingAvatarKey` | the uploaded original that waits for its scan |
| `AvatarScanStatus` | the state of the latest upload: Pending, Clean or Rejected; null when never uploaded |

Application reaches them through a new `IUserProfileStore` (Application/Profiles/Interfaces), implemented
by `Infrastructure/Identity/UserProfileStore` over the `DbContext`. The store has one method per change
(`UpdateDetailsAsync`, `StartAvatarUploadAsync`, `CompleteAvatarAsync`, `RejectAvatarAsync`,
`RemoveAvatarAsync`), so handlers never set columns.

**Rationale**: FR-001 names `ApplicationUser`. `PendingAvatarKey` is needed because US1 AC3 keeps the old
avatar visible while the new one is scanned; one key column can't hold both. Concurrency uses Identity's
own `ConcurrencyStamp` (already a concurrency token): every store write sets a new stamp, so two writers
(an upload and a job finishing) can't overwrite each other silently; the loser gets
`ConcurrencyConflictException` and retries or gives up as the use case says.

**Alternatives**: a `UserProfiles` Domain entity in its own table (rejected in Complexity Tracking: two
rows per user, extra joins on roster and recipient queries); writing through `UserManager.UpdateAsync`
(loads the whole user and runs the user validators on every avatar state change; acceptable but slower
and harder to make conditional).

## R2. Avatar upload request

**Decision**: `PUT /api/me/avatar`, multipart with one `file` part.

1. The endpoint rejects bodies over 2 MB + 64 KB with 413 before reading the form (012 pattern,
   `RequestSizeLimit` plus the `Content-Length` filter).
2. The handler checks the file is non-empty, ≤ 2 MB, and that its first bytes are JPEG, PNG or WebP
   (`AvatarImageType`, the same magic bytes as 012's `FileTypeDetector`). The browser's `Content-Type` and
   the file name are ignored except for the extension check.
3. The original is stored at `users/{userId}/avatars/{uploadId}/original` (`uploadId` is a v7 GUID).
4. `StartAvatarUploadAsync` sets `PendingAvatarKey` and `AvatarScanStatus = Pending` and enqueues
   `ProcessAvatarUploadJob(userId, uploadId)` in the same transaction. A previous pending original is
   queued for deletion.
5. 202 with `{ "avatarStatus": "Pending" }`.

**Rationale**: Mirrors the 012 upload (store first, then a scan job) so the fail-closed behavior and the
cleanup rules are the same. A newer upload simply replaces the pending key; the older job sees the
mismatch and deletes its own original.

**Alternatives**: scanning inside the request (blocks the request on ClamAV and fails the upload when the
scanner is down); a presigned direct-to-bucket upload (needs a second "confirm" call and CORS for `PUT`;
not worth it for 2 MB).

## R3. Scan, then resize, in one job

**Decision**: `ProcessAvatarUploadJobHandler`:

1. Load the user's avatar state. If `PendingAvatarKey` is not this upload's key, delete this original
   and stop (a newer upload or a removal won).
2. Scan the original with `IMalwareScanner`. Scanner unavailable → throw, so Hangfire retries
   (maxAttempts 10); the upload stays Pending and the old avatar stays (fail closed).
3. Infected → `RejectAvatarAsync`, delete the original, log the signature (never shown to users).
4. Clean → `IAvatarImageProcessor.ProcessAsync(original)`. An unreadable image, a mismatching format, or
   one larger than 4096×4096 → `RejectAvatarAsync` as in step 3.
5. Store the 256×256 WebP at `users/{userId}/avatars/{uploadId}.webp`, then `CompleteAvatarAsync` (sets
   `AvatarKey`, clears `PendingAvatarKey`, status Clean). Delete the original and the previous avatar.
   A concurrency conflict here means the user removed or replaced the avatar meanwhile: delete the new
   file and stop.

`RescanPendingAvatarsJob` (recurring, every 15 minutes, like 012's `RescanPendingMaterialsJob`)
re-enqueues uploads Pending for more than 10 minutes, for jobs that ran out of attempts while ClamAV was
down.

**Rationale**: Decoding untrusted images is the riskier step, so it runs only on scanned files. Re-encoding
removes all metadata, including EXIF GPS positions in phone photos (privacy).

**User feedback**: the settings page polls `GET /api/me/profile` every 2 seconds while
`avatarStatus` is `Pending` (up to 2 minutes), then shows the new avatar or "This file was rejected". No
notification is sent: the user is on the page that started it.

**Alternatives**: resize in the request and scan the result (decodes an unscanned file); keep the original
alongside the resized file (no use, more personal data kept).

## R4. Image library

**Decision**: `SkiaSharp` 3.x with `SkiaSharp.NativeAssets.Linux.NoDependencies`, in Infrastructure only
(`Images/SkiaAvatarImageProcessor`):

- `SKCodec.Create` reads the header; reject when the codec's format doesn't match the sniffed type or
  the dimensions exceed 4096×4096, before any pixels are decoded (decompression-bomb guard).
- Decode, center-crop to a square, resize to 256×256 with high-quality sampling, encode WebP at quality 85.
- Honor the EXIF orientation from the codec before cropping, so phone photos aren't sideways.

**Rationale**: MIT license, JPEG/PNG/WebP decode and WebP encode built in, the native library ships in
the package for Windows (dev) and Linux (deploy); no system install.

**Alternatives**: SixLabors.ImageSharp (pure managed, nicest API, but the Six Labors Split License needs a
paid license for commercial use above a revenue threshold); Magick.NET (large native ImageMagick, many
codecs we don't want exposed); NetVips (needs libvips on the host); no resize, CSS only (FR-006 requires a
server-side resize, and full-size photos would be served to every roster).

## R5. Serving avatars (FR-006's open choice)

**Decision**: Short-lived signed URLs. `AvatarUrls.For(avatarKey)` (Application/Profiles/Services) calls
`IFileStorage.GetStreamUrl(key, "image/webp", 1 hour)` and returns null when there is no avatar. Every
response that shows an avatar carries `avatarUrl`. Keys are immutable (a new `uploadId` per upload), so a
URL never shows a stale image, and the browser caches it for as long as the page keeps the same response.
The frontend falls back to initials when the image fails to load (an expired URL on a page left open).

**Rationale**: Avatars are personal data of students; FR-006 allows either option. Signing is local HMAC
work for S3/RustFS and Azure SAS, so a roster page of 100 rows costs microseconds. No bucket policy change
(Platform-free).

**Alternatives**: a public-read `avatars/` prefix with long cache headers (cheapest to serve, but any
leaked link works forever, and S3, RustFS and Azure each need their own anonymous-read policy); an API
endpoint that streams the image (`<img>` can't send the bearer token; would need cookie auth).

## R6. Who can read a profile

**Decision**: `GetUserProfileQueryHandler` decides the view:

| Caller | Target | Result |
|--------|--------|--------|
| the user themself | self | Full |
| Admin (also Admin + Teacher) | anyone | Full |
| Teacher | a user with an enrollment, in any status, in a course the teacher teaches (`IEnrollmentRepository.IsStudentLinkedToTeacherAsync`, 002 FR-009d) | Limited |
| anyone else | — | NotFound |

The Application result carries either a `UserProfile` (full) or a `LimitedUserProfile` (ID, display name,
avatar URL, bio). The limited read model has no email, language, date, roles or status properties at all,
and the store's `GetLimitedAsync` doesn't select those columns. The endpoint maps each to its own response
type (`UserProfileResponse` and `LimitedUserProfileResponse`).

`GET /api/users/{id}/enrollments` already applies the same rule (002) and is reused as is. It keeps 002's rule for self too, so a student asking for their own ID gets 404; students read their own enrollments through `/api/me/enrollments`.

**Rationale**: Separate types make SC-001 structural instead of a nulled field that a later change could
fill. NotFound for every refusal hides whether the user exists (002 FR-009d precedent). The link is "is or
was enrolled", which covers the spec's "non-student user → 404": a user is enrolled only as a student.

**Alternatives**: one response with nullable admin fields (easy to leak by mistake); 403 for unlinked
students (reveals that the ID exists).

## R7. Password change

**Decision**: `POST /api/me/password` with `currentPassword` and `newPassword`:

1. The validator applies `MustBeAValidPassword` (005 FR-002) to the new password and requires the new one
   to differ from the current one.
2. `IIdentityService.ChangePasswordAsync` calls `UserManager.ChangePasswordAsync`, which checks the current
   password, runs the Identity password validators and updates the security stamp. Outcomes: `Changed`,
   `WrongPassword`, `Rejected` (validator messages), `NotFound`.
3. On `Changed`, `IAuthTokenService.RevokeAllAsync(userId)` revokes every refresh token of the user, then
   `IssueAsync` gives this session a new pair. The endpoint sets the HttpOnly refresh cookie
   (`RefreshTokenCookie.Issue`) and returns 204. Other sessions fail at their next refresh (the stamp check
   in `AuthTokenService` already refuses old tokens; revoking them also stops their reuse).
4. The endpoint uses the `IdentityRateLimiting` policy (10 per minute per client), so the current-password
   check can't be brute-forced. A wrong current password doesn't count toward the account lockout, so a
   stolen access token can't lock the owner out.

**Rationale**: Reuses Identity's hashing and validators and 005's stamp-based refresh check. Access tokens
are stateless bearer tokens with a 15-minute lifetime; other sessions keep working until then. That gap is
documented (spec AC1.5 speaks of refresh tokens).

**Alternatives**: return a new access token in the body (the 204 in the spec's API table, and the client
refreshes on the next 401 anyway); sign out the current session too (bad UX for a self-service change).

## R8. Preferred language

**Decision**:

- Backend: `PreferredLanguage` is set by `PUT /api/me/profile` (`en`, `ro`, `ru` or null). `GET /api/users/me`
  adds `preferredLanguage` and `avatarUrl`. `RecipientDirectory` reads the column, so 011 notification
  emails and 008 invitation emails use it (`EmailLanguages.Normalize` already maps null to English).
- Frontend: after the current user loads, `language-sync.ts` calls `i18n.changeLanguage(preferredLanguage)`
  when it is set. When it is not set, the UI keeps the saved localStorage choice, else the browser language
  (`navigator.languages`, first of en/ro/ru), else English. The header's language picker, when signed in,
  also saves the choice with `PUT /api/me/profile` (the full body from the cached profile).
- New registrations store the UI language they registered in (`RegisterRequest.preferredLanguage`,
  optional), so their first emails match.

**Rationale**: SC-002 needs both the UI and the next email to follow the choice. One write endpoint keeps
the API surface as the spec lists it.

**Alternatives**: a separate `PUT /api/me/language` (one more endpoint for one field); `Accept-Language` per
email (emails are sent by jobs with no request).

## R9. Migration `AddUserProfiles`

**Decision**: one migration on `AspNetUsers`:

- `Bio varchar(500) NULL`, `PreferredLanguage varchar(2) NULL` with
  `CHECK ("PreferredLanguage" IS NULL OR "PreferredLanguage" IN ('en','ro','ru'))`.
- `AvatarKey varchar(200) NULL`, `PendingAvatarKey varchar(200) NULL`, `AvatarScanStatus integer NULL`
  with `CHECK ("AvatarScanStatus" IS NULL OR "AvatarScanStatus" IN (1,2,3))`.
- `CreatedAt timestamptz NOT NULL`, added with `DEFAULT now()` so existing rows get the migration time,
  then the default is dropped in the same migration so the code must always set it (registration, seeder).
- `DisplayName` is already `varchar(256)` (`AddUserDisplayName`); no change.

**Rationale**: Matches the spec's Data & Migrations section. Dropping the default keeps `TimeProvider` the
single source of time for new users.

## R10. Admin user list and `GET /api/users/{id}`

**Decision**: Keep the 005 endpoints. `GET /api/users` and `GET /api/users/{id}` already return
`displayName` and already go through `ListUsersQuery` and `GetUserQuery` (FR-007 and FR-009 hold today;
014 adds tests that pin them). Both responses gain `avatarUrl` and `createdAt` (additive). The Admin
profile page uses `GET /api/users/{id}/profile` for the header and the existing role, status and unlock
endpoints for its actions.

**Rationale**: No breaking change; the 005 contract already covers search, role and status filters and
paging.

## R11. Profile updates

**Decision**: `PUT /api/me/profile` replaces `displayName` (trimmed, 1–256), `bio` (trimmed, ≤ 500, empty
→ null, plain text; line breaks kept) and `preferredLanguage`. 204. A display name change affects new chat
messages only (004 stores the sender name per message). The email is read-only (email change is a future
item).

**Rationale**: The spec's AC1.2 limits. Plain text means the frontend renders the bio as text (React
escapes it) and never as HTML or Markdown.

## R12. Teacher and Admin actions on the profile

**Decision**: The profile page only calls existing endpoints:

- Remove from course: `DELETE /api/courses/{id}/enrollments/{studentId}` (002 FR-006b; teacher: own
  courses, Admin: any).
- Lift a removal block: `POST /api/courses/{id}/enrollments/{studentId}/unblock` (002 FR-006c).
- Invite to another course (teacher): `POST /api/courses/{id}/invitations` with `studentIds` (008); the
  course picker lists the teacher's own `Published` courses from `GET /api/courses`, without those the
  student has an Active enrollment in. "Not started" means no session has started (008 checks
  `HasStartedSessionAsync` when sending), and no course response exposes it, so the server decides: a 409
  `CourseStarted` shows "This course has already started" and the picker stays open.
- Roles, deactivate/reactivate, unlock (Admin): the 005 endpoints.

The enrollment rows show which actions apply (e.g. Remove only on an Active enrollment in a course the
caller may manage; Lift block only on a Removed, blocked one). The server still decides.

## R13. Where avatars appear

**Decision**:

| Place | Source |
|-------|--------|
| Top bar | `GET /api/users/me` `avatarUrl` |
| `/settings` | `GET /api/me/profile` |
| `/users` list | `GET /api/users` `avatarUrl` |
| `/users/:id` | `GET /api/users/{id}/profile` |
| Course roster (Students tab) | `GET /api/courses/{id}/enrollments` rows gain `avatarUrl`; the name links to `/users/{studentId}` |

Not in 014: live classroom tiles (the classroom frontend doesn't exist yet, 004 Gap 12), the course details
teacher (the course response has no teacher name today), the public catalog (spec: name only).

## R14. Removing an avatar

**Decision**: `DELETE /api/me/avatar` clears `AvatarKey`, `PendingAvatarKey` and `AvatarScanStatus` and
enqueues 012's `DeleteStoredFileJob` for each key that was set (and the pending original's folder). 204
also when there was no avatar (idempotent).

## R15. Tests

**Decision**:

- Unit: each handler's success and every `Error`; validators (lengths, languages, password rules); the
  avatar job (stale upload, infected, unreadable, too large, clean, scanner down, conflict); `AvatarUrls`;
  `AvatarImageType`; the endpoints' status mapping and policies.
- SC-001: for each endpoint a teacher can call (`/profile`, `/enrollments`, the roster, `GET /api/students`), an
  endpoint test serializes the teacher's response and asserts it has no `email` property and no `@`.
- Infrastructure: `SkiaAvatarImageProcessorTests` with generated JPEG, PNG and WebP images, a rotated EXIF
  JPEG, an oversized header and a truncated file.
- Integration: `UserProfileStore` writes and the concurrency stamp; the migration's `CreatedAt` for existing
  rows; password change revokes other refresh tokens and keeps the new one.
- Frontend (Vitest): `Avatar` initials fallback, settings form validation, avatar status polling,
  language sync, the limited profile shows no email field.
