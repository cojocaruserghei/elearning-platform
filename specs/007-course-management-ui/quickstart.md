# Quickstart: Course Management UI

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Contract**: [contracts/course-management-api.md](./contracts/course-management-api.md)

A run guide that proves the feature works end to end. Use test accounts from your user secrets or seed
data; never paste credentials into the spec or logs.

## 1. Prerequisites

- Docker running (PostgreSQL, Redis and LiveKit from `compose.yaml`)
- .NET SDK per `global.json`, Node per `frontend/education-platform-web/package.json`
- Four test accounts: an Admin, two Teachers (A and B) and a Student

## 2. Automated checks

From the repository root:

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
npm run build
npm run test
```

Expected: all pass. `npm run test` includes the SC-003 Markdown test and the SC-002 error-mapping test.

## 3. Start the stack

```powershell
dotnet run --project src/EducationPlatform.AppHost
```

```powershell
npm run dev
```

## 4. Teacher picker endpoint (FR-010)

1. As Admin, `GET /api/users/teachers` → 200; every item has only `id` and `displayName`, and only
   active Teachers appear.
2. `GET /api/users/teachers?search=<part of Teacher A's name>` → Teacher A only.
3. As Teacher A → 403. Without a token → 401.
4. `pageSize=0` or `pageSize=101` → 400.

## 5. Create a course (US1)

1. As Student, open `/courses`: no "New course" button. Open `/courses/new` directly: sent away by the
   role guard.
2. As Teacher A, open `/courses` and press "New course".
3. Leave the title empty, then type 201 characters: the error shows before sending and the counter is
   red. Paste 4001 characters into the description: same.
4. Enter a title and a Markdown description (a heading, a list, a link), check Preview, save.
5. Expected: back on `/courses`, a "Course created" toast, and the new course first with a Draft badge.
6. As Admin, open `/courses/new`: the teacher picker is required. Pick Teacher B and save; the course
   belongs to Teacher B.

## 6. Edit and change status (US2)

1. As Teacher A, open the Draft: tabs Details, Sessions and Students are shown. No Invitations, Materials
   or FAQ tab (research R1).
2. Edit the title, save: a toast, and the new title on the page.
3. Publish (confirm): badge Published; Unpublish and Archive are offered, Publish and Delete are not.
4. Plan a session (§8), start it so it is Live, then try Archive: the message reads "End the live session
   first". Complete the session, then Archive: the page turns read-only.
5. As Admin, open the Archived course: "Restore to Draft" is offered and works. As Teacher A it is not.
6. As Student with an Active enrollment, open the course: the student view (description, sessions), no
   tabs.

## 7. Delete a Draft (US3)

1. Create a Draft, delete it from its card (confirm): it disappears from the list.
2. Create a Draft with one session and try Delete: "This course has content. Archive it instead."
3. Published and Archived cards have no Delete.

## 8. Sessions (US4, FR-008)

1. In the Sessions tab, plan a session for tomorrow 10:00 local time, one hour long. The note about
   notifying enrolled students is shown.
2. `GET /api/courses/{id}/sessions` shows `startsAt` in UTC, shifted by your time zone offset.
3. Try a start in the past: the 400 message shows on the form and the input is kept.
4. Plan an overlapping session: the 409 overlap message shows on the form.
5. Reschedule with an empty reason: blocked. With a reason: saved, new time listed.
6. Cancel with a reason: status Cancelled, no actions left.
7. Plan a session starting in 10 minutes: "Start" is offered; start it, then "Complete" is offered.

## 9. Students (US5)

1. As Student, enroll in Teacher A's Published course from the catalog.
2. As Teacher A, Students tab: the student is listed as Active with display name, no email.
3. Remove (confirm): status Removed, "Lift block" offered. As Admin, the email is also shown.
4. Lift block (confirm): the student can enroll again from the catalog.

## 10. Edge cases

1. Open the same course in two tabs as Teacher A. Archive in one; save details in the other: the
   conflict message shows and the page reloads the course as Archived.
2. As Admin, reassign the course to Teacher B while Teacher A's page is open. Teacher A's next action
   shows "You no longer own this course".
3. Edit the title without saving, switch to Sessions: "Discard your changes?" appears. Reload the page:
   the browser's leave prompt appears.

## 11. Security and language (SC-002, SC-003, FR-009)

1. Save a description containing `<script>alert(1)</script>`, `<img src=x onerror=alert(1)>` and
   `[x](javascript:alert(1))`. Open the course and the catalog page: no alert, the HTML shows as text,
   and the link is not clickable.
2. Switch the language to ro, then ru, and repeat a create, a 409 and a 403: every label, toast and
   error is translated, and no raw status code or English server text appears.

## 12. Timing (SC-001)

As a new Teacher, time creating a course and planning its first session from the course list. Expected:
under 2 minutes.
