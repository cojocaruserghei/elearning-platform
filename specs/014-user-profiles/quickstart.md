# Quickstart: User Profiles

**Feature**: [spec.md](./spec.md) | **Contracts**: [contracts/](./contracts/) | **Date**: 2026-12-06

How to prove 014 works end to end. The automated tests cover the rules; these scenarios check the real
storage, ClamAV scan, image processing, emails and UI together.

## Prerequisites

1. Local services:

   ```powershell
   docker compose up -d postgres redis rustfs clamav mailpit
   ```

   ClamAV needs a minute to load its signatures; `docker compose logs clamav` should end with the daemon
   listening.
2. The migration `AddUserProfiles` applied:

   ```powershell
   dotnet ef database update --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api
   ```

   Existing users now have `CreatedAt` equal to the migration time and null profile columns.
3. The API on `http://localhost:5253` and the frontend dev server on `http://localhost:5173`.
4. The seeded development users (credentials in user secrets `Identity:DevelopmentUsers`): the admin,
   `teacher1`, `teacher2` and `student1`–`student3`. `student1` has enrollments in a course of `teacher1`
   (Active) and one of `teacher2`; `student3` has no enrollment in any course of `teacher1`. A second
   Published, not-yet-started course of `teacher1` for the invitation scenario.
5. Test images: a JPEG photo with EXIF orientation 6 (taken in portrait), a PNG, a WebP, a 3 MB JPEG, a
   `.png` file that is really a text file, and the EICAR test string saved as `eicar.png`.

## Scenarios

| # | Story | Steps | Expected |
|---|-------|-------|----------|
| 1 | US1 | As `student1`, open `/settings` | Email read-only, registration date, display name, empty bio, language from the browser |
| 2 | US1 | Set display name, a bio of 500 characters, language ro; Save | Toast; the UI switches to Romanian at once; reload keeps it; a 501st character is refused inline |
| 3 | US1 | Sign out, clear localStorage, sign in again | The UI comes back in Romanian (research R8) |
| 4 | US1 | Upload the portrait JPEG | "Checking your picture…" for a few seconds, then the avatar in settings and the top bar, upright and square; in RustFS `users/{id}/avatars/{uploadId}.webp` exists and the `original` is gone; the WebP has no EXIF data |
| 5 | US1 | Upload the PNG, then the WebP right after | The WebP wins; the PNG's original and resized files are deleted |
| 6 | US1 | Upload `eicar.png` | "This file was rejected"; the previous avatar stays; the API log has the signature, the UI doesn't |
| 7 | US1 | Upload the 3 MB JPEG and the fake `.png` | Refused in the browser (size) and with 400 `ContentMismatch` (type); nothing stored |
| 8 | US1 | Stop ClamAV, upload the WebP, start ClamAV again | Pending while ClamAV is down, the old avatar stays; after ClamAV is back the job retry (or the 15-minute sweep) makes it Clean |
| 9 | US1 | Remove the avatar | Initials in settings and the top bar; the file is deleted |
| 10 | US1 | Sign in as `student1` in a second browser; in the first, change the password with a wrong current one, then correctly | Wrong one: inline error. Correct one: toast; the first browser keeps working after 15 minutes (new cookie); the second browser is signed out at its next refresh |
| 11 | US1, SC-002 | With `student1`'s language ro, have `teacher1` reschedule a session of the course (011 `SessionChanged`) | The email in Mailpit is in Romanian |
| 12 | US2 | As the admin, open `/users`, search part of `student1`'s name | The row shows avatar, display name, email, roles, Active |
| 13 | US2, SC-003 | Open `student1`; remove them from `teacher2`'s course; then Lift block | Full header (email, date, language, roles, status) and every enrollment; the row turns Removed then back to lifted; time it: under a minute from `/users` |
| 14 | US2 | Change `student1`'s roles and deactivate, then reactivate | 005 behavior; the profile shows Inactive while deactivated |
| 15 | US3 | As `teacher1`, open the course roster and click `student1` | Limited view: avatar, name, bio, all enrollments including `teacher2`'s course; DevTools shows no `email` in `/profile`, `/enrollments` or the roster responses |
| 16 | US3 | As `teacher1`, invite `student1` to the other course | 008 outcome "invited"; the invitation email arrives in the student's language |
| 17 | US3 | As `teacher1`, open `/users/{student3Id}` and `/users/{teacher2Id}`; as `student2`, open `/users/{student1Id}` | 404 "Profile not found" each time |
| 18 | Edge | As a user who is Admin and Teacher, open `student3` | Full view |
| 19 | Edge | Change `teacher1`'s display name while a classroom chat has old messages | Old messages keep the old name (004) |

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run test
npm run build
```
