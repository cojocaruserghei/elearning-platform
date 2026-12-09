# Quickstart: Enrollment Notifications for Teachers (025)

How to check the feature end to end. Contracts: [contracts/student-enrolled-notification.md](contracts/student-enrolled-notification.md).

## Prerequisites

- Local services running (`docker compose -p lan up -d` or `docker compose up -d`), including Mailpit.
- The API and the web app running.
- A teacher with a Published course, and two or three Student accounts. Sign the teacher in at
  `http://localhost:5173` and the students at `http://127.0.0.1:5173` (or another browser), so the sessions stay
  apart.
- The teacher's email notifications on (Profile).

## Automated checks

From the repository root:

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`: `npm run lint`, `npm run build`, `npm test`.

## Scenarios

### S1. One student enrolls (US1, FR-001–FR-004, SC-001, SC-003)

1. With the teacher's app open, a student enrolls from the course page.
2. Expected within 5 seconds, without a reload: the bell count goes up by 1, a toast and sound, the text
   "{student} enrolled in {course}".
3. Click it: the course opens on its Students tab with the student listed.

### S2. Invitation and re-enrollment (US1 scenarios 4–5)

1. The teacher invites a student; the student accepts. Expected: "{student} accepted your invitation to
   {course}".
2. A student leaves the course, then enrolls again. Expected: an enrollment notification as in S1.

### S3. Failed attempts (FR-007, SC-002)

Try to enroll in a Draft course, or twice in the same course. Expected: no new notification for the teacher.

### S4. Combining (US2, FR-005, SC-004)

1. Without opening the bell, three students enroll in the same course within 5 minutes. Expected: one
   notification, "{latest} and 2 other students enrolled in {course}", updated live.
2. Read it, then enroll a fourth student within the same 5 minutes. Expected: a new unread notification.
3. Enroll in a second course of the same teacher. Expected: a separate notification.

### S5. Email (US3, FR-006, SC-004)

1. After S1, wait 5 minutes. Expected in Mailpit (`http://localhost:8025`): one email in the teacher's language,
   naming the student and course, with a link to the Students tab and an unsubscribe link.
2. After S4.1, wait 5 minutes. Expected: one email for the three students.
3. Turn the teacher's email notifications off, enroll another student, wait 5 minutes. Expected: the in-app
   notification only, no email.

### S6. Privacy and languages (FR-002, FR-009, SC-005)

1. Check the notification, toast and email: no student email address appears (beyond a display name the
   student chose).
2. Switch the teacher's language to ro and ru: the text and plurals ("2 alți studenți", "2 других студента")
   read correctly.

### S7. Who is notified (FR-008)

Sign in as an Admin and as another teacher during S1. Expected: neither gets the notification.
