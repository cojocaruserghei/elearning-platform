# Research: Admin Dashboard

**Feature**: [spec.md](spec.md) | **Plan**: [plan.md](plan.md) | **Date**: 2026-12-11

The Technical Context had no open NEEDS CLARIFICATION items after `/speckit-clarify`. The decisions below settle how
the figures are computed and shown.

## R1. One read repository across features

- **Decision**: add `Application/AdminDashboard/Interfaces/IAdminDashboardReadRepository` with one method per
  figure group, implemented by `Infrastructure/Persistence/Repositories/AdminDashboardReadRepository` directly on
  `EducationPlatformDbContext` (which is the Identity context, so user and role tables are reachable).
- **Rationale**: the figures join Courses, Enrollments, Recordings, Materials and Identity users. A dedicated
  read-only interface keeps that SQL in one place and mirrors `ICatalogReadRepository` (006). Reusing
  `ICourseRepository`, `IEnrollmentRepository` and `IIdentityService` would load entities or pages just to count
  them.
- **Alternatives considered**: extending each feature's repository with a count method (scatters one screen over
  five interfaces, and Identity counts would need a new `IIdentityService` member anyway); a database view
  (a migration for no gain at this scale).

## R2. What each figure counts

- **Decision**:
  - Courses by status: `GROUP BY Status` over all courses.
  - Students: accounts that are active (`IsActive`) and have the `Student` role (whatever other roles they have);
    "enrolled" = such accounts with an `EXISTS` Active enrollment; "not enrolled" = total − enrolled.
  - Recordings: `Status = Ready`; count and `SUM(COALESCE(DurationSeconds, 0))`.
  - Documents: course materials with `ScanStatus <> Infected`; count and `SUM(SizeBytes)`. Materials are hard
    deleted, so deleted ones are gone already.
  - Course size groups: one Active-enrollment count per Published or Archived course (`LEFT JOIN` so 0 is
    included); the handler puts each into a group (R4).
  - Top 5: Published or Archived courses with at least one Active enrollment, ordered by count descending, then
    title, then ID; with the teacher's display name from the users table.
  - Trend: enrollments by `EnrolledAt` (any status); registrations by user `CreatedAt` for accounts with the
    `Student` role, active or not.
- **Rationale**: matches the spec and its clarifications (Session 2026-12-11) and uses only columns that exist.
- **Alternatives considered**: counting "enrolled" with a `COUNT(DISTINCT StudentId)` over enrollments (would count
  deactivated students, which FR-004 excludes).

## R3. Grouping the trend by period in the Admin's time zone

- **Decision**: the client sends its IANA time zone (`Intl.DateTimeFormat().resolvedOptions().timeZone`). The
  validator accepts it only if `TimeZoneInfo.TryFindSystemTimeZoneById` finds it. `TrendPeriods` (R4) turns the range
  into the UTC instant at which each period starts, and the repository counts rows between those instants with
  `width_bucket(ts, @starts)` in a parameterized SQL query, filtered to `ts >= @starts[0]`. No SQL text depends on
  the request, and weeks start on Monday because `TrendPeriods` builds them that way (FR-010).
- **Rationale**: the counting stays in the database (at most 30 rows per series come back), and one place, covered by
  unit tests, decides where a period starts, including days whose midnight a clock change skips or repeats. The
  existing `OutgoingEmailStore` already uses `FromSql`, so raw SQL is an accepted pattern.
- **Alternatives considered**: `date_trunc(<unit>, ts AT TIME ZONE @tz)` in SQL (the first choice in planning; .NET
  and PostgreSQL would each work out the periods, from their own time zone data, and could disagree); loading every
  timestamp and grouping in C# (up to 100,000 rows for 12 months); grouping in UTC (days would be wrong for Admins
  away from UTC, against FR-010).

## R4. Size groups and empty periods are Application rules

