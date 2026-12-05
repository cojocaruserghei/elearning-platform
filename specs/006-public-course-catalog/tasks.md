---

description: "Task list for 006 Public Course Catalog"
---

# Tasks: Public Course Catalog

**Input**: Design documents from `specs/006-public-course-catalog/`:
- [plan.md](./plan.md)
- [spec.md](./spec.md)
- [research.md](./research.md)
- [data-model.md](./data-model.md)
- [contracts/catalog-api.md](./contracts/catalog-api.md)
- [quickstart.md](./quickstart.md)

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Constitution Principle VI expects unit tests for new handlers, validators and endpoints: the
success path and each `Error` value. Research R12 adds integration tests (Testcontainers) for the read
repository and the rate limit. SC-002 and SC-004 are checked by endpoint tests. The frontend has no test
framework (a constitution gap), so the quickstart checks it by hand.

**Organization**: Tasks are grouped by user story so each story can be built and tested on its own.

**Agent ownership (AGENTS.md)**:
- Tasks under `src/` and `tests/` are **Backend** work.
- Tasks under `frontend/education-platform-web/` are **Frontend** work.
- Backend finishes each story's API before Frontend builds against it. Both follow
  [contracts/catalog-api.md](./contracts/catalog-api.md).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Application | `src/EducationPlatform.Application/Catalog/{DTO,Interfaces,UseCases/Queries/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/{Configurations,Repositories,Migrations}/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/Endpoints/Catalog/` (+ `DTO/`), `Services/` |
| Unit tests | `tests/EducationPlatform.UnitTests/{Application/Catalog,Api/Endpoints/Catalog}/` |
| Integration tests | `tests/EducationPlatform.IntegrationTests/Catalog/` |
| Frontend | `frontend/education-platform-web/src/{features/catalog/{api,hooks,components},pages,components/{layout,ui},lib,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddCourseSessionCatalogIndex --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api --output-dir Persistence/Migrations
docker compose up -d   # postgres, redis, livekit
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
```

---

## Phase 1: Setup

**Purpose**: Make sure the local environment can build and run the feature

- [X] T001 Start local services with `docker compose up -d`, confirm the `education-platform-db` user secret is set, and confirm the baseline is green: `dotnet build EducationPlatform.slnx` plus unit, architecture and integration tests (EducationPlatform.slnx)
- [X] T002 [P] Add `react-markdown` as a dependency (approved in plan.md, Complexity Tracking; research R11) with `npm install react-markdown` in frontend/education-platform-web/package.json

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Read models, the repository interface, the index, the rate-limit policy and the public page
shell that every story needs

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T003 [P] Create the read-model records in src/EducationPlatform.Application/Catalog/DTO/:
  - `CatalogCourseSummary.cs`: fields per data-model.md `CatalogCourseSummary.Id`, `CatalogCourseSummary.Title`, `CatalogCourseSummary.Excerpt`, `CatalogCourseSummary.TeacherDisplayName`, `CatalogCourseSummary.NextSessionStartsAt`, `CatalogCourseSummary.UpcomingSessionCount`
  - `CatalogCoursePage.cs`: data-model.md `CatalogCoursePage.Items`, `CatalogCoursePage.TotalCount`, `CatalogCoursePage.PageNumber`, `CatalogCoursePage.PageSize`, and the computed `CatalogCoursePage.TotalPages`, as in `GetCoursesResult`
  - `CatalogCourseDetails.cs`: data-model.md `CatalogCourseDetails.Id`, `CatalogCourseDetails.Title`, `CatalogCourseDetails.Description`, `CatalogCourseDetails.TeacherDisplayName`, `CatalogCourseDetails.NextSessionStartsAt`, `CatalogCourseDetails.Sessions`
  - `CatalogSession.cs`: data-model.md `CatalogSession.Id`, `CatalogSession.Title`, `CatalogSession.StartsAt`, `CatalogSession.EndsAt`, `CatalogSession.Status`

  All records are `sealed`. None has a teacher ID, an email or a session description (FR-007).
