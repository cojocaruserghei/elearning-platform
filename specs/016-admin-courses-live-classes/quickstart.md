# Quickstart: Validate 016

## Prerequisites

- Compose services running (`docker compose up -d`: PostgreSQL, Redis, LiveKit, Mailpit, ClamAV, RustFS).
- API and web started from `.claude/launch.json` (`api` on 5253, `web` on 5173), or
  `dotnet run --project src/EducationPlatform.AppHost`.
- Seeded accounts: an Admin, two Teachers (teacher1, teacher2) and a Student enrolled in a course of each.
  Passwords come from user secrets; sign in through the browser.
- At least one Draft, one Published and one Archived course, owned by different teachers.

## Automated checks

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

## Scenarios

### S1. Navigation by role (US4, FR-001–FR-003)

1. Sign in as the Admin. Expected: menu shows Courses (labelled "Courses"), Live classes, Schedule,
   Users; no "Browse courses", no "Students".
2. Open `/students`. Expected: lands on the dashboard.
3. Sign in as teacher1. Expected: "My Courses", "Browse courses" and "Students" are shown.
4. Give a user both Admin and Teacher (Users page) and sign in as them. Expected: same as step 1.

### S2. One courses list (US1, FR-004–FR-008)

1. As the Admin open Courses. Expected: Draft, Published and Archived courses of several teachers, each
   with status and teacher name.
2. Type part of a title in lowercase. Expected: only matching courses; the address has `search=`.
3. Add status Draft and a teacher. Expected: only courses matching all three; reload keeps them.
4. Search for `%`. Expected: "No course matches these filters" with Clear filters (no SQL wildcard
   behaviour), and Clear filters shows everything again.
5. Choose New course, create one. Expected: it appears in the list.
6. Open a Published course. Expected: management view with its actions.
7. Open `/catalog` and `/catalog/<published id>`. Expected: redirected to `/courses` and
   `/courses/<id>`.
8. Sign out and open `/catalog`. Expected: public catalog as before.
9. API check: `GET /api/courses?status=Bogus` returns 400.

### S3. Live classes and Finish (US2, FR-009–FR-014, FR-016)

1. As teacher1 and teacher2 start one session each (within the start window).
2. As the Admin open Live classes. Expected: both listed with course, session, teacher, start time,
   running time.
3. Choose Finish on one, then Cancel. Expected: still listed and live.
4. Choose Finish, confirm. Expected: toast "Session finished"; it leaves the list; on its course page the
   session is Completed; any recording stops (013).
5. In a second tab finish the other session as teacher2, then confirm Finish on it in the Admin tab
   without reloading. Expected: "This session has already ended." and the list refreshes.
6. Start a session and wait up to 60 seconds with the page open. Expected: it appears without reloading.
7. Sign in as teacher1 and open Live classes. Expected: the placeholder as before.
8. API check: `GET /api/course-sessions/live` as teacher1 returns 403.

### S4. Watch a session (US3, FR-015–FR-015f)

1. As teacher1 start a session, turn on the camera and send two chat messages (via the API or a test
   client, since the full classroom screen doesn't exist yet).
2. As the Admin choose Join on it. Expected: teacher1's video shows within 10 seconds and audio plays (or
   "Turn on sound" appears); the two messages are shown; there are no camera, microphone, screen-share or
   chat controls.
3. Send another message as teacher1. Expected: it appears on the Admin's screen within about 3 seconds.
4. From teacher1's side, check what participants see: in a LiveKit client connected as teacher1 (for
   example the LiveKit Meet sample with a pass from `POST /api/classrooms/<id>/join`), the participant
   list doesn't include the Admin; and the hub's `ParticipantsUpdated` list doesn't include them, with no
   `ParticipantJoined` for them. LiveKit's server API still lists hidden participants, so don't use it
   for this check.
5. Choose Leave. Expected: back on Live classes; the session is still live.
6. Join again, restart LiveKit (`docker compose restart livekit`) and wait for "Connection lost", then
   choose Retry. Expected: it reconnects with a new pass. Then finish the session as teacher1. Expected:
   "This session has ended" with Back.
7. While watching, remove the Admin role from the watching user in another browser (Users page). Expected:
   within about 3 seconds the screen disconnects and shows "You no longer have access" with Back.
8. API checks: `POST /api/classrooms/<id>/watch` as teacher1 returns 403; on a closed classroom as the
   Admin returns 409.
9. Check the API log. Expected: one "started watching classroom" line with the Admin's id, and no token
   or URL.

### S5. Translations (FR-018, SC-005)

Switch the language to Română and Русский and repeat S1, S2 step 4, S3 step 3 and S4 step 2. Expected: no
untranslated key is shown.
