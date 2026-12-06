# Contract: Profiles UI

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md) R3, R5, R6, R8, R12, R13

Frontend agent, `frontend/education-platform-web`. Text goes through i18next under `profile.*`,
`settings.*` and `users.*`, in en, ro and ru.

## Shared

- `src/components/ui/Avatar.tsx`: `<Avatar name avatarUrl size />`. Shows the image when `avatarUrl` is
  set and loads; otherwise initials (first letters of the first two words of the name, upper case) on a
  color picked from the name. `alt` is the display name; decorative when the name is shown next to it.
- `src/i18n/language-sync.ts`: applies `preferredLanguage` from `useCurrentUser()` once per sign-in; when
  it is null, keeps the saved choice, else the browser language, else `en` (research R8).

## Feature folder `src/features/profiles/`

- `types.ts`: `MyProfile`, `UpdateMyProfileRequest`, `AvatarStatus`, `FullUserProfile`,
  `LimitedUserProfile` (discriminated by `view`), matching [profiles-api.md](./profiles-api.md).
- `api/profile-api.ts`: the five `/api/me/*` calls and `getUserProfile(id)`, through `api-client`.
- `hooks/`: `useMyProfile()` (polls every 2 s while `avatarStatus === 'Pending'`, up to 2 minutes),
  `useUpdateMyProfile()`, `useUploadAvatar()`, `useRemoveAvatar()`, `useChangePassword()`,
  `useUserProfile(id)`, `useUserEnrollments(id, page)` (the 002 endpoint).
- `components/`: `ProfileForm`, `AvatarEditor`, `PasswordForm`, `ProfileHeader`, `EnrollmentHistory`,
  `ProfileActions`.

## `/settings` (`SettingsPage`, every signed-in user)

Sections, in order:

1. **Profile**: email (read-only), registration date, display name, bio (with a 500 counter), preferred
   language. Save → toast; field errors inline. Saving a new language switches the UI at once.
2. **Avatar**: the current avatar, Upload (accepts `.jpg,.jpeg,.png,.webp`; files over 2 MB are refused in
   the browser before upload), Remove (with confirmation). While Pending: "Checking your picture…" next
   to the old avatar or initials. Rejected: "This file was rejected" (the reason isn't shown).
3. **Password**: current password, new password, confirm. Client checks the 005 rules; on success the form
   clears and a toast says the other sessions were signed out.
4. **Notifications**: the existing 011 email switch.

## `/users` (`UsersPage`, Admin only, `RoleProtectedRoute`)

- Search box (debounced 300 ms), role filter, status filter, paged table: avatar, display name, email,
  roles, status, registration date. A row opens `/users/{id}`.
- A **Users** entry in the sidebar for Admins.

## `/users/:id` (`UserProfilePage`, Admin and Teacher)

- **Header**: avatar, display name, bio. Full view adds email, registration date, preferred language,
  roles and Active/Inactive.
- **Admin actions**: change roles, deactivate or reactivate, unlock (005 endpoints; the last-admin error
  is shown as returned).
- **Teacher actions**: Invite to another course: a picker of the teacher's own `Published` courses
  from `GET /api/courses`, without those the student has an Active enrollment in, then
  `POST /api/courses/{id}/invitations` (008); the outcome per 008's result. A 409 `CourseStarted` shows
  "This course has already started" and leaves the picker open (research R12).
- **Enrollments**: paged table: course title (link to the course), course status, enrollment status
  (Active, Withdrawn, Removed when `isBlocked`), enrolled and withdrawn dates. Row actions: Remove on
  Active enrollments the caller manages (confirmation), Lift block on blocked rows. Teachers see the
  actions only on their own courses; the server decides either way.
- 404 → "Profile not found" with a link back. The limited view has no place for an email (SC-001).

## Elsewhere

- **Top bar** (`AppHeader`): the avatar next to the user's name; the language picker also saves the
  choice for signed-in users.
- **Course roster** (`StudentsTab`): avatar before each name; the name links to `/users/{studentId}`.

## States

| State | Text (en) |
|-------|-----------|
| profile loading | skeleton |
| profile 404 | Profile not found |
| avatar pending | Checking your picture… |
| avatar rejected | This file was rejected |
| avatar too large (client) | The picture can be at most 2 MB |
| wrong current password | The current password is wrong |
| saved | Profile saved |
| password changed | Password changed. Your other sessions were signed out. |
| invite to a started course | This course has already started |