- [X] T004 [P] Declare `ICatalogReadRepository` in src/EducationPlatform.Application/Catalog/Interfaces/ICatalogReadRepository.cs with two methods:
  - `GetPageAsync(DateTimeOffset now, int pageNumber, int pageSize, CancellationToken)` returning `(IReadOnlyList<CatalogCourseRow> Items, int TotalCount)`
  - `GetPublishedCourseAsync(Guid courseId, DateTimeOffset now, CancellationToken)` returning `CatalogCourseDetails?`

  `CatalogCourseRow` is a record in `Catalog/DTO/CatalogCourseRow.cs` with the summary fields, but with the raw `Description` instead of `Excerpt`, because the handler builds the excerpt (research R5). Document on each method that only Published courses are returned and that `now` is used for the next-session rule (data-model.md "State and visibility").
- [X] T005 [P] Replace the single `CourseId` index with a composite index on (`CourseId`, `Status`, `StartsAt`) in src/EducationPlatform.Infrastructure/Persistence/Configurations/CourseSessionConfiguration.cs (data-model.md "Schema change"; research R4). Keep the `StartsAt` index.
- [X] T006 Create the migration `AddCourseSessionCatalogIndex` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ with `dotnet ef migrations add AddCourseSessionCatalogIndex ...`. Check that `Up` creates `IX_CourseSessions_CourseId_Status_StartsAt` and drops `IX_CourseSessions_CourseId`, that `Down` reverses it, and that the model snapshot is updated (depends on T005).
- [X] T007 Create `CatalogReadRepository` implementing `ICatalogReadRepository` in src/EducationPlatform.Infrastructure/Persistence/Repositories/CatalogReadRepository.cs, with both methods throwing `NotImplementedException` for now (US1 and US2 fill them in). Register it as scoped in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T004).
- [X] T008 [P] Add the `CatalogPerIp` policy in src/EducationPlatform.Api/Services/CatalogRateLimiting.cs (research R6):
  - `PolicyName = "CatalogPerIp"`, `PermitLimit = 60`, a 1-minute fixed window, `QueueLimit = 0`
  - partition key `catalog|{RemoteIpAddress}`, so both endpoints share it
  - registered through `services.Configure<RateLimiterOptions>(...)` in `AddCatalogRateLimiting()`

  Call `AddCatalogRateLimiting()` after `AddIdentityRateLimiting()` in src/EducationPlatform.Api/Program.cs.
- [X] T009 [P] Change the shared 429 `Detail` text to "Too many requests from this address. Wait and try again." in src/EducationPlatform.Api/Services/IdentityRateLimiting.cs (research R6). Then run the existing identity rate-limit tests in tests/EducationPlatform.IntegrationTests/Identity/IdentityRateLimitingTests.cs to confirm they still pass.
- [X] T010 [P] Add the catalog types from contracts/catalog-api.md in frontend/education-platform-web/src/features/catalog/types.ts: `CatalogCourseItem`, `CatalogCourseList`, `CatalogCourseDetails`, `CatalogSession` with `status: 'Scheduled' | 'Live'`. Fields mirror data-model.md `CatalogCourseSummary`, `CatalogCoursePage`, `CatalogCourseDetails` and `CatalogSession`, in camelCase.
- [X] T011 [P] Add `getCatalogCourses(page, pageSize)` and `getCatalogCourse(id)` through `apiClient` in frontend/education-platform-web/src/features/catalog/api/catalog-api.ts (depends on T010).
- [X] T012 Make anonymous requests safe in frontend/education-platform-web/src/lib/api-client.ts (research R10). When there is no stored token, a 401 must not trigger a refresh or a redirect to `/login`. Read the 401 branches (around lines 54 and 122) and change them only if they do.
- [X] T013 [P] Create the guest layout in frontend/education-platform-web/src/components/layout/GuestLayout.tsx: a header with the logo, a language picker, and "Log in" and "Sign up" links, with no sidebar (spec "Frontend Experience").
- [X] T014 Create `CatalogLayoutSwitch` in frontend/education-platform-web/src/components/layout/CatalogLayoutSwitch.tsx. It renders `<Outlet />` inside `AppLayout` when the user is signed in (`use-current-user`) and inside `GuestLayout` otherwise (depends on T013).

**Checkpoint**: Foundation ready. `dotnet build` and the architecture tests pass, the migration applies, and user story work can begin.

