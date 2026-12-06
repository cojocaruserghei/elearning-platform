# Feature Specification: User Profiles

**Feature Branch**: `014-user-profiles` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04: "as admin or teacher, I can see students profile and courses they
already enrolled". Today only `GET /api/users/{id}` exists: AdminOnly, without the display name
(005 Gap 10), and there are no user pages in the frontend (005 Gap 11). Users have only `IsActive` and
`DisplayName`.

**Depends on**:
- [005-identity-users](../005-identity-users/spec.md): accounts, roles, active status.
- [002-enrollments](../002-enrollments/spec.md): enrollments by student (002 FR-009d), removal and lift-block (002 FR-006b, FR-006c).
- [008-course-invitations](../008-course-invitations/spec.md): "Invite to another course".
- [012-course-materials](../012-course-materials/spec.md): `IFileStorage` and ClamAV for avatars.

**Used by**: [009](../009-email-delivery/spec.md) and [011](../011-notifications/spec.md) (preferred
language); 002 roster, 004 classroom tiles and 007 (avatars).

## Clarifications

### Session 2026-12-04

- Q: What is on a profile? → A: Display name, avatar, email, registration date, bio and preferred language.
- Q: Which courses does a teacher see on a student's profile? → A: Every course the student is enrolled in, not only the teacher's own.
- Q: Which enrollments are listed? → A: All: Active, Withdrawn and Removed, with dates.
- Q: Is attendance or progress shown? → A: No.
- Q: Can a teacher see the student's email? → A: No. Teachers see the display name only, not the email.
- Q: Which actions are on the profile? → A: Admin: change roles, deactivate, remove from a course, lift a removal block. Teacher: remove from their own course, invite to another of their own courses.
- Q: Can users view and edit their own profile? → A: Yes, on `/settings`.
- Q: Which students can a teacher open? → A: *Assumption, not confirmed:* only students who are or were enrolled in one of the teacher's courses. Others return 404.
- Q: What exactly does a teacher see? → A: *Assumption:* display name, avatar, bio and the enrollment list. Not email, preferred language or registration date.
- Q: Avatar rules? → A: *Assumption:* JPEG, PNG or WebP up to 2 MB, ClamAV-scanned, resized to 256×256 on the server. Initials when there is none.
- Q: Bio rules? → A: *Assumption:* plain text, up to 500 characters.
- Q: What can users change themselves? → A: *Assumption:* display name, avatar, bio, preferred language, and password (with the current password). Changing email is a future item, after 009.
- Q: Where are avatars shown? → A: *Assumption:* live classroom tiles, the course roster, the course details page. The public catalog keeps the display name only.
- Q: Can students see each other's profiles? → A: *Assumption:* no.
- Q: Does a teacher still see a linked user whose role changed? → A: Yes. The rule is "is or was enrolled in one of the teacher's courses", whatever the user's current role (research R6).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Edit my profile (Priority: P1)

Any user opens Settings and changes their display name, avatar, bio, preferred language or password.

**Why this priority**: Users need a name and language that are right before notifications and emails go
out. Today seeded users have an empty display name (005 Gap 2).

**Independent Test**: Change your language to ro and upload an avatar on `/settings`; the UI switches to
Romanian and the avatar appears in the top bar.

**Acceptance Scenarios**:

1. **Given** `/settings`, **Then** the user sees their display name, email (read-only), registration date, avatar, bio and preferred language.
2. **Given** a display name of 1–256 characters after trimming, a bio of up to 500, and a language of en, ro or ru, **When** saved, **Then** 204 and the values are shown everywhere on next load.
3. **Given** an avatar file (JPEG, PNG or WebP, ≤ 2 MB), **When** uploaded, **Then** it is scanned, resized to 256×256 and shown; until it is clean the old avatar or initials stay.
4. **Given** "Remove avatar", **Then** initials are shown.
5. **Given** a password change with the correct current password and a new one meeting 005 FR-002, **Then** 204, the security stamp changes, and other sessions' refresh tokens stop working.
6. **Given** the language is changed, **Then** the UI switches at once and future emails use it.

---

### User Story 2 - Admin views a student (Priority: P1)

An Admin opens a user's profile from the user list or a roster, sees everything, and acts on it.

**Independent Test**: As an Admin, open a student's profile, see their three enrollments with statuses,
remove them from one course, and lift the block again.

**Acceptance Scenarios**:

1. **Given** an Admin, **When** they open `/users/{id}`, **Then** they see display name, avatar, email, registration date, bio, preferred language, roles, active status, and all enrollments (course title, course status, enrollment status, enrolled, withdrawn and removed dates).
2. **Given** the actions, **Then** the Admin can change roles and deactivate or reactivate (005 rules, including the last-admin rule), remove the student from any course, and lift a removal block.
3. **Given** `/users`, **Then** the Admin sees a paged, searchable user list with display name, email, roles and status (005 Gap 11).

---

### User Story 3 - Teacher views a student (Priority: P1)

A teacher opens a student's profile from their roster to see who they are and what else they study.

