# Quickstart: Validate the Public Course Catalog

**Feature**: [spec.md](./spec.md) | **Contract**: [contracts/catalog-api.md](./contracts/catalog-api.md) | **Date**: 2026-12-05

This is how to prove the feature works end to end once it is built. It isn't an implementation guide.

## Prerequisites

- The local services are running from `compose.yaml` (PostgreSQL, Redis).
- The migrations are applied, including `AddCourseSessionCatalogIndex`:

  ```powershell
  dotnet ef database update --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api
  ```

- The dev users are seeded from User Secrets (005). Use a Teacher account to create data. Never paste
  passwords into logs or docs.
- The API is running (`dotnet run --project src/EducationPlatform.Api`), and so is the frontend
  (`npm run dev` in `frontend/education-platform-web`).

## 1. Automated gates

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
```

**Expected**: everything passes. The catalog unit tests cover SC-002 and SC-004. The integration tests
cover FR-003, FR-004, FR-005 and FR-008.

## 2. Seed data (as a Teacher)

Through the existing API or UI, create:

| Course | Status | Sessions |
|--------|--------|----------|
| A | Published | one Scheduled in 2 days, one Scheduled in 9 days, one Cancelled tomorrow |
| B | Published | one Scheduled tomorrow, one Completed last week |
| C | Published | none |
| D | Draft | one Scheduled tomorrow |
| E | Archived | – |

## 3. List as a guest (US1)

```powershell
curl.exe -s http://localhost:<api-port>/api/catalog/courses | ConvertFrom-Json | ConvertTo-Json -Depth 5
```

**Expected**:
- The order is B, A, C. B is soonest; C has no date, so it comes last. D and E are missing (FR-001,
  FR-004, SC-004).
- A has `upcomingSessionCount: 2`, and its `nextSessionStartsAt` is the session in 2 days. The cancelled
  session is ignored (FR-003).
- C has `nextSessionStartsAt: null` and `upcomingSessionCount: 0`.
- No item has an email, a `teacherId` or any other user ID (FR-007, SC-002).
- `?page=0` and `?pageSize=101` each return 400.

## 4. Details as a guest (US2)

```powershell
curl.exe -s -o NUL -w "%{http_code}" http://localhost:<api-port>/api/catalog/courses/<D-id>
curl.exe -s -o NUL -w "%{http_code}" http://localhost:<api-port>/api/catalog/courses/<E-id>
curl.exe -s -o NUL -w "%{http_code}" http://localhost:<api-port>/api/catalog/courses/00000000-0000-0000-0000-000000000001
curl.exe -s http://localhost:<api-port>/api/catalog/courses/<A-id>
```

**Expected**:
- 404 three times, with identical bodies (FR-006).
- A returns its full Markdown `description` and two sessions, both `Scheduled`. The Cancelled one is
  missing. No session has a `description` (FR-005).
- Start a session of B (as the Teacher, within its start window). B's details then show it as `Live`. B's
  list item no longer counts it as the next session.

## 5. Rate limit (FR-008)

```powershell
1..61 | ForEach-Object { curl.exe -s -o NUL -w "%{http_code} " http://localhost:<api-port>/api/catalog/courses }
```

**Expected**: 60 responses of `200`, then `429`. Check the 429 headers with `curl.exe -i`: there is a
`Retry-After` header and `Content-Type: application/problem+json`. Wait for the window to pass before you
continue.

## 6. Guest to student in the browser (US3, SC-001)

1. In a private window, open `/catalog`. You see the guest layout with no sidebar, cards in the order B,
   A, C, and "No sessions planned yet" on C.
2. Open A. The description renders as Markdown. Typing `<script>alert(1)</script>` into the description
   beforehand shows it as text or nothing, never running it (001 FR-018). Times are shown in local time
   with the time zone.
3. Press "Log in to enroll". The URL is `/login?returnTo=/catalog/<A-id>`.
4. Follow "Create account". The URL keeps `returnTo`. Register a new account.
5. **Expected**: you are signed in and back on `/catalog/<A-id>` with "Enroll" active, without typing
   the address again. Enroll and confirm; the page shows "Enrolled" and the recording notice (002).
   Time the whole flow: under 3 minutes (SC-001).
6. Try `/login?returnTo=//evil.example`, `/login?returnTo=https://evil.example` and
   `/login?returnTo=/\evil.example`. After login, you land on `/` every time (FR-009).
7. As the Teacher, remove that student from A. As the student, reload `/catalog/A`. The button now says
   "You were removed from this course". As a Teacher or Admin, the button is hidden (FR-011).
8. Switch the language to ro and ru. Every catalog label, button state, empty state and error message is
   translated.

## 7. Performance (SC-003)

1. Seed 1,000 Published courses, each with a few sessions, into a throwaway database. Use a script, or
   loop the existing create, publish and session endpoints.
2. Warm up with 10 requests, then time 100 list requests:

   ```powershell
   $t = 1..100 | ForEach-Object { (Measure-Command { curl.exe -s -o NUL http://localhost:<api-port>/api/catalog/courses?page=$(Get-Random -Min 1 -Max 50) }).TotalMilliseconds } | Sort-Object
   $t[94]
   ```

   Lower the rate limit or space the requests out so the 429 doesn't skew the numbers.
3. **Expected**: the 95th percentile is under 300 ms. If it isn't, apply research R7 (30-second output
   cache on the list) and measure again. Running `EXPLAIN ANALYZE` on the generated SQL should show
   `IX_CourseSessions_CourseId_Status_StartsAt` being used.
4. Drop the throwaway database afterwards.
