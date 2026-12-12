# Quickstart: Admin Dashboard

**Feature**: [spec.md](spec.md) | **Contract**: [contracts/admin-dashboard-api.md](contracts/admin-dashboard-api.md)

How to check the feature end to end once it is built.

## Prerequisites

- Local services running (`compose.yaml`) and the API started through the Aspire AppHost.
- Frontend dev server running from `frontend/education-platform-web` (`npm run dev`).
- An Admin, a Teacher and a Student account (the dev seed or accounts you create).

## Automated checks

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj --filter "FullyQualifiedName~AdminDashboard"
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "FullyQualifiedName~AdminDashboard"
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
```

From `frontend/education-platform-web`:

```powershell
npm run lint
npm run build
npx vitest run src/features/admin-dashboard src/pages/AdminDashboardPage.test.tsx src/components/layout/HomeRoute.test.tsx
```

The integration tests seed the data of each user story's Independent Test (spec.md) and assert the exact figures.

## Manual scenarios

1. **US1, headline figures**: sign in as the Admin and open `/`. The Admin dashboard shows course status counts that
   match the "All courses" list filtered by status, enrolled + not enrolled = active students, recording time and
   count, and document count and size.
2. **US1, access**: sign in as the Teacher, then the Student. `/` shows their usual dashboard; `/admin/dashboard`
   is refused. Calling `GET /api/admin/dashboard/summary` with their token returns 403.
3. **US2, size groups and top 5**: enroll the Student in one Published course. "Courses by enrolled students" moves
   one course from "0" to "1–10"; the course appears in "Top 5 courses"; selecting it opens its management page.
4. **US3, trend**: with "Last 30 days", today's point shows the enrollment from step 3. Register a new student
   account and press "Refresh": today's registrations go up by one. Switch to "Last 12 weeks" and "Last 12 months":
   12 points each, the last one the current week or month.
5. **Time zone**: call the trend endpoint with `timeZone=Pacific/Kiritimati` and with `timeZone=Pacific/Pago_Pago`
   near midnight UTC; the same enrollment falls on different `periodStart` dates. An unknown time zone returns 400.
6. **States**: stop the API and reload the page: each section shows its error with "Try again". On an empty
   database each section shows its empty message and the figures show 0.
7. **Accessibility**: tab through the page; each chart's "Show as table" toggle and trend points are reachable, and
   each chart has a table view with the same values.
8. **Languages**: switch to ro and ru; all dashboard text, units and numbers are translated and formatted.

## Expected performance

With 1,000 courses, 10,000 students and 100,000 enrollments seeded, each of the three endpoints answers well within
3 seconds (SC-002). If the trend is slow, see research R8 for the index fallback.

## Outcome (2026-12-12)

Checked in the browser with the API running on its own against a throwaway PostgreSQL and Redis with seeded data, not
through the Aspire AppHost.

| Scenario | Outcome |
|----------|---------|
| 1. Headline figures | Pass: the figures match the seeded data |
| 2. Access | Pass: 401 without a token, 403 as Teacher and Student. An Admin whose role was removed lands on the Teacher dashboard, and `/admin/dashboard` sends them to `/` |
| 3. Size groups and top 5 | Pass with seeded enrollments; enrolling through the app was not tried. A top course opens its management page |
| 4. Trend | Pass with seeded data for 30 days, 12 weeks and 12 months; this week's values match a direct count. Registering through the app was not tried |
| 5. Time zone | Pass in the integration tests; an unknown zone returned 400 from the running API |
| 6. States | Pass: empty messages without data; with one query broken its sections alone show the error and "Try again" loads them |
| 7. Accessibility | Pass: focus, arrow keys and table views checked; no screen reader was used |
| 8. Languages | Pass in en, ro and ru, also at phone width |
