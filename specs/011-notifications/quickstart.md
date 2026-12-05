# Quickstart: Notifications

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Contracts**: [contracts/notifications-api.md](./contracts/notifications-api.md), [contracts/notification-publisher.md](./contracts/notification-publisher.md), [contracts/configuration.md](./contracts/configuration.md)

A run guide that proves the feature works end to end. Use the test accounts from your user secrets
(an Admin, a Teacher and a Student), and never paste credentials, tokens or unsubscribe links into the
spec or logs.

## 1. Prerequisites

- `docker compose up -d` (PostgreSQL, Redis, Mailpit). Mailpit UI at `http://localhost:8025`.
- Migrations applied: `dotnet ef database update --project src/EducationPlatform.Infrastructure
  --startup-project src/EducationPlatform.Api`
- API on `http://localhost:5253`, frontend on `http://localhost:5173`.
- A published course owned by the Teacher, with the Student enrolled (Active).

## 2. Automated checks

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

Expected: all pass, including the two-run digest test (SC-002) and the 009 template set test with the
four new email types.

## 3. Session changes reach the bell and the inbox (US1, US3, SC-001)

1. As the Teacher, create a session in the course for tomorrow.
2. As the Student, in another browser profile: within 60 seconds the bell shows 1. Mailpit shows a
   "new session" email to the Student within 2 minutes.
3. Open the dropdown: the item names the course, the session and its time. Opening the dropdown doesn't
   change the count.
4. Click the item: it's marked read (count 0) and the course opens on the Sessions tab.
5. As the Teacher, reschedule the session with a reason, then cancel it with a reason. The Student gets
   both notifications and both emails, each with its reason. The Teacher gets none.
6. As the Teacher, remove the Student from the course, then create another session. The Student gets
   nothing.

## 4. List and mark all read (US1)

1. Create about 25 notifications (several session changes).
2. The dropdown shows the latest 20, newest first; "See all" opens `/notifications` with paging.
3. "Mark all as read" sets the count to 0.
4. Hide the tab (switch tabs) for 2 minutes and watch the network panel: no unread-count requests while
   hidden; one when you come back.

## 5. Morning digest (US2, SC-002)

1. Create a session today between 07:00 and 24:00 UTC (later than now) in the Teacher's course.
2. Trigger `notifications.daily-digest` from the Hangfire dashboard (`/hangfire`, Recurring Jobs).
3. The Teacher gets one `DailyDigest` with the session under "You teach today"; the Student gets one
   under "Your sessions today". Mailpit has one digest email each, with times labeled UTC.
4. Trigger the job again: nothing new in the app or in Mailpit.
5. A user with no sessions today gets nothing.

The digest covers the run's UTC date. A run that happens after midnight UTC (a missed 07:00 run caught
up later) covers the new day.

## 6. Email preference and unsubscribe (US4, SC-003)

1. As the Student, open `/settings`: "Email notifications" is on. Turn it off.
2. As the Teacher, create a session: the Student's bell shows it, and Mailpit gets **no** email.
3. Turn it back on. Create another session: the email arrives.
4. Open that email in Mailpit:
   - The headers have `List-Unsubscribe` (an API URL) and `List-Unsubscribe-Post: List-Unsubscribe=One-Click`.
   - The footer link opens `/unsubscribe?token=…` without logging in. The page asks first; nothing
     changes until you click the button. After the click it confirms and links to `/settings`.
5. `/settings` now shows the switch off.
6. Change one character of the token and open the page again: clicking gives the "link isn't valid"
   message, and nothing changes.
7. POST to the header's URL with the body `List-Unsubscribe=One-Click` (as a mail client would): 204.
8. Send 11 unsubscribe requests within a minute: the 11th gets 429.

## 7. Own notifications only (Roles & Access)

1. As the Student, copy a notification ID.
2. As the Teacher, `POST /api/me/notifications/{that id}/read` → 404.

## 8. Deactivated users and retention (Edge Cases, FR-009)

1. As Admin, deactivate the Student. Create a session: no notification row and no email for them.
2. Set a notification's `CreatedAt` to 181 days ago in PostgreSQL and trigger `notifications.cleanup`:
   it's deleted; newer ones stay.

## 9. Configuration safety

1. `git grep -n "Secret" -- "*.json"` shows only the development key in `appsettings.Development.json`.
2. Start the API with `ASPNETCORE_ENVIRONMENT=Production` and the development key → startup fails
   naming `Notifications:Unsubscribe:Keys`.