---

## Phase 3: User Story 1 - Browse the catalog as a guest (Priority: P1) 🎯 MVP

**Goal**: Anyone can list the Published courses, sorted by next session, with the teacher's display name and an excerpt.

**Independent Test**: Without a token, `GET /api/catalog/courses` lists only Published courses, sorted by `nextSessionStartsAt` with undated courses last. `/catalog` shows them in the guest layout (quickstart §3, §6.1).

### Tests for User Story 1

- [X] T015 [P] [US1] `MarkdownExcerpt` tests in tests/EducationPlatform.UnitTests/Application/Catalog/MarkdownExcerptTests.cs:
  - null or blank input gives null
  - headings, emphasis, links (the link text is kept), images, code fences, inline code, list and quote markers, and HTML tags are removed
  - whitespace is collapsed
  - input of exactly 300 characters is not cut
  - longer input is cut and ends with `…`, with length ≤ 300 (data-model.md `CatalogCourseSummary.Excerpt`)
- [X] T016 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/Catalog/GetCatalogCoursesQueryValidatorTests.cs: page 0 and page size 0 or 101 fail; page 1 with sizes 1 and 100 pass (data-model.md `GetCatalogCoursesQuery.PageNumber`, `GetCatalogCoursesQuery.PageSize`).
- [X] T017 [P] [US1] Handler tests in tests/EducationPlatform.UnitTests/Application/Catalog/GetCatalogCoursesQueryHandlerTests.cs:
  - it passes `TimeProvider.GetUtcNow()` as `now` to the repository
  - it maps the rows to `CatalogCourseSummary` with `Excerpt` from `MarkdownExcerpt`
  - it copies the totals and paging into `CatalogCoursePage`
  - an empty page gives `Items` empty and `TotalCount` 0
- [X] T018 [P] [US1] Endpoint tests for `GetCatalogCoursesEndpoint` in tests/EducationPlatform.UnitTests/Api/Endpoints/Catalog/CatalogEndpointsTests.cs:
  - 200 without a token, with the response shaped as in contracts/catalog-api.md
  - SC-002: serialize the response and assert there are no `email`, `teacherId` or `description` properties, and no GUID other than course IDs
  - the endpoint allows anonymous access and uses the `CatalogPerIp` rate-limit policy
- [X] T019 [P] [US1] Integration tests for `GetPageAsync` in tests/EducationPlatform.IntegrationTests/Catalog/CatalogReadRepositoryTests.cs, with the existing `PostgresFixture` and one database per test as in `IdentityTestHost`; clear the Npgsql pool on dispose:
  - Draft and Archived courses are excluded (SC-004)
  - `NextSessionStartsAt` ignores Live, Completed, Cancelled and past Scheduled sessions (FR-003)
  - `UpcomingSessionCount` matches it
  - undated courses come last; ties are broken by title, then ID (FR-004)
  - `TotalCount` and paging are correct
  - the teacher's display name is returned
- [X] T020 [P] [US1] Rate-limit integration test in tests/EducationPlatform.IntegrationTests/Catalog/CatalogRateLimitingTests.cs, following `IdentityRateLimitingTests`:
  - 60 requests pass, mixing list and details paths, and the 61st gets 429 with `Retry-After` and `application/problem+json` (FR-008)
  - a second IP gets its own budget

### Implementation for User Story 1

