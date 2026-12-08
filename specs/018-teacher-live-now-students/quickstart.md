# Quickstart: "Live Now" Page and Teacher "Students" Page (018)

Validation guide. The API contracts are in [contracts/](contracts/), the data rules in
[data-model.md](data-model.md).

## Prerequisites

- Services running: `docker compose up -d` (Postgres, Redis, LiveKit, RustFS, Mailpit).
- The API and the web app running as usual (`http://localhost:5173`).
- Test accounts from the dev seed or user secrets:
  - Teacher **T1**, with courses A and B (B archived after step S3.1).
  - Teacher **T2**, with course C.
  - Students **S1**, **S2**, **S3**, and **S4**, who is both a Teacher and a Student.
- Sessions on A at these times:
  - A1: now + 10 min.
  - A2: today later.
  - A3: tomorrow.
  - A4: in 3 days.
  - A5: in 10 days.
  - A6: today, cancelled.
- C1 on C: today.

## S1. Teacher Live Now (US1, US2)

1. Sign in as T1. The menu shows "Live Now" (en), and its ro and ru labels after switching the language.
2. Open Live Now. The live section says "No session is live right now". "Next 7 days" lists A1 and A2
   under Today, A3 under Tomorrow and A4 under its date, each with hours and duration. A5, A6 and C1 are
   absent.
3. A1 shows Start (its window opened 5 minutes before the 15-minute lead). A2 shows no Start yet.
4. Press Start on A1. Within a few seconds A1 appears under the live section with a running time and Join.
5. Press Join. The classroom opens as the teacher (017).
6. In another tab, finish A1 from the classroom. Within one minute the first tab shows it gone.
7. Change A2's start to now + 2 h in the course page. Live Now shows the new hours after the next refresh.

## S2. Student Live Now (US3)

1. Enroll S1 in A. Start A2 as T1 (or wait for its window).
2. Sign in as S1. The menu shows "Live Now". The live section lists A2 with Join and no Start. The upcoming
   list shows A's sessions, none with Start.
3. Join opens the classroom as a participant.
4. Withdraw S1 from A. After a refresh, A's sessions are gone and both empty states show.
5. Sign in as S4, who teaches a course and is enrolled in A. Both sets are listed, each session once. Start
   appears only on S4's own sessions.

## S3. Teacher Students page (US4)

1. Set up the enrollments:
   - S1 enrolled in A and B.
   - S2 enrolled in A, then withdrew.
   - S3 enrolled only in C (T2).
   - T1 removes S1 from B, then archives B.
2. Sign in as T1 and open Students:
   - S1 is listed with A "Enrolled" and B "Left" and "Archived".
   - S2 is listed with A "Left".
   - S3 is not listed.
3. Search "s2" (part of the name; emails are not shown or searched for teachers): only S2 remains. Clear it.
4. Filter course B: only S1. Filter status Left: only S2. Clear filters: everyone again.
5. Open S1's name: the limited profile opens (014).
6. Deactivate S2 as an Admin: S2 shows "Inactive".
7. Sign in as an Admin: `/students` still redirects (016), and the menu label is "Live Classes" with the
   016 page.
8. Large list (SC-006): enroll about 500 test students in course A (for example with a short SQL or
   dev-seed script against the local database only), then time how long it takes to find one by part of
   their name. It should take under 10 seconds from typing to the row showing, and the response should
   take under 500 ms (plan.md Performance Goals). Remove the test enrollments afterwards.

## S4. API checks

With a teacher's token:

- `GET /api/me/live-now` returns `live` and `upcoming` as in [contracts/live-now-api.md](contracts/live-now-api.md).
- `GET /api/me/students?status=bad` returns 400.
- `GET /api/me/students?pageSize=51` returns 400.
- `GET /api/me/students?courseId=<C's id>` returns an empty `items`.

With a student's token:

- `GET /api/me/students` returns 403.

## S5. Quality gates

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npm test
```
