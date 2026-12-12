# Implementation Plan: Admin Dashboard

**Branch**: `028-admin-dashboard` | **Date**: 2026-12-11 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/028-admin-dashboard/spec.md`

## Summary

Admins get a read-only dashboard on the home address that summarizes the whole platform: courses by status,
enrolled and not enrolled students, Ready recording time and count, course document count and size, courses grouped
by number of enrolled students (0, 1–10, 11–50, 51+) with a top 5 list, and a trend chart of enrollments and student
registrations by day, week or month in the Admin's time zone.

Backend: one new Application feature, `AdminDashboard`, with three Admin-only queries (summary, course enrollments,
trend) behind one read repository implemented in Infrastructure over the existing tables (research R1, R2). No
entity, no migration. PostgreSQL counts the trend between period starts computed in Application (R3); the size
groups and zero-filled periods are built in Application too, so they are unit-tested (R4). Three thin endpoints under
`/api/admin/dashboard/` (R5).

Frontend: a new `admin-dashboard` feature with three TanStack Query hooks, small SVG chart components with a table
view each, no new chart dependency (R6). `HomeRoute` shows the Admin dashboard to Admins and the current dashboard to
everyone else; `/admin/dashboard` is the direct, Admin-only address (R7). Translations in en, ro and ru.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: existing only: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql,
ASP.NET Identity; frontend: React 19, TanStack Query 5, React Router 7, i18next, lucide-react. No chart library is
added (R6).

**Storage**: PostgreSQL 17, read only: `Courses`, `Enrollments`, `SessionRecordings`, `CourseSessions`,
`CourseMaterials`, and the Identity user and role tables. No new table or index (R8).

**Testing**: xUnit + Moq (`tests/EducationPlatform.UnitTests`) for handlers, validators, grouping and endpoints;
Postgres-backed integration tests (`tests/EducationPlatform.IntegrationTests`, existing `PostgresFixture`) for the
read repository's SQL; architecture tests; Vitest for the frontend

**Target Platform**: Web API (Kestrel, orchestrated by Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application (new `AdminDashboard` feature: interface, read models, three queries, grouping
rules), Infrastructure (read repository, DI registration), Api (three endpoints and DTOs), Web (new feature, page,
home route, route, i18n). Domain is not touched.

**Schema change**: No

**Performance Goals**: every section within 3 seconds at 1,000 courses, 10,000 students and 100,000 enrollments
(SC-002). Each query is a handful of aggregate SQL statements over indexed or small tables; no row lists are
loaded except one integer per Published or Archived course (R2).

**Constraints**: Admin only, checked in the handler and by the `AdminOnly` policy (FR-001, SC-004); read only, no
writes and no notifications (FR-015); periods in the Admin's IANA time zone, weeks starting Monday (FR-010);
figures as of the request, with the server time returned as `generatedAt` (FR-011).

**Scale/Scope**: 3 queries, 3 endpoints, 1 read repository; about 7 new frontend components, 1 page, 3 hooks.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: interface, read models and use cases in Application; the EF/SQL read repository in
  Infrastructure; endpoints in Api. Application uses no EF types; time zone validation uses the BCL
  `TimeZoneInfo` only. No new project reference.
- [x] **II. Domain**: no domain change; nothing is written.
- [x] **III. Use cases**: one folder per query (`GetDashboardSummary`, `GetCourseEnrollmentStats`,
  `GetEnrollmentTrend`) with Query, Handler, Result and Error; `GetEnrollmentTrend` has a validator for the range
  and time zone. Forbidden is a `Result.Failure`. `TimeProvider` gives "now" for `generatedAt` and the trend's
  current period; `ICurrentUser` gives the role.
- [x] **IV. Endpoints**: one sealed FastEndpoints class per query in `Api/Endpoints/AdminDashboard/`, DTOs in
  `DTO/`, `Policies("AdminOnly")`, `Forbidden` → 403, validation → 400 through the existing pipeline, unknown error →
  `InvalidOperationException`.
- [x] **V. Persistence**: the read repository lives in `Infrastructure/Persistence/Repositories/` behind
  `IAdminDashboardReadRepository`; no schema change, so no configuration or migration.
- [x] **VI. Tests**: unit tests for the three handlers (success and Forbidden), the trend validator, the size-group
  and period-filling rules, and the three endpoints; integration tests for each repository method against Postgres.
- [x] **VII. Frontend**: `src/features/admin-dashboard/{api,hooks,components}` + `types.ts`, `src/pages/
  AdminDashboardPage.tsx`, all HTTP through `api-client`, query-key factory `adminDashboardQueryKeys`,
  `RoleProtectedRoute` for `/admin/dashboard`, keys in en, ro and ru.
- [x] **VIII. Realtime**: not touched; the dashboard has no live updates (spec Assumptions).
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit and architecture tests, integration tests for the
  repository, `npm run lint`, `npm run build` and Vitest.

Post-design re-check (after Phase 1): still all pass. The design adds no entity, no new dependency and no
exception to the rules, so Complexity Tracking stays empty.

## Project Structure

### Documentation (this feature)

```text
specs/028-admin-dashboard/
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R9
├── data-model.md        # Phase 1: read models and counting rules
├── quickstart.md        # Phase 1: how to check it end to end
├── contracts/
│   └── admin-dashboard-api.md   # Phase 1: the three endpoints
└── tasks.md             # Phase 2 (/speckit-tasks, not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   └── AdminDashboard/                                            # NEW
│       ├── Interfaces/IAdminDashboardReadRepository.cs
│       ├── Models/DashboardCounts.cs, TopCourseRow.cs, PeriodCount.cs,
│       │   TrendRange.cs, TrendPeriod.cs, TrendCounts.cs, CourseSize.cs, CourseSizeGroup.cs
│       ├── CourseSizeGroups.cs                                    # 0 / 1–10 / 11–50 / 51+ rule
│       ├── TrendPeriods.cs                                        # range → periods, zero filling
│       └── UseCases/Queries/
│           ├── GetDashboardSummary/{Query,QueryHandler,Result,Error}.cs
│           ├── GetCourseEnrollmentStats/{Query,QueryHandler,Result,Error}.cs
│           └── GetEnrollmentTrend/{Query,QueryHandler,QueryValidator,Input,Result,Error}.cs
├── EducationPlatform.Infrastructure/
│   ├── Persistence/Repositories/AdminDashboardReadRepository.cs    # NEW
│   └── DependencyInjection.cs                                     # MODIFIED: register the repository
└── EducationPlatform.Api/
    └── Endpoints/AdminDashboard/                                  # NEW
        ├── GetDashboardSummaryEndpoint.cs
        ├── GetCourseEnrollmentStatsEndpoint.cs
        ├── GetEnrollmentTrendEndpoint.cs
        └── DTO/DashboardSummaryResponse.cs, CourseEnrollmentStatsResponse.cs,
            EnrollmentTrendRequest.cs, EnrollmentTrendResponse.cs

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/AdminDashboard/                                # NEW: handlers, validator, groups, periods
│   └── Api/Endpoints/AdminDashboard/                              # NEW: three endpoints
└── EducationPlatform.IntegrationTests/
    └── AdminDashboard/                                            # NEW: repository, HTTP access, performance