- [X] T021 [P] [US1] Implement `MarkdownExcerpt.From(string? markdown, int maxLength = 300)` in src/EducationPlatform.Application/Catalog/MarkdownExcerpt.cs, following research R5. The output rules are data-model.md `CatalogCourseSummary.Excerpt`.
- [X] T022 [P] [US1] Create `GetCatalogCoursesQuery` (default page 1, page size 20) and `GetCatalogCoursesResult` (wrapping `CatalogCoursePage`) in src/EducationPlatform.Application/Catalog/UseCases/Queries/GetCatalogCourses/. Add `GetCatalogCoursesQueryValidator.cs` per data-model.md `GetCatalogCoursesQuery.PageNumber` and `GetCatalogCoursesQuery.PageSize`.
- [X] T023 [US1] Implement `GetCatalogCoursesQueryHandler` in src/EducationPlatform.Application/Catalog/UseCases/Queries/GetCatalogCourses/GetCatalogCoursesQueryHandler.cs. It injects `ICatalogReadRepository` and `TimeProvider`, and builds `CatalogCourseSummary.Excerpt` with `MarkdownExcerpt` (depends on T021, T022).
- [X] T024 [US1] Implement `GetPageAsync` in src/EducationPlatform.Infrastructure/Persistence/Repositories/CatalogReadRepository.cs (research R2 and R3), as one `AsNoTracking` projection:
  - Published courses only
  - joined to `dbContext.Users` for `DisplayName`
  - correlated `Min` and `Count` over `Scheduled` sessions with `StartsAt > now`, giving data-model.md `CatalogCourseSummary.NextSessionStartsAt` and `CatalogCourseSummary.UpcomingSessionCount`
  - `OrderBy(next == null).ThenBy(next).ThenBy(Title).ThenBy(Id)`, then `Skip`/`Take`, plus a separate `CountAsync`

  Must make T019 pass.
- [X] T025 [P] [US1] Create the DTOs in src/EducationPlatform.Api/Endpoints/Catalog/DTO/:
  - `GetCatalogCoursesRequest.cs`: query binding `page` → `PageNumber`, `pageSize` → `PageSize`
  - `CatalogCourseItemResponse.cs`
  - `CatalogCourseListResponse.cs`

  Shapes follow contracts/catalog-api.md `GET /api/catalog/courses`.
- [X] T026 [US1] Create `GetCatalogCoursesEndpoint` in src/EducationPlatform.Api/Endpoints/Catalog/GetCatalogCoursesEndpoint.cs:
  - `Get("/api/catalog/courses")` with `AllowAnonymous()` (plan Complexity Tracking)
  - `Options(b => b.RequireRateLimiting(CatalogRateLimiting.PolicyName))`
  - sends the query and maps the result to `CatalogCourseListResponse`

  Depends on T023 and T025; must make T018 and T020 pass.
- [X] T027 [P] [US1] Add `catalogQueryKeys` and `useCatalogCourses(page, pageSize)` in frontend/education-platform-web/src/features/catalog/hooks/use-catalog-courses.ts.
- [X] T028 [P] [US1] Create `CatalogCourseCard` in frontend/education-platform-web/src/features/catalog/components/CatalogCourseCard.tsx:
  - the title linking to `/catalog/{id}`, the excerpt as plain text, and the teacher display name
  - the next session date in browser local time with the time zone, or "No sessions planned yet"
  - the upcoming session count
- [X] T029 [US1] Create `CatalogPage` in frontend/education-platform-web/src/pages/CatalogPage.tsx: a card grid, paging controls, skeleton cards while loading, an empty state ("No courses are open yet"), a network error with a retry button, and a 429 message (depends on T027, T028).
- [X] T030 [US1] Register `/catalog` under `CatalogLayoutSwitch`, outside `ProtectedRoute`, in frontend/education-platform-web/src/App.tsx (depends on T014, T029).
- [X] T031 [P] [US1] Add a "Browse courses" entry to the app navigation in frontend/education-platform-web/src/components/layout/navigation.ts, and a "Browse courses" link to frontend/education-platform-web/src/pages/LoginPage.tsx.
- [X] T032 [P] [US1] Add the `catalog.*` keys for the list (title, the "no sessions planned yet" label, empty, loading, error, 429, paging and navigation labels) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: User Story 1 works on its own. The quickstart §3 and the first step of §6 pass.

---

## Phase 4: User Story 2 - View a course and its schedule as a guest (Priority: P1)

**Goal**: Anyone can open a Published course to read its full Markdown description and its public schedule.

**Independent Test**: Without a token, `GET /api/catalog/courses/{id}` returns the description and only Scheduled and Live sessions, with no session descriptions. Draft, Archived and unknown IDs give the same 404 (quickstart §4).

### Tests for User Story 2

