# Quickstart: Schedule UI

**Feature**: [spec.md](./spec.md) | **Contracts**: [API](./contracts/my-course-sessions-api.md),
[page](./contracts/schedule-page.md)

## 1. Prerequisites

- **Local services**: `docker compose up -d` (PostgreSQL, Redis, LiveKit, Mailpit), with migrations
  applied. 010 adds none.
- **Running app**: the API on `http://localhost:5253` and the web app on `http://localhost:5173`. Both
  are in `.claude/launch.json` as `api` and `web`.
- **Test accounts** (all local, test-only):
  - **Teacher T**, owning Published courses A and B.
  - **Student S**, Active in A and B.
  - **Student W**, who withdrew from A.
  - **User D**, with both the Teacher and the Student role. D teaches course C and is Active in A.
  - **An Admin**.
- **Sessions**:
  - In A: one Scheduled session this week, one Scheduled session next month, and one session
    crossing local midnight.
  - In B: one Scheduled session that overlaps a session in A.
  - In A: one Cancelled session and one Completed session.
  - In C: one Scheduled session this week.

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

Expected: everything passes, including the `calendar.ts` tests for DST and midnight crossing.

## 3. API (contract)

As S, D and the Admin, call `GET /api/me/course-sessions` with a 7-day range:

| Call | Expected |
|------|----------|
| `?from&to&status=Scheduled&status=Live` | Only Scheduled and Live sessions. Proves the repeated `status` binds |
| `?from&to&status=Live` | Only Live sessions (one value, as before) |
| `?from&to&status=Nope` | 400 |
| a 63-day range | 400 |
| as D | Sessions from C (`isTeaching: true`) and A (`isTeaching: false`), each once |
| as S | A and B, `isTeaching: false` |
| as W | No sessions from A |
| as Admin | Every course's sessions; `isTeaching` true only for courses the Admin owns |

## 4. Month and week (US1)

As S, open `/schedule`.

- **Month view**:
  - The current month shows A's and B's upcoming sessions.
  - Each entry shows course, session, local times and teacher (AC1, AC2).
  - The time zone label matches the machine's zone (FR-003).
  - The Cancelled and Completed sessions don't show (AC6).
- **Week view**:
  - Sessions sit at their local times.
  - The overlapping A and B sessions sit side by side.
  - The midnight-crossing session spans both days.
- **Navigation**: Previous, Next and Today move the view. In the Network tab, each request spans at
  most 62 days (AC4, FR-002). Reloading keeps `?view` and `?date`.
- **Narrow screens**: at 375 px wide, the week view shows one day and the arrows move by a day (AC3).
- **Languages**: switch to ro and ru. Month and weekday names, dates and all labels change (FR-007).
- **Withdrawal**: as W, A's sessions don't appear (AC5).
- **Clicking a session**: opens `/courses/{courseId}` (FR-006).
- **Empty state**: move to a month with no sessions to see "No sessions planned" with a link to
  `/courses`.
- **Errors**: stop the API to see the error and Retry. Start it again, and Retry loads the data.

## 5. Live and refresh (US2)

- **Going Live**: keep `/schedule` open as S. As T, start A's session. Within 60 seconds, S's page
  marks it Live without a reload (AC2, SC-002).
- **Join**: hidden, because the classroom page doesn't exist yet (AC3, 004 Gap 12).
- **Background tab**: with the tab hidden, the Network tab shows no refetches. They resume when the tab
  is visible again.
- **Rescheduling**: reschedule a session as T. The open page shows the new time on the next refresh.

## 6. Teachers and Admins (US3)

- **Teacher**: as T, the calendar shows A's and B's sessions, with no "Teaching" label (all are
  theirs) (AC1).
- **Both roles**: as D, sessions from C carry "Teaching", and A's don't (AC2).
- **Admin**: as Admin, the calendar shows every course's sessions (AC3).

## 7. Timing

- **SC-001**: with about 20 sessions this week, a cold load of `/schedule` shows them in under 2
  seconds. Measure from navigation to the first entry painted, in the Performance panel.