frontend/education-platform-web/src/
├── features/admin-dashboard/                                      # NEW
│   ├── api/admin-dashboard-api.ts
│   ├── hooks/use-dashboard-summary.ts, use-course-enrollment-stats.ts, use-enrollment-trend.ts,
│   │   use-element-width.ts
│   ├── components/StatCard.tsx, CourseStatusChart.tsx, CourseSizeChart.tsx,
│   │   TopCoursesList.tsx, EnrollmentTrendChart.tsx, ChartDataTable.tsx, ChartWithTable.tsx,
│   │   TrendRangeSelector.tsx, DashboardSection.tsx
│   ├── chart-colors.ts, chart-scale.ts
│   ├── format.ts                                                  # duration and period labels (sizes: lib/format-bytes.ts)
│   └── types.ts
├── pages/AdminDashboardPage.tsx                                   # NEW
├── components/layout/HomeRoute.tsx                                # MODIFIED: Admins get AdminDashboardPage
├── components/layout/AppHeader.tsx                                # MODIFIED: the Admin dashboard's subtitle
├── App.tsx                                                        # MODIFIED: /admin/dashboard, Admin only
└── i18n/locales/{en,ro,ru}/translation.json                       # MODIFIED: adminDashboard.* keys
```

**Structure Decision**: a new Application feature folder, because the dashboard reads across Courses, Enrollments,
Recordings, Materials and Identity and belongs to none of them. The read repository follows the
`ICatalogReadRepository` precedent (006): a read-only interface in Application, an EF/SQL implementation in
Infrastructure. The existing "Dashboard" navigation item already points at `/` for every role, so it becomes the
Admin's link to the Admin dashboard and `navigation.ts` does not change (R7).

## Complexity Tracking

No violations; nothing to justify.