- [X] T033 [P] [US2] Handler tests in tests/EducationPlatform.UnitTests/Application/Catalog/GetCatalogCourseQueryHandlerTests.cs: success returns the repository details, passing `TimeProvider` now; a null from the repository gives `GetCatalogCourseError.NotFound` (data-model.md `GetCatalogCourseQuery.CourseId`).
- [X] T034 [P] [US2] Add details-endpoint tests to tests/EducationPlatform.UnitTests/Api/Endpoints/Catalog/CatalogEndpointsTests.cs:
  - 200 with the contract shape
  - `NotFound` gives a 404 identical for unknown, Draft and Archived (SC-004)
  - SC-002: no `email`, `teacherId`, session `description`, `lastChangeReason` or `liveClassroomId` in the serialized response
  - anonymous access and the `CatalogPerIp` policy
- [X] T035 [P] [US2] Add `GetPublishedCourseAsync` tests to tests/EducationPlatform.IntegrationTests/Catalog/CatalogReadRepositoryTests.cs:
  - Draft, Archived and unknown IDs return null (FR-006)
  - `Sessions` holds only Scheduled and Live sessions, ordered by `StartsAt` then `Id`
  - a past, not-started Scheduled session is still listed
  - a Live session is listed but is not the `NextSessionStartsAt`
  - the full Markdown description is returned unchanged

### Implementation for User Story 2

- [X] T036 [P] [US2] Create in src/EducationPlatform.Application/Catalog/UseCases/Queries/GetCatalogCourse/:
  - `GetCatalogCourseQuery` (data-model.md `GetCatalogCourseQuery.CourseId`)
  - `GetCatalogCourseError` (`NotFound`)
  - `GetCatalogCourseResult`, with `Succeeded` and static `Success(CatalogCourseDetails)` and `Failure(GetCatalogCourseError)`
- [X] T037 [US2] Implement `GetCatalogCourseQueryHandler` in src/EducationPlatform.Application/Catalog/UseCases/Queries/GetCatalogCourse/GetCatalogCourseQueryHandler.cs. It injects `ICatalogReadRepository` and `TimeProvider`, and returns `Failure(NotFound)` when the repository returns null (depends on T036).
- [X] T038 [US2] Implement `GetPublishedCourseAsync` in src/EducationPlatform.Infrastructure/Persistence/Repositories/CatalogReadRepository.cs as an `AsNoTracking` projection:
  - Published course by ID, joined to `Users` for the display name
  - `NextSessionStartsAt` as in `GetPageAsync`
  - `Sessions` filtered and ordered per data-model.md `CatalogCourseDetails.Sessions`, each projected to only data-model.md `CatalogSession.Id`, `CatalogSession.Title`, `CatalogSession.StartsAt`, `CatalogSession.EndsAt` and `CatalogSession.Status`
  - `Description` passed through unchanged per data-model.md `CatalogCourseDetails.Description`

  Same file as T024, so do it after T024. Must make T035 pass.
- [X] T039 [P] [US2] Create the DTOs in src/EducationPlatform.Api/Endpoints/Catalog/DTO/: `GetCatalogCourseRequest.cs` (route `id`), `CatalogCourseDetailsResponse.cs` and `CatalogSessionResponse.cs`, with `status` as the enum name. Shapes follow contracts/catalog-api.md `GET /api/catalog/courses/{id:guid}`.
- [X] T040 [US2] Create `GetCatalogCourseEndpoint` in src/EducationPlatform.Api/Endpoints/Catalog/GetCatalogCourseEndpoint.cs:
  - `Get("/api/catalog/courses/{id:guid}")` with `AllowAnonymous()` and `RequireRateLimiting(CatalogRateLimiting.PolicyName)`
  - `NotFound` → 404; any other error value throws `InvalidOperationException`

  Depends on T037 and T039; must make T034 pass.
- [X] T041 [P] [US2] Create `MarkdownContent` in frontend/education-platform-web/src/components/ui/MarkdownContent.tsx (research R11), built on `react-markdown`:
  - `skipHtml` set, and no `rehype-raw`
  - `urlTransform` allows only `http`, `https` and `mailto`
  - links get `rel="noopener noreferrer"` and `target="_blank"`
  - Tailwind typography-like styling

  Shared with 007.
