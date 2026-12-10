# Quickstart: Validate Admin Assigns the Teacher (027)

## Prerequisites

- Local stack running from the Aspire AppHost (PostgreSQL, Redis, Mailpit) and the frontend dev server
  (`npm run dev` in `frontend/education-platform-web`).
- Migration `AddCourseTeacherChanges` applied (the API applies migrations at startup in Development).
- Seeded users: one Admin, Teachers A, B and C (all active), one Student. Teacher B has email notifications on,
  Teacher A has them off.
- A Published course "Algebra 101" owned by Teacher A, with one enrolled student and two upcoming Scheduled
  sessions. Teacher B owns "Physics 1" with a Scheduled session that overlaps the first Algebra session by 30
  minutes, and another that starts exactly when the second Algebra session ends.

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

| # | Steps | Expected | Spec |
|---|-------|----------|------|
| 1 | As Admin, open Algebra 101, Details tab | Teacher A's name and "Change teacher" | US1 #1, FR-001 |
| 2 | Open the dialog, search | Active teachers; Teacher A marked and not selectable | US1 #2 |
| 3 | Select Teacher B | Warning lists one clash (first Algebra session with the Physics session); the back-to-back one is not listed | US1 #8, FR-016 |
| 4 | Select Teacher C | No warning | FR-016 |
| 5 | Select Teacher B, confirm | Success message; Details shows Teacher B; history shows one entry (Admin, now, A → B) | US1 #3, FR-015 |
| 6 | As Teacher B (app open) | Live toast "Algebra 101 was assigned to you"; opening it shows the course page; email in Mailpit with the course link | US2 #1, #3 |
| 7 | As Teacher A | Notification "Algebra 101 was moved to another teacher", not a link; no email | US2 #2, #3 |
| 8 | As the Student | No notification | FR-014 |
| 9 | Teacher A had the course page open before step 5; click any action | "You no longer own this course", back to the course list | US3 #1 |
| 10 | As Teacher A, open `/courses/{id}` | "Not available" page | US3 #2 |
| 11 | As Teacher B, start a session of Algebra 101; as Admin, try to change the teacher | "End the live session first"; nothing changes; no notification; no history entry | US3 #4, FR-013 |
| 12 | `PUT /api/courses/{id}/teacher` with the current teacher | 400 "The course already has this teacher." | R2 |
| 13 | As Teacher B, call the PUT, teacher-clashes and teacher-changes routes | 403 each | FR-004 |
| 14 | Archive the course; as Admin open Details | Teacher shown, no "Change teacher" | US1 #6 |
| 15 | Deactivate Teacher C after assigning them a course; as Admin open Courses | "Inactive teacher" badge on that course; "Inactive teacher only" shows only it, also combined with search and sort | US1 #10, FR-017 |
| 16 | As Teacher or Student, open Courses | No badge, no inactive filter; `teacherIsActive` is null in the response | FR-017 |
| 17 | Reassign a course whose former teacher is deactivated | Succeeds; only the new teacher is notified | FR-009 |
| 18 | Create a Draft, reassign it, delete it | Delete succeeds; its history entries are gone | data-model.md |
| 19 | Switch the UI to ro and ru | Dialog, badge, filter, history and both notifications are translated | FR-011 |

## Known limitation

A session started in the same instant as a teacher change can pass the live-session check (research R3). The
former teacher is then refused on their next classroom join because access compares the course's teacher.
