---

description: "Task list for 028: Admin dashboard"
---

# Tasks: Admin Dashboard

**Input**: Design documents from `/specs/028-admin-dashboard/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/admin-dashboard-api.md, quickstart.md

**Tests**: Constitution Principle VI and plan.md: unit tests for handlers (success + `Forbidden`), the trend validator,
the size-group and period rules, and the endpoints; Postgres integration tests for each read repository method
(the SQL is the risky part, research R2 and R3); Vitest for the frontend components, page and home route.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Application | `src/EducationPlatform.Application/AdminDashboard/{Interfaces,Models,UseCases/Queries/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/Repositories/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/Endpoints/AdminDashboard/` (+ `DTO/`) |
| Unit tests | `tests/EducationPlatform.UnitTests/{Application/AdminDashboard,Api/Endpoints/AdminDashboard}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/AdminDashboard/` |
| Frontend | `frontend/education-platform-web/src/{features/admin-dashboard/{api,hooks,components},pages,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "FullyQualifiedName~AdminDashboard"
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

No migration: this feature does not change the schema (plan.md, research R8).

---

## Phase 1: Setup

**Purpose**: Make sure the local environment can build and run the feature

- [X] T001 Start the local stack from the Aspire AppHost (src/EducationPlatform.AppHost) and confirm Docker is running for the Postgres integration test fixture (tests/EducationPlatform.IntegrationTests/PostgresFixture.cs)
- [X] T002 Confirm the baseline is green: `dotnet build EducationPlatform.slnx`, unit tests, and `npm run build` in frontend/education-platform-web

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The empty read repository, the API client module with query keys, and the shared section and table
components that every story's section uses.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T003 Create `IAdminDashboardReadRepository` (read-only, documented as such, no methods yet; each story adds its own) in src/EducationPlatform.Application/AdminDashboard/Interfaces/IAdminDashboardReadRepository.cs (research R1)
- [X] T004 Create the sealed `AdminDashboardReadRepository(EducationPlatformDbContext)` implementing it, reads project to plain values, so nothing is tracked, in src/EducationPlatform.Infrastructure/Persistence/Repositories/AdminDashboardReadRepository.cs and register it as scoped in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T003)
- [X] T005 [P] Add a test-data helper that creates courses with a status and teacher, students (active or not, with a `CreatedAt`), enrollments (status, `EnrolledAt`), Ready and other recordings, and clean and infected materials, modelled on tests/EducationPlatform.IntegrationTests/Catalog/CatalogData.cs, in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardData.cs
- [X] T006 [P] Create `adminDashboardQueryKeys` (all, summary, courseEnrollments, trend(range, timeZone)) per contracts/admin-dashboard-api.md "Frontend query keys" in frontend/education-platform-web/src/features/admin-dashboard/api/admin-dashboard-api.ts, using `src/lib/api-client.ts`, and an empty frontend/education-platform-web/src/features/admin-dashboard/types.ts
- [X] T007 [P] Create `DashboardSection` (title, optional actions, loading placeholder, empty message, error message with "Try again" calling `refetch`; FR-012) in frontend/education-platform-web/src/features/admin-dashboard/components/DashboardSection.tsx with tests in DashboardSection.test.tsx
- [X] T008 [P] Create `ChartDataTable` (caption, column headers, rows; used as every chart's table view, FR-013) in frontend/education-platform-web/src/features/admin-dashboard/components/ChartDataTable.tsx
- [X] T009 [P] Create `formatDuration(seconds, t)` ("12 h 30 min", translated units) and `formatPeriodLabel(periodStart, range, language)` (day, "Week of …", month; research R9) with tests in frontend/education-platform-web/src/features/admin-dashboard/format.ts and format.test.ts
- [X] T010 [P] Add the `adminDashboard.*` keys shared by all sections (title, subtitle, refresh, loadedAt, tryAgain, loadError, showTable, showChart, hours/minutes units) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: `dotnet build` and architecture tests pass; `npm run build` and `npm test` pass

---

## Phase 3: User Story 1 - The Admin sees the platform at a glance (Priority: P1) 🎯 MVP

**Goal**: Admins see course status counts, enrolled and not enrolled students, Ready recording time and count, and
document count and size on the home address; everyone else is refused.

**Independent Test**: spec.md US1 Independent Test: 3 Draft / 5 Published / 2 Archived courses, 10 active students
of whom 6 are enrolled, 4 Ready recordings of 30 minutes, 7 clean 2 MB documents → 3 / 5 / 2 (10), 6 and 4, "2 h 0 min"
across 4, 7 documents and 14 MB.

### Tests for User Story 1

- [X] T011 [P] [US1] Integration tests for `GetCountsAsync`: the US1 Independent Test data, plus deactivated students left out, a student with only Withdrawn enrollments counted as not enrolled, a student who withdrew and re-enrolled in the same course counted once, Failed/Processing/Deleted recordings left out, infected materials left out, materials still being scanned counted, Teachers and Admins never counted, in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardReadRepositoryTests.cs
- [X] T012 [P] [US1] Handler tests (success with derived total and not-enrolled count never negative; `Forbidden` for Teacher and Student, repository not called) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/GetDashboardSummaryQueryHandlerTests.cs
- [X] T013 [P] [US1] Endpoint tests (200 with the contract shape; 403 for `Forbidden`) in tests/EducationPlatform.UnitTests/Api/Endpoints/AdminDashboard/GetDashboardSummaryEndpointTests.cs

### Implementation for User Story 1

- [X] T014 [P] [US1] Add the `DashboardCounts` record with every field of data-model.md `DashboardCounts` (`DraftCourses`, `PublishedCourses`, `ArchivedCourses`, `ActiveStudents`, `EnrolledStudents`, `ReadyRecordings`, `RecordedSeconds`, `Documents`, `DocumentBytes`) in src/EducationPlatform.Application/AdminDashboard/Models/DashboardCounts.cs
- [X] T015 [US1] Add `GetCountsAsync` to the interface and implement it with aggregate queries following the rules of data-model.md `DashboardCounts` (one row per figure group; students via the Identity user-role join on role name `IdentityRules.StudentRole`; research R2) in src/EducationPlatform.Application/AdminDashboard/Interfaces/IAdminDashboardReadRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/AdminDashboardReadRepository.cs (depends on T014)
- [X] T016 [P] [US1] Add `GetDashboardSummaryQuery`, `GetDashboardSummaryResult` (counts, derived `TotalCourses` and `NotEnrolledStudents`, `GeneratedAt`) and `GetDashboardSummaryError` (`Forbidden`) in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetDashboardSummary/
- [X] T017 [US1] Implement `GetDashboardSummaryQueryHandler` (Admin check with `ICurrentUser.IsInRole(IdentityRules.AdminRole)`, `GeneratedAt` from `TimeProvider`, derived figures per data-model.md `DashboardCounts` "Derived in the handler") in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetDashboardSummary/GetDashboardSummaryQueryHandler.cs (depends on T015, T016)
- [X] T018 [P] [US1] Add `DashboardSummaryResponse` (courses, students, recordings, documents, generatedAt) per contracts/admin-dashboard-api.md "GET /api/admin/dashboard/summary" in src/EducationPlatform.Api/Endpoints/AdminDashboard/DTO/DashboardSummaryResponse.cs
- [X] T019 [US1] Add `GetDashboardSummaryEndpoint` (`GET /api/admin/dashboard/summary`, `Policies("AdminOnly")`, `Forbidden` → 403, other errors throw) in src/EducationPlatform.Api/Endpoints/AdminDashboard/GetDashboardSummaryEndpoint.cs (depends on T017, T018)
- [X] T020 [P] [US1] Add `DashboardSummary` types and `getDashboardSummary()` to frontend/education-platform-web/src/features/admin-dashboard/types.ts and api/admin-dashboard-api.ts (contract shape)
- [X] T021 [US1] Add `useDashboardSummary` (60 s `staleTime`, research R8) in frontend/education-platform-web/src/features/admin-dashboard/hooks/use-dashboard-summary.ts (depends on T020)
- [X] T022 [P] [US1] Create `StatCard` (label, main value, secondary line, icon; large values with thousand separators without overflow) in frontend/education-platform-web/src/features/admin-dashboard/components/StatCard.tsx
- [X] T023 [P] [US1] Create `CourseStatusChart` (SVG donut, one segment per status with count and share, total in the middle, labels on the chart so color is not the only cue, "Show as table" via `ChartDataTable`, "No courses yet" when total is 0) with tests in frontend/education-platform-web/src/features/admin-dashboard/components/CourseStatusChart.tsx and CourseStatusChart.test.tsx
- [X] T024 [US1] Create `AdminDashboardPage` with the header ("Refresh" invalidating `adminDashboardQueryKeys.all`, "Data loaded at" from `generatedAt`, FR-011), the four stat cards (enrolled, not enrolled, recording time with count via `formatDuration`, documents with size via `formatBytes` from src/lib/format-bytes.ts) and the course status chart, each inside `DashboardSection`, with tests for loaded, empty and error states; when any dashboard query returns 403 (the Admin role was removed while the page was open, spec Edge Cases), read the cached current user again, so the surrounding route sends the user to their own dashboard, with a test for that redirect; in frontend/education-platform-web/src/pages/AdminDashboardPage.tsx and AdminDashboardPage.test.tsx (depends on T021–T023)
- [X] T025 [US1] Show `AdminDashboardPage` to Admins and `DashboardPage` to everyone else in frontend/education-platform-web/src/components/layout/HomeRoute.tsx (use src/features/auth/hooks/use-signed-in-admin.ts or `useCurrentUser`), extending frontend/education-platform-web/src/components/layout/HomeRoute.test.tsx (research R7; depends on T024)
- [X] T026 [US1] Add the route `/admin/dashboard` wrapped in `RoleProtectedRoute allowedRoles={['Admin']}` in frontend/education-platform-web/src/App.tsx (depends on T024)
- [X] T027 [P] [US1] Add the US1 keys (section titles, card labels, "{{count}} recordings", "{{count}} documents", status names if not already present, empty messages "No courses yet", "No recordings yet", "No documents yet") to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: As an Admin `/` shows the four cards and the status chart with the US1 figures; Teachers and Students
see their usual dashboard and are refused `/admin/dashboard` and the endpoint (403)

---

## Phase 4: User Story 2 - The Admin sees which courses attract students (Priority: P2)

**Goal**: A chart of Published and Archived courses grouped by number of enrolled students (0, 1–10, 11–50, 51+)
and a "Top 5 courses" list that opens the course.

**Independent Test**: spec.md US2 Independent Test: 8 Published courses with 60, 12, 9, 9, 5, 3, 1, 0 Active
enrollments → groups 1 / 5 / 1 / 1; top 5 = 60, 12, 9, 9 (by title), 5.

### Tests for User Story 2

- [X] T028 [P] [US2] Integration tests for `GetActiveEnrollmentCountsAsync` (one value per Published or Archived course, 0 included, Draft and Withdrawn left out, a re-enrolled student counted once, Active enrollments of deactivated students still counted) and `GetTopCoursesAsync` (order by count, title, ID; at most 5; courses with 0 left out; a course back in Draft with enrollments left out; teacher name; deactivated students' Active enrollments still counted) in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardReadRepositoryTests.cs (depends on T011 for the file)
- [X] T029 [P] [US2] Tests for `CourseSizeGroups.Assign` (boundaries 0, 1, 10, 11, 50, 51; four groups always, in order; empty input gives four zeros; sum equals input count) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/CourseSizeGroupsTests.cs
- [X] T030 [P] [US2] Handler tests (success with groups and the top 5; `Forbidden`) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/GetCourseEnrollmentStatsQueryHandlerTests.cs
- [X] T031 [P] [US2] Endpoint tests (200 with `sizeGroups` keys and bounds and `topCourses` with `status` as string; 403) in tests/EducationPlatform.UnitTests/Api/Endpoints/AdminDashboard/GetCourseEnrollmentStatsEndpointTests.cs

### Implementation for User Story 2

- [X] T032 [P] [US2] Add `CourseSizeGroup` (data-model.md `CourseSizeGroup.Key`, `CourseSizeGroup.CourseCount`) and `TopCourseRow` (data-model.md `TopCourseRow.CourseId`, `TopCourseRow.Title`, `TopCourseRow.Status`, `TopCourseRow.TeacherDisplayName`, `TopCourseRow.EnrolledStudents`) in src/EducationPlatform.Application/AdminDashboard/Models/CourseSizeGroup.cs and TopCourseRow.cs
- [X] T033 [US2] Implement `CourseSizeGroups.Assign(IEnumerable<int>)` with the bounds of data-model.md `CourseSizeGroup.Key` in src/EducationPlatform.Application/AdminDashboard/CourseSizeGroups.cs (research R4; depends on T032)
- [X] T034 [US2] Add `GetActiveEnrollmentCountsAsync` and `GetTopCoursesAsync(int count)` to the interface and implement them (left join for zero counts; order and limit per data-model.md `TopCourseRow`; teacher display name via the users table) in src/EducationPlatform.Application/AdminDashboard/Interfaces/IAdminDashboardReadRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/AdminDashboardReadRepository.cs (depends on T032)
- [X] T035 [P] [US2] Add `GetCourseEnrollmentStatsQuery`, `GetCourseEnrollmentStatsResult` (groups, top courses, `GeneratedAt`) and `GetCourseEnrollmentStatsError` (`Forbidden`) in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetCourseEnrollmentStats/
- [X] T036 [US2] Implement `GetCourseEnrollmentStatsQueryHandler` (Admin check, groups via `CourseSizeGroups`, top 5 in rank order) in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetCourseEnrollmentStats/GetCourseEnrollmentStatsQueryHandler.cs (depends on T033–T035)
- [X] T037 [P] [US2] Add `CourseEnrollmentStatsResponse` (`sizeGroups` with `key`, `minStudents`, `maxStudents`, `courseCount`; `topCourses`; `generatedAt`) per contracts/admin-dashboard-api.md in src/EducationPlatform.Api/Endpoints/AdminDashboard/DTO/CourseEnrollmentStatsResponse.cs
- [X] T038 [US2] Add `GetCourseEnrollmentStatsEndpoint` (`GET /api/admin/dashboard/course-enrollments`, `AdminOnly`, `Forbidden` → 403) in src/EducationPlatform.Api/Endpoints/AdminDashboard/GetCourseEnrollmentStatsEndpoint.cs (depends on T036, T037)
- [X] T039 [P] [US2] Add `CourseEnrollmentStats` types and `getCourseEnrollmentStats()` to frontend/education-platform-web/src/features/admin-dashboard/types.ts and api/admin-dashboard-api.ts, and `useCourseEnrollmentStats` (60 s `staleTime`, research R8) in hooks/use-course-enrollment-stats.ts
- [X] T040 [P] [US2] Create `CourseSizeChart` (SVG bar chart, four bars in order with values on the bars, groups are not links, "Show as table", empty message when there are no Published or Archived courses) with tests in frontend/education-platform-web/src/features/admin-dashboard/components/CourseSizeChart.tsx and CourseSizeChart.test.tsx
- [X] T041 [P] [US2] Create `TopCoursesList` (rank, title linking to `/courses/{id}`, teacher name, status, enrolled count; "No enrollments yet" when empty) with tests in frontend/education-platform-web/src/features/admin-dashboard/components/TopCoursesList.tsx and TopCoursesList.test.tsx
- [X] T042 [US2] Add the "Courses by enrolled students" section (chart and top 5 side by side, stacked on narrow screens) inside `DashboardSection` to frontend/education-platform-web/src/pages/AdminDashboardPage.tsx and extend AdminDashboardPage.test.tsx (depends on T039–T041)
- [X] T043 [P] [US2] Add the US2 keys (section title, group labels "0", "1–10", "11–50", "51+", "Top 5 courses", column headers, "No enrollments yet") to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: The US2 Independent Test figures show; selecting a top course opens its management page

---

## Phase 5: User Story 3 - The Admin follows growth over time (Priority: P2)

**Goal**: A trend chart of enrollments and student registrations per day, week or month in the Admin's time zone.

**Independent Test**: spec.md US3 Independent Test: 3 registrations and 5 enrollments today, 2 and 1 ten days ago →
"Last 30 days" shows 30 points with those values and zeros elsewhere.

### Tests for User Story 3

- [X] T044 [P] [US3] Integration tests for `GetTrendCountsAsync`: day, week (Monday start) and month grouping; withdrawn enrollments counted; deactivated students counted as registrations; Teachers not counted; an enrollment just before midnight UTC falling on different local dates for `Pacific/Kiritimati` and `Pacific/Pago_Pago`; rows before the range start left out; in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardReadRepositoryTests.cs (depends on T028 for the file)
- [X] T045 [P] [US3] Tests for `TrendPeriods.Build` (30 days / 12 weeks / 12 months, oldest first, last is the current period, Monday week start, month starts, a daylight-saving change inside the range, zero filling) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/TrendPeriodsTests.cs
- [X] T046 [P] [US3] Validator tests (`range` missing → `Last30Days`, case-insensitive values accepted, unknown value rejected; `timeZone` missing, longer than 64 characters or unknown rejected; `Europe/Chisinau` accepted) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/GetEnrollmentTrendQueryValidatorTests.cs
- [X] T047 [P] [US3] Handler tests (zero-filled periods, totals as sums, `Forbidden`) in tests/EducationPlatform.UnitTests/Application/AdminDashboard/GetEnrollmentTrendQueryHandlerTests.cs
- [X] T048 [P] [US3] Endpoint tests (200 contract shape with `periodStart` as `yyyy-MM-dd`; 403) in tests/EducationPlatform.UnitTests/Api/Endpoints/AdminDashboard/GetEnrollmentTrendEndpointTests.cs

### Implementation for User Story 3

- [X] T049 [P] [US3] Add `TrendRange` (values, units and period counts of data-model.md `TrendRange`) and `PeriodCount` (data-model.md `PeriodCount.PeriodStart`, `PeriodCount.Enrollments`, `PeriodCount.Registrations`) in src/EducationPlatform.Application/AdminDashboard/Models/TrendRange.cs and PeriodCount.cs
- [X] T050 [US3] Implement `TrendPeriods.Build(TrendRange, DateTimeOffset now, TimeZoneInfo)` returning the ordered periods with the UTC instant each one starts, and the zero-filling merge, in src/EducationPlatform.Application/AdminDashboard/TrendPeriods.cs (research R4; depends on T049)
- [X] T051 [US3] Add `GetTrendCountsAsync(IReadOnlyList<DateTimeOffset> periodStarts)` to the interface and implement it with parameterized `SqlQuery` counting between the starts with `width_bucket` (research R3), one query per series, in src/EducationPlatform.Application/AdminDashboard/Interfaces/IAdminDashboardReadRepository.cs and src/EducationPlatform.Infrastructure/Persistence/Repositories/AdminDashboardReadRepository.cs (depends on T049)
- [X] T052 [P] [US3] Add `GetEnrollmentTrendQuery` (`Range` as string, `TimeZone`), `GetEnrollmentTrendResult` (range, time zone, periods, totals, `GeneratedAt`) and `GetEnrollmentTrendError` (`Forbidden`) in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetEnrollmentTrend/
- [X] T053 [US3] Add `GetEnrollmentTrendQueryValidator` implementing data-model.md "Validation rules" for `range` and `timeZone` in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetEnrollmentTrend/GetEnrollmentTrendQueryValidator.cs (depends on T052)
- [X] T054 [US3] Implement `GetEnrollmentTrendQueryHandler` (Admin check, parse range, resolve the time zone, `TrendPeriods.Build` with `TimeProvider`, repository call, zero filling, totals) in src/EducationPlatform.Application/AdminDashboard/UseCases/Queries/GetEnrollmentTrend/GetEnrollmentTrendQueryHandler.cs (depends on T050, T051, T053)
- [X] T055 [P] [US3] Add `EnrollmentTrendRequest` (`Range`, `TimeZone` from the query string) and `EnrollmentTrendResponse` per contracts/admin-dashboard-api.md "GET /api/admin/dashboard/trend" in src/EducationPlatform.Api/Endpoints/AdminDashboard/DTO/
- [X] T056 [US3] Add `GetEnrollmentTrendEndpoint` (`GET /api/admin/dashboard/trend`, `AdminOnly`, `Forbidden` → 403; validation → 400 through `ValidationExceptionHandler`) in src/EducationPlatform.Api/Endpoints/AdminDashboard/GetEnrollmentTrendEndpoint.cs (depends on T054, T055)
- [X] T057 [P] [US3] Add `EnrollmentTrend` types, `getEnrollmentTrend(range, timeZone)` and `useEnrollmentTrend(range)` (60 s `staleTime`, research R8; time zone from `Intl.DateTimeFormat().resolvedOptions().timeZone`) in frontend/education-platform-web/src/features/admin-dashboard/types.ts, api/admin-dashboard-api.ts and hooks/use-enrollment-trend.ts
- [X] T058 [P] [US3] Create `EnrollmentTrendChart` (SVG two-line chart with legend and range totals; the two series differ by dash pattern and marker, not only color; points focusable with an `aria-label` giving period and both values, tooltip on hover and focus; "Show as table"; "No enrollments or registrations in this period" when both totals are 0) with tests in frontend/education-platform-web/src/features/admin-dashboard/components/EnrollmentTrendChart.tsx and EnrollmentTrendChart.test.tsx
- [X] T059 [US3] Add the trend section with a range selector ("Last 30 days" default, "Last 12 weeks", "Last 12 months") inside `DashboardSection` to frontend/education-platform-web/src/pages/AdminDashboardPage.tsx and extend AdminDashboardPage.test.tsx (range change refetches only the trend) (depends on T057, T058)
- [X] T060 [P] [US3] Add the US3 keys (section title, series names "Enrollments" and "Student registrations", range names, totals, empty message) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: The US3 Independent Test figures show for each range; an unknown time zone returns 400

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: Checks that span all three stories

- [X] T061 [P] HTTP integration tests for the three endpoints (401 without a token, 403 as Teacher and Student, 200 as Admin) modelled on tests/EducationPlatform.IntegrationTests/Catalog/CatalogEndpointsHttpTests.cs in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardEndpointsHttpTests.cs
- [X] T062 [P] Seed 1,000 courses, 10,000 students and 100,000 enrollments in an integration test and assert each repository method returns within 3 seconds (SC-002), in tests/EducationPlatform.IntegrationTests/AdminDashboard/AdminDashboardPerformanceTests.cs; if it fails, add the index fallback of research R8 as a migration
- [X] T063 Check accessibility across the page: keyboard order, every chart's table view, focus visible on points and toggles, headings in order, no information by color alone (FR-013, SC-005) in frontend/education-platform-web/src/pages/AdminDashboardPage.tsx and the components in src/features/admin-dashboard/components/
- [X] T064 Check en, ro and ru have the same `adminDashboard.*` keys and that numbers, durations, sizes and dates format per language (FR-014) in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json
- [X] T065 Run every quality gate in "Commands" above (format, build, unit, integration `AdminDashboard`, architecture, lint, build, Vitest) and fix any failure
- [X] T066 Walk through specs/028-admin-dashboard/quickstart.md manual scenarios 1–8 and record the outcome; set **Status** in specs/028-admin-dashboard/spec.md to Implemented

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies
- **Foundational (Phase 2)**: depends on Setup; blocks all user stories
- **User Stories (Phases 3–5)**: each depends only on Foundational. US2 and US3 add their own section to the page
  created in US1 (T024), so their page tasks (T042, T059) come after T024; everything else in US2 and US3 can run
  before or alongside US1
- **Polish (Phase 6)**: after the stories you ship

### User Story Dependencies

- **US1 (P1)**: Foundational only. MVP
- **US2 (P2)**: Foundational; T042 needs T024 (page) from US1
- **US3 (P2)**: Foundational; T059 needs T024 (page) from US1

### Within Each User Story

- Tests first, failing, then models → rules → repository → query → handler → DTO → endpoint → frontend types and
  hook → components → page → translations
- Repository integration tests share one file: T011, T028 and T044 edit it in that order

### Parallel Opportunities

- Foundational: T005–T010 in parallel after T003–T004 (backend) or immediately (frontend)
- Each story: all test tasks marked [P] together; models, DTOs, frontend types and standalone components marked [P]
  together
- With two developers: one takes the backend of US2 and US3 while the other builds US1's page; then each adds a
  section

---

## Parallel Example: User Story 1

```text
# Tests together:
T011 Integration tests for GetCountsAsync
T012 GetDashboardSummaryQueryHandlerTests
T013 GetDashboardSummaryEndpointTests

# Then independent pieces together:
T014 DashboardCounts model
T016 Query, Result, Error
T018 DashboardSummaryResponse
T020 Frontend types and API call
T022 StatCard
T023 CourseStatusChart
T027 US1 translations
```

## Parallel Example: User Story 2

```text
T029 CourseSizeGroupsTests      T030 handler tests      T031 endpoint tests
T032 models                     T035 query files        T037 response DTO
T039 frontend types and hook    T040 CourseSizeChart    T041 TopCoursesList
```

## Parallel Example: User Story 3

```text
T045 TrendPeriodsTests   T046 validator tests   T047 handler tests   T048 endpoint tests
T049 models              T052 query files       T055 DTOs
T057 frontend types and hook                    T058 EnrollmentTrendChart
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 Setup, Phase 2 Foundational
2. Phase 3 (US1): headline figures and status chart on the Admin's home page
3. **Stop and validate** with the US1 Independent Test and quickstart scenarios 1, 2, 6
4. Ship: Admins already have a useful dashboard

### Incremental Delivery

1. Setup + Foundational
2. US1 → validate → ship (MVP)
3. US2 → validate (quickstart 3) → ship
4. US3 → validate (quickstart 4, 5) → ship
5. Polish (T061–T066)

### Agent Ownership (AGENTS.md)

- **Backend**: T003–T005, T011–T019, T028–T038, T044–T056, T061, T062
- **Frontend**: T006–T010, T020–T027, T039–T043, T057–T060, T063, T064
- The contract hand-off is contracts/admin-dashboard-api.md; Backend ships the DTOs before Frontend fills types.ts