- [X] T042 [P] [US2] Add `useCatalogCourse(id)` with `catalogQueryKeys.detail(id)` in frontend/education-platform-web/src/features/catalog/hooks/use-catalog-course.ts. Don't retry on 404.
- [X] T043 [P] [US2] Create `CatalogSchedule` in frontend/education-platform-web/src/features/catalog/components/CatalogSchedule.tsx. It lists sessions with title and start–end in browser local time with the time zone. Live sessions show a "Live now" badge and no join action (US2 scenario 4). An empty schedule shows "No sessions planned yet".
- [X] T044 [US2] Create `CatalogCoursePage` in frontend/education-platform-web/src/pages/CatalogCoursePage.tsx:
  - the title, the teacher display name, the description through `MarkdownContent`, and `CatalogSchedule`
  - a skeleton while loading
  - a 404 view: "This course isn't available", also used when a course is unpublished while the page is open
  - a retry option on network errors, and a 429 message
  - a placeholder slot for the enroll button (US3)

  Depends on T041, T042 and T043.
- [X] T045 [US2] Register `/catalog/:id` under `CatalogLayoutSwitch` in frontend/education-platform-web/src/App.tsx (depends on T030, T044).
- [X] T046 [P] [US2] Add the `catalog.*` keys for details (schedule heading, "Live now", the not-available message, the teacher label, the time-zone note) to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: User Stories 1 and 2 both work on their own. The quickstart §4 and the second step of §6 pass.

---

## Phase 5: User Story 3 - Sign up or log in, then enroll (Priority: P1)

**Goal**: A guest presses Enroll, logs in or registers, comes back to the same course, and enrolls. The button always shows the user's state.

**Independent Test**: As a guest, press Enroll on `/catalog/{id}` and register. You land back on `/catalog/{id}`, signed in, with Enroll active. Enrolling shows "Enrolled". Unsafe `returnTo` values go to `/` (quickstart §6).

### Tests for User Story 3

- [X] T047 [P] [US3] Add `isBlocked` assertions to the existing enrollment endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/Enrollments/ (the files covering `GetMyCourseEnrollmentEndpoint` and `EnrollStudentEndpoint`): a removed student's enrollment gives `isBlocked: true`; a self-withdrawn or active one gives `false` (data-model.md `EnrollmentResponse.IsBlocked`).

### Implementation for User Story 3