- **Decision**: `CourseSizeGroups.Assign(IEnumerable<int> counts)` returns the four groups 0, 1–10, 11–50, 51+ in
  order with zero groups kept. `TrendPeriods.Build(range, now, timeZone)` lists the period starts (today and the 29
  days before; this ISO week and the 11 before; this month and the 11 before) with the instant each one starts;
  `TrendPeriods.Fill` fills periods the database did not return with zero.
- **Rationale**: these are the rules the acceptance tests check (US2, US3); as plain C# they get unit tests without
  a database.
- **Alternatives considered**: `CASE` buckets and `generate_series` in SQL (works, but only integration tests could
  cover the rules).

## R5. Three endpoints, not one

- **Decision**: `GET /api/admin/dashboard/summary`, `GET /api/admin/dashboard/course-enrollments`,
  `GET /api/admin/dashboard/trend?range=Last30Days&timeZone=Europe/Chisinau`, all `AdminOnly`. Each response has
  `generatedAt`.
- **Enum handling**: as in the Courses DTOs, enums cross the API as strings (`status.ToString()`). The trend request
  carries `range` as a string; the query validator parses it into `TrendRange` (case-insensitive) and an unknown value
  fails validation, which `ValidationExceptionHandler` turns into a 400.
- **Rationale**: FR-012 needs each section to load and fail on its own, and the trend reloads alone when the range
  changes. The split matches the three API Surface rows in the spec.
- **Alternatives considered**: one endpoint for everything (one failure blanks the page; the range change reloads
  every figure).

## R6. Charts without a new dependency

- **Decision**: small SVG components in the feature: a donut for course status, a bar chart for size groups, a two
  line chart for the trend. Each has a "Show as table" toggle rendering `ChartDataTable`, labels with values on the
  chart, distinct dash patterns and markers per series (not only color), and focusable points with
  `aria-label` text.
- **Rationale**: three simple shapes do not justify a chart library and its bundle size; FR-013 is easier to meet
  with markup we control. No dependency to justify under the constitution.
- **Alternatives considered**: Recharts or Chart.js (larger bundle, canvas-based charts need extra work for
  FR-013).

## R7. Where Admins see it

- **Decision**: `HomeRoute` renders `AdminDashboardPage` when the signed-in user has the Admin role, else
  `DashboardPage` as today. `/admin/dashboard` renders the same page inside `RoleProtectedRoute
  allowedRoles={['Admin']}`. The existing "Dashboard" navigation item (`/`, all roles) is the Admin's link.
- **Rationale**: matches clarification 2 (FR-002) with no change to the navigation model; the direct address gives
  US1 scenario 5 a refused page for others.
- **Alternatives considered**: a separate "Admin dashboard" navigation item (two items that open the same page for
  Admins).

## R8. No cache, no new index

- **Decision**: compute on each request; no server cache and no migration. Frontend queries use a 60 second
  `staleTime` and a "Refresh" button that refetches all three.
- **Rationale**: the counts are aggregates over at most about 100,000 rows; `Enrollments` already has indexes on
  `StudentId` and `CourseId`, `Courses` on `Status`, recordings on `Status`. SC-002's 3 seconds leaves a wide
  margin. The spec allows figures up to 1 minute old, which the `staleTime` uses on the client only.
- **Alternatives considered**: a Redis cache (more moving parts and a staleness rule for no measured need); indexes
  on `EnrolledAt` and user `CreatedAt` (add later with a migration if the integration timing check shows a need).

## R9. Formatting

- **Decision**: `Intl.NumberFormat` for counts with the Admin's language; durations as "12 h 30 min" from seconds
  (translated unit labels); sizes through the existing `src/lib/format-bytes.ts` (`formatBytes`, binary steps,
  translated units); period labels with `Intl.DateTimeFormat` (day: "11 Dec", week: "Week of 7 Dec", month:
  "Dec 2026").
- **Rationale**: FR-014; reusing `formatBytes` keeps sizes identical to the materials feature (012).
- **Alternatives considered**: decimal units (would not match sizes elsewhere in the app).