**Independent Test**: As a teacher, open a student from your roster; you see their name, avatar, bio
and all their courses, but no email.

**Acceptance Scenarios**:

1. **Given** a student who is or was enrolled in one of the teacher's courses, **When** the teacher opens `/users/{id}`, **Then** they see display name, avatar, bio, and all of the student's enrollments in every course.
2. **Given** the response, **Then** it contains no email, preferred language, registration date, roles or status.
3. **Given** a student with no link to the teacher's courses, or a non-student user, **Then** 404.
4. **Given** the actions, **Then** the teacher can remove the student from one of their own courses (002 FR-006b) and invite them to another of their own Published, not-yet-started courses (008).

### Edge Cases

- A teacher who is also an Admin sees the Admin view.
- A deactivated student: Admins see the profile with "Inactive"; teachers still see it if linked.
- An avatar upload is infected: rejected, the user sees "This file was rejected", the old avatar stays.
- A display name change does not rewrite past chat messages (004 stores the sender name at send time).
- Preferred language not set (existing users): the UI uses the browser language; emails use English.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: `ApplicationUser` MUST gain `AvatarKey?`, `PendingAvatarKey?` (the upload waiting for its scan, so the old avatar stays visible; 014 research R1), `AvatarScanStatus?`, `Bio?` (≤ 500), `PreferredLanguage?` (en, ro, ru) and `CreatedAt`.
- **FR-002**: Users MUST be able to read and update their own profile (display name, bio, language), upload and remove their avatar, and change their password.
- **FR-003**: Admins MUST be able to read any user's full profile and enrollments.
- **FR-004**: Teachers MUST be able to read a student's limited profile (display name, avatar, bio, all enrollments) only when the student is or was enrolled in one of the teacher's courses; otherwise 404.
- **FR-005**: Teachers MUST NOT receive any user's email from profile, roster or search endpoints.
- **FR-006**: Avatars MUST be JPEG, PNG or WebP up to 2 MB, scanned by ClamAV, resized to 256×256, and served through short-lived signed URLs or a cached public-read path chosen by the plan.
- **FR-007**: Profile reads MUST go through Application use cases (not `UserManager` in endpoints), replacing the current `GetUserEndpoint` logic.
- **FR-008**: The frontend MUST set i18next's language from `PreferredLanguage` after login, and save the language when the user changes it.
- **FR-009**: `GET /api/users/{id}` (Admin) MUST include `displayName` (closes 005 Gap 10).

### Key Entities

- **ApplicationUser** (EXTENSION, Infrastructure): fields in FR-001.
- **UserProfile** (Application read model): ID, display name, avatar URL, bio, plus email, language, created date, roles and status for Admin and self.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Edit own profile, avatar, password | ✅ | ✅ | ✅ | self |
| View full profile and enrollments | ✅ | ❌ | self only | students use `/api/me/profile` and `/api/me/enrollments` |
| View limited student profile | — | linked students | ❌ | student has an enrollment in a course the teacher owns |
| Change roles, deactivate | ✅ | ❌ | ❌ | 005 rules |
| Remove from course, lift block | any course | own courses | ❌ | 002 |
| Invite to a course | ❌ | own courses | ❌ | 008 |
| List users | ✅ | ❌ | ❌ | |

## API Surface

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| `GET /api/me/profile` | Authenticated | 200 own full profile | — |
| `PUT /api/me/profile` | Authenticated | 204 | 400 |
| `PUT /api/me/avatar` (multipart) | Authenticated | 202 (scanning) | 400 empty, type, content or size; 413 body too large |
| `DELETE /api/me/avatar` | Authenticated | 204 | — |
| `POST /api/me/password` | Authenticated | 204 | 400 wrong current or weak password |
| `GET /api/users/{id}/profile` | Self, Admin, Teacher (linked) | 200 full or limited | 404 |
| `GET /api/users/{id}/enrollments?page&pageSize` (002 FR-009d) | Admin, Teacher (linked) | 200 paged | 404 |
| `GET /api/users?search&role&status&page&pageSize` (changed) | Admin | 200 with display name | 400 |

## Data & Migrations

- **New or changed data**: new columns on `AspNetUsers` (FR-001); `DisplayName` limited to 256 (005 T043).
- **Existing data**: `CreatedAt` set to the migration time for existing users; other new columns null.
- **Retention / deletion**: replaced or removed avatars are deleted from storage.

## Frontend Experience

- **Screens / routes affected**: `/settings` (profile, avatar, language, password, email notifications from 011); `/users` (Admin list); `/users/:id` (Admin and Teacher view); avatar in the top bar and rosters; classroom tiles later (004 Gap 12).
- **Who sees it**: per Roles & Access.
- **Empty / loading / error states**: initials avatar; "Profile not found"; inline validation.
- **Localization**: en, ro, ru.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No teacher-facing profile, roster, enrollment-list or student-search response contains an email address (endpoint tests). The 008 invitation list, which shows the addresses the teacher entered, is outside this rule.
- **SC-002**: A user can change their language and see the UI and their next email in it.
- **SC-003**: An Admin can find a student and remove them from a course in under 1 minute.