- [X] T048 [US3] Add `bool IsBlocked`, taken from `Enrollment.IsBlocked`, to src/EducationPlatform.Api/Endpoints/Enrollments/DTO/EnrollmentResponse.cs (data-model.md `EnrollmentResponse.IsBlocked`; contracts/catalog-api.md "Changed"). Then tell Frontend that the contract changed, per AGENTS.md. Must make T047 pass.
- [X] T049 [P] [US3] Implement `safeReturnTo(value: string | null): string` in frontend/education-platform-web/src/lib/return-to.ts (FR-009, research R10). It returns the value only when it starts with exactly one `/`, is not `//` or `/\`, and has no scheme; otherwise it returns `/`. Write the rejected inputs from quickstart §6.6 in a comment as examples.
- [X] T050 [P] [US3] Add enrollment types and calls in frontend/education-platform-web/src/features/enrollments/types.ts and frontend/education-platform-web/src/features/enrollments/api/enrollments-api.ts:
  - `EnrollmentResponse` including `isBlocked`
  - `getMyCourseEnrollment(courseId)`, which maps 404 to `null`
  - `enrollInCourse(courseId)`, which calls `POST /api/courses/{id}/enrollments` (002)

  The frontend has no enrollments feature yet; this creates it.
- [X] T051 [US3] Add `useMyCourseEnrollment(courseId, enabled)` and `useEnrollInCourse()` in frontend/education-platform-web/src/features/enrollments/hooks/use-my-course-enrollment.ts and use-enroll-in-course.ts. After a successful enroll, invalidate the my-enrollment and catalog details queries (depends on T050).
- [X] T052 [US3] Implement `useEnrollState(courseId)` in frontend/education-platform-web/src/features/catalog/hooks/use-enroll-state.ts. It returns `guest | staff | can-enroll | enrolled | removed`, using the table in contracts/catalog-api.md "How the frontend picks the button". It calls `useMyCourseEnrollment` only for a signed-in Student (FR-011; depends on T051).
- [X] T053 [US3] Create `CatalogEnrollButton` in frontend/education-platform-web/src/features/catalog/components/CatalogEnrollButton.tsx, with one display per state:
  - guest: "Log in to enroll", linking to `/login?returnTo=/catalog/{id}`
  - staff: hidden
  - can-enroll: "Enroll", opening a confirm step that shows the 002 FR-001a recording notice, then `useEnrollInCourse`
  - enrolled: "Already enrolled", and "Enrolled" right after a successful enroll
  - removed: "You were removed from this course", disabled
  - a 409 from enroll shows the 002 error message

  Place it in `CatalogCoursePage` (depends on T052, T044).
- [X] T054 [US3] Make login honor `returnTo` in frontend/education-platform-web/src/pages/LoginPage.tsx and frontend/education-platform-web/src/features/auth/hooks/use-login.ts:
  - read `returnTo` from the query string
  - after success, navigate to `safeReturnTo(returnTo)` instead of `/`
  - keep `returnTo` on the "Create account" link to `/register` (US3 scenarios 1, 3 and 4; depends on T049)
- [X] T055 [US3] Make registration honor `returnTo` in frontend/education-platform-web/src/pages/RegisterPage.tsx:
  - If 005 T040 already made the page, add `returnTo` handling: after a successful registration, which logs the user in (005 FR-001a, FR-010), navigate to `safeReturnTo(returnTo)`, and keep `returnTo` on the "Log in" link.
  - If the page doesn't exist yet, create it against specs/005-identity-users/contracts/identity-api.md: register with display name, email and password; show `errors.email` and the password rules; use the refresh cookie; then do the above. Register `/register` next to `/login` in frontend/education-platform-web/src/App.tsx. Note in specs/005-identity-users/tasks.md that T040's register page came from 006.

  Depends on T049.
- [X] T056 [P] [US3] Add the `catalog.enroll.*` keys (guest, enroll, confirm, the recording notice reference, enrolled, already enrolled, removed, enroll error) and the `auth.register.*` and `auth.returnTo` labels to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.

**Checkpoint**: All three stories work. The whole quickstart §6 passes, including the unsafe `returnTo` checks and the removed or staff button states.

---

## Phase 6: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution and meets SC-001 and SC-003

- [X] T057 `dotnet format EducationPlatform.slnx --verify-no-changes` (pre-commit gate). Check CRLF line endings on the new files (.editorconfig).
- [X] T058 Run `dotnet build EducationPlatform.slnx`, the unit tests and the integration tests (tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj, pre-push gate).
- [X] T059 Run the architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj` (Application/Catalog must not reference EF Core).
- [X] T060 [P] `npm run lint` and `npm run build` in frontend/education-platform-web.
- [X] T061 [P] Check that every new `catalog.*`, `catalog.enroll.*` and `auth.register.*` key exists in all three files under frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json.
- [ ] T062 Run quickstart §3–§6 against the running API and frontend, including the `<script>` description check and the timed guest-to-enrollment flow (SC-001: under 3 minutes) per specs/006-public-course-catalog/quickstart.md.
- [ ] T063 Run the quickstart §7 performance check (1,000 Published courses, p95 under 300 ms, SC-003) on a throwaway database and drop it afterwards. If it fails, apply research R7's 30-second output cache to src/EducationPlatform.Api/Endpoints/Catalog/GetCatalogCoursesEndpoint.cs and measure again.
- [X] T064 Update specs/006-public-course-catalog/spec.md:
  - Status: Implemented
  - Data & Migrations: name the `AddCourseSessionCatalogIndex` index
  - a Known Gaps section listing the inherited proxy-IP rate-limit gap (005 Known Gap 16), and the frontend tests that still don't exist

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies. It can start right away.
- **Foundational (Phase 2)**: Depends on Setup. It blocks all user stories.
  - T006 depends on T005.
  - T007 depends on T004.
  - T011 depends on T010.
  - T014 depends on T013.
- **US1 (Phase 3)**: Depends on Foundational.
- **US2 (Phase 4)**:
  - Backend: depends only on Foundational, but T038 edits the same file as T024, so do it after T024.
  - Frontend: T045 depends on T030, because both edit `App.tsx`.
- **US3 (Phase 5)**:
  - Backend: T047 and T048 depend only on Foundational and can start at any time.
  - Frontend: T053 needs `CatalogCoursePage` from US2 (T044). T054 and T055 need only T049.
- **Polish (Phase 6)**: Depends on every story you plan to ship.

### Story completion order

```text
Setup → Foundational ─┬─ US1 (list)  ──┐
                      ├─ US2 (details) ┼─ US3 (enroll button needs the US2 page) → Polish
                      └─ US3 backend (IsBlocked) and returnTo (independent)
```

### Within Each User Story

- Write the tests first and see them fail before the implementation.
- Order: Application (query, validator, handler) → Infrastructure (repository method) → Api (DTOs, endpoint) → Frontend (api, hook, components, page, route, i18n).
- Frontend starts a story once that story's backend endpoint passes its tests.

### Parallel Opportunities

- **Foundational**: T003, T004, T005, T008, T009, T010 and T013 are all in different files.
- **US1 tests**: T015–T020 together.
- **US1 implementation**: T021, T022 and T025 together. The frontend tasks T027, T028, T031 and T032 together.
- **US2 tests**: T033–T035 together.
- **US2 implementation**: T036 and T039 together. The frontend tasks T041, T042, T043 and T046 together.
- **US3**: T047 and T048 (backend) run alongside T049, T050 and T056 (frontend).
- **Across stories**: the Backend agent can do US2's backend while the Frontend agent builds US1's pages.

---

## Parallel Example: User Story 1

```text
# Backend agent: tests first, together
T015 MarkdownExcerptTests.cs
T016 GetCatalogCoursesQueryValidatorTests.cs
T017 GetCatalogCoursesQueryHandlerTests.cs
T018 CatalogEndpointsTests.cs
T019 CatalogReadRepositoryTests.cs
T020 CatalogRateLimitingTests.cs

# Backend agent: independent implementation files, together
T021 MarkdownExcerpt.cs
T022 GetCatalogCourses query, result, validator
T025 Catalog DTOs

# Frontend agent, once T026 is green
T027 use-catalog-courses.ts
T028 CatalogCourseCard.tsx
T031 navigation.ts + LoginPage link
T032 translation.json ×3
```

## Parallel Example: User Story 2

```text
T033 GetCatalogCourseQueryHandlerTests.cs
T034 CatalogEndpointsTests.cs (details)
T035 CatalogReadRepositoryTests.cs (details)
T036 GetCatalogCourse query, result, error
T039 details DTOs
T041 MarkdownContent.tsx
T042 use-catalog-course.ts
T043 CatalogSchedule.tsx
T046 translation.json ×3
```

## Parallel Example: User Story 3

```text
T047 enrollment endpoint tests (isBlocked)   # Backend
T049 return-to.ts                            # Frontend
T050 enrollments types and api               # Frontend
T056 translation.json ×3                     # Frontend
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1 (Setup) and Phase 2 (Foundational).
2. Complete Phase 3 (US1): guests can browse the catalog.
3. **STOP and VALIDATE**: quickstart §3 and the first step of §6. This alone helps people discover courses.

### Incremental Delivery

1. Setup and Foundational give the foundation.
2. Add US1 (list): demo, the MVP.
3. Add US2 (details and schedule): demo.
4. Add US3 (`returnTo`, the enroll button, `isBlocked`): this completes the guest-to-student flow and SC-001.
5. Polish: the gates and the SC-003 measurement.

### Parallel Team Strategy

After Foundational:
- The Backend agent does US1 backend → US2 backend → US3 `IsBlocked`.
- The Frontend agent follows one story behind, against [contracts/catalog-api.md](./contracts/catalog-api.md), and can do T049, T050 and T054 at any time.

---

## Notes

- [P] tasks are in different files and have no dependencies on unfinished tasks.
- The [Story] label maps each task to its user story for traceability.
- Work on a `feature/public_course_catalog` branch.
- Commit after each task or logical group. The pre-commit hook runs `dotnet format`.
- Avoid business logic in endpoints, throwing for expected failures, reading the clock directly, and EF Core in Application.
- Never log or print the dev test credentials (they come from user secrets).