## Assumptions

- The assumptions in the Clarifications marked *Assumption* were chosen when modeling ended without answers; change them with `/speckit-clarify`.
- Students can't see other students' profiles.
- Email change and account deletion are future items.
- Avatars on live classroom tiles wait for the classroom frontend (004 Gap 12). The course details page shows no teacher today, so it has no teacher avatar. 014 shows avatars in the top bar, `/settings`, `/users`, `/users/:id` and the course roster.

## Implementation Notes

Implemented 2026-12-06 (tasks T001–T064).

- **Quality gates** (T063): `dotnet format --verify-no-changes` clean; build with 0 warnings; unit 1953,
  architecture 26 and integration 212 tests pass; frontend `lint`, `test` (310) and `build` pass.
- **Quickstart** (T064), run against the local stack with throwaway student accounts created by
  registration:
  - Passed: 1, 2 (save, at once and after reload; 501 characters refused), 3, 4 (Clean in about
    4 s; upright 256×256 WebP; no EXIF), 5 (the later WebP wins; the earlier file returns 404), 7
    (3 MB → 413 from the server as well; text named `.png` → 400 `ContentMismatch`), 8 (Pending
    while ClamAV was stopped, Clean 30 s after it started again), 9, 10 (wrong current password →
    field error; afterwards the other session's refresh → 401, this browser's new cookie → 200), and
    the student half of 17.
  - Not run as written: 6. A file that starts with the EICAR string fails the PNG magic-byte check
    (400 `ContentMismatch`) before any scan, and EICAR appended to a real PNG isn't detected by ClamAV.
    The Rejected path is covered by `ProcessAvatarUploadJobHandlerTests` (fake scanner) and the
    scanner itself by 012's `RequiresClamAv` tests.
  - Run 2026-12-06 with the seeded admin and `teacher1` signed in by a person:
    - 12: search "student1" finds the row with avatar, name, email, role, Active and date.
    - 13, adapted: `student1` has no enrollment in a course of `teacher2` (all their courses are
      `teacher1`'s), so the admin removed `student1` from `teacher1`'s "test update 1": Removed, then
      after Lift block Withdrawn with no action. Well under a minute from `/users`.
    - 14: adding and removing Teacher, deactivate (profile shows Inactive) and reactivate all work;
      `student1` is back to an active Student.
    - 15: from the roster, `teacher1` gets the limited view (avatar, name, bio, every enrollment).
      The profile and enrollments responses have no `email` property; the roster has `email: null`
      for teachers (002 FR-009c keeps the field). The seeded display names are the emails (005 Gap 2),
      so the address still shows as the name for seeded students.
    - 16: `teacher1` invited `student1` to a new Published course made for the run ("Quickstart 014
      invite"); outcome "invited" and the email arrived, in English since `student1` has no language.
    - 11, adapted: the invitation email to a student whose language is ro arrived in Romanian
      (SC-002); no session was rescheduled.
    - 17: `teacher2` → "Profile not found"; an unlinked student (only invited, not enrolled) → 404.
      `student3` is linked to `teacher1` in this database (an Active and a Withdrawn enrollment), so
      it correctly gets the limited view.
    - 19: renamed `teacher1`; the 3 old classroom messages kept the old `SenderDisplayName`. The name
      was then restored.
  - Not run: 18. No user is both Admin and Teacher; `GetUserProfileQueryHandlerTests` covers it.
- **Fixed on the way**: Identity's default `RequireNonAlphanumeric = true` was never turned off, so a
  password without a symbol (valid under 005 FR-002) made registration answer 500 and the password
  change answer 400 with a rule the UI doesn't show. `AddPlatformIdentity` now sets it to false;
  pinned by `ChangePasswordTests.APasswordWithoutASymbol_IsAccepted`.
- **Fixed on the way**: the header title showed "Dashboard" on `/users` and `/users/:id`; it now
  shows "Users".
- **Fixed on the way**: the "Profile saved" toast appeared in the old language after a language
  change; the language is now applied first.
- **Deviations**:
  - SkiaSharp is 4.159.0, not 3.x (research R4); the API used is the same.
  - The teacher's invite lives in its own `InviteToCourse.tsx`, not in `ProfileActions.tsx` (T060).
  - data-model.md was updated to the store as built: `CompleteAvatarAsync` returns null instead of
    throwing, and the sweep uses `ListPendingAsync(max)` and reads the upload time from the version 7
    upload ID.
- **Known, not 014**:
  - An expired access token leaves the SPA on an error state instead of sending the user to sign in;
    the frontend never gets the refresh token (005 Gap 12).
  - `<html lang>` doesn't follow the UI language.
  - The 008 student search still returns `avatarUrl: null`.
  - The quickstart's prerequisites (a `teacher2` enrollment for `student1`, `student3` unlinked to
    `teacher1`, an Admin and Teacher user) don't match today's local data.
