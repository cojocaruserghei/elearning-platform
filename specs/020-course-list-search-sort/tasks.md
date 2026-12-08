---

description: "Task list for 020: course list search and sort"
---

# Tasks: Course List Search and Sort

**Input**: Design documents from `/specs/020-course-list-search-sort/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (courses-list-api.md,
catalog-list-api.md, ui.md), quickstart.md

**Tests**: Included. Constitution Principle VI expects handler, validator and endpoint tests, and research
R9 asks for PostgreSQL integration tests (accent matching exists only in the database) and Vitest tests
for the filter bars.

**Organization**: Tasks are grouped by user story so each story can be built and checked on its own.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on unfinished tasks)
- **[Story]**: US1–US3 from spec.md
- Paths are from the repository root; the frontend root is `frontend/education-platform-web/`

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "FullyQualifiedName~CourseRepositoryTests|FullyQualifiedName~CatalogReadRepositoryTests"
dotnet format EducationPlatform.slnx --verify-no-changes
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
npm test
```

---

## Phase 1: Setup

**Purpose**: A green baseline

- [X] T001 Record the baseline: run the Commands above (unit, architecture, the two integration test classes, and the frontend tests) and note the counts in the Notes section of specs/020-course-list-search-sort/tasks.md

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Accent-free "contains" matching that US1 and US3 both use (research R1)

**⚠️ CRITICAL**: US1 and US3 can't start until this phase is done

- [X] T002 Declare the extension with `modelBuilder.HasPostgresExtension("unaccent")` in src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs, then generate the migration `AddUnaccentExtension` in src/EducationPlatform.Infrastructure/Persistence/Migrations/ (`dotnet ef migrations add AddUnaccentExtension --project src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api`). Check that `Up` only creates the extension and `Down` drops it, as in the data-model.md "Database" table, and that the snapshot changes only by the extension annotation
- [X] T003 Add src/EducationPlatform.Infrastructure/Persistence/TextSearch.cs, following the data-model.md "Matching rule (shared)":
  - `Pattern(string search)` returns `%<LikePatterns.Escape(trimmed)>%`. It builds the pattern only: EF Core can't turn a C# helper method into SQL
  - Its doc comment gives the inline test that each repository writes in its query: `EF.Functions.ILike(EF.Functions.Unaccent(value), EF.Functions.Unaccent(pattern), LikePatterns.EscapeCharacter)`
  - A null value never matches (`ILIKE` on NULL is not true)
- [X] T004 [P] Add an integration test in tests/EducationPlatform.IntegrationTests/Persistence/TextSearchTests.cs, against a migrated database (`PostgresFixture`):
  - "stefan" matches "Ștefan" and "Ştefan", and "Ștefan" matches "Stefan"
  - "SANATATE" matches "Sănătate"
  - "ежик" matches "Ёжик"
  - `%` and `_` are literal
  - null never matches

**Checkpoint**: The extension exists after the API starts (it migrates on start), and the matching helper is proven against PostgreSQL

---

## Phase 3: User Story 1 - Search the Courses list by title or teacher (Priority: P1) 🎯 MVP

**Goal**: Every signed-in role searches `/courses` by title or teacher name, ignoring letter case and accents; a search never shows more than the role already sees

**Independent Test**: quickstart.md S1 and S2

### Tests for User Story 1

- [X] T005 [P] [US1] Extend tests/EducationPlatform.IntegrationTests/Courses/CourseRepositoryTests.cs per data-model.md `CourseListFilter.Search`:
  - a title match and a teacher display-name match, both accent- and case-insensitive
  - a teacher with a null display name is found by title only
  - an `Email` match does not count
  - a Student never gets a Draft they are not enrolled in, even with its exact title
  - a Teacher never gets another teacher's course by that teacher's name
  - an Admin search combines with `Status` and `TeacherId`
  - `totalCount` counts matches only
- [X] T006 [P] [US1] Extend tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryHandlerTests.cs: for Teacher and Student callers the search reaches the repository trimmed, and blank becomes null. The Admin case already exists
- [X] T007 [P] [US1] Extend frontend/education-platform-web/src/features/courses/components/CourseFilters.test.tsx (create it if missing):
  - the search box shows when `showAdminFilters` is false
  - the status and teacher controls show only when it is true
  - the search is sent 300 ms after the last keystroke
  - after typing one search and then another, only the second search's results are shown (FR-007)

### Implementation for User Story 1

- [X] T008 [US1] In src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs `GetPageAsync`, replace the title-only `ILike` with the data-model.md `CourseListFilter.Search` rule: `TextSearch` on `Title` **or** a correlated `dbContext.Users.Any(user => user.Id == course.TeacherId && <match on ApplicationUser.DisplayName>)` (research R2). Keep it after the role visibility `Where`s and before `CountAsync`. Depends on T003
- [X] T009 [US1] Update the comment and contract reference in src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQuery.cs and src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCoursesRequest.cs: `search` now matches title or teacher (contracts/courses-list-api.md). The request shape is unchanged
- [X] T010 [US1] In frontend/education-platform-web/src/features/courses/components/CourseFilters.tsx, add the `showAdminFilters: boolean` prop. The search box always renders; the status select and teacher combobox render only when it is true (contracts/ui.md "Courses page")
- [X] T011 [US1] In frontend/education-platform-web/src/pages/CoursesPage.tsx:
  - render `CourseFilters` for every role with `showAdminFilters={isAdmin}`
  - show the existing `courses.noMatches` / `courses.clearFilters` state to every role when `hasCourseFilters` is true and nothing matches. Clear resets the search, status and teacher; the order stays (contracts/ui.md "Courses page")
  - pass `status` and `teacherId` from the address to the list only when the viewer is an Admin; for other roles they are ignored (spec Roles & Access)
  - put the results count in a `role="status"` region (contracts/ui.md "Accessibility")
- [X] T012 [US1] Add `placeholderData: keepPreviousData` to `useCourses` in frontend/education-platform-web/src/features/courses/hooks/use-courses.ts, and dim the list while `isPlaceholderData` in CoursesPage.tsx (research R8)
- [X] T013 [P] [US1] Change `courses.filters.searchPlaceholder` to "Search by title or teacher" (and the ro and ru equivalents) in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json (2-space JSON, CRLF)

**Checkpoint**: US1 works alone. The order is still newest first

---

## Phase 4: User Story 2 - Sort the Courses list by creation date (Priority: P1)

**Goal**: Newest first (default) or Oldest first on `/courses`, stable across pages, kept in the address

**Independent Test**: quickstart.md S3 and S5 (first line)

### Tests for User Story 2

- [X] T014 [P] [US2] Extend tests/EducationPlatform.IntegrationTests/Courses/CourseRepositoryTests.cs: `Oldest` and `Newest` orders (data-model.md `CourseListSort`), including courses with equal `CreatedAt` that keep the same relative order across pages (SC-003), and order combined with a search
- [X] T015 [P] [US2] Extend tests/EducationPlatform.UnitTests/Application/Courses/GetCoursesQueryValidatorTests.cs (an undefined `Sort` fails) and GetCoursesQueryHandlerTests.cs (`Sort` reaches the repository filter)
- [X] T016 [P] [US2] Extend tests/EducationPlatform.UnitTests/Api/Endpoints/Courses/GetCoursesEndpointTests.cs:
  - no `sort` sends `Newest`
  - `oldest` and `OLDEST` send `Oldest`
  - `popular` gives 400 without calling the sender
- [X] T017 [P] [US2] Extend frontend/education-platform-web/src/features/courses/course-filters.test.ts:
  - `sort` is read and written
  - `newest` is not written
  - an unknown value reads as `newest`
  - changing the sort drops `page`
  - `status` and `teacherId` in the address are not applied for a non-Admin viewer

### Implementation for User Story 2

- [X] T018 [P] [US2] Add src/EducationPlatform.Application/Courses/Models/CourseListSort.cs with the values in data-model.md `CourseListSort`, and add `Sort` to src/EducationPlatform.Application/Courses/Models/CourseListFilter.cs per data-model.md `CourseListFilter.Sort` (`None` keeps `Newest`)
- [X] T019 [US2] Add `Sort` to src/EducationPlatform.Application/Courses/UseCases/Queries/GetCourses/GetCoursesQuery.cs per data-model.md `GetCoursesQuery.Sort`, the `IsInEnum` rule to GetCoursesQueryValidator.cs, and pass it into `CourseListFilter` in GetCoursesQueryHandler.cs. Depends on T018
- [X] T020 [US2] In src/EducationPlatform.Infrastructure/Persistence/Repositories/CourseRepository.cs, order by `filter.Sort`: `Newest` is `CreatedAt` descending then `Id`, and `Oldest` is `CreatedAt` ascending then `Id` (research R4). Depends on T018
- [X] T021 [US2] Add `Sort` (string) to src/EducationPlatform.Api/Endpoints/Courses/DTO/GetCoursesRequest.cs, and parse it in src/EducationPlatform.Api/Endpoints/Courses/GetCoursesEndpoint.cs the same way `ParseStatus` parses `status`: case ignored, missing means `Newest`, anything else is a validation error (400) per contracts/courses-list-api.md. Depends on T019
- [X] T022 [US2] Add `sort: 'newest' | 'oldest'` to `CourseFilters`, `readCourseFilters`, `writeCourseFilters` and `toCourseListParams` in frontend/education-platform-web/src/features/courses/course-filters.ts, and add `sort` to `GetCoursesParams` in frontend/education-platform-web/src/features/courses/types.ts and to the request in frontend/education-platform-web/src/features/courses/api/courses-api.ts (data-model.md "Frontend state", `/courses` `sort`). `toCourseListParams` takes whether the viewer is an Admin and leaves out `status` and `teacherId` when they are not
- [X] T023 [US2] Add the order select (native `<select>` with a visible label) to frontend/education-platform-web/src/features/courses/components/CourseFilters.tsx for every role. Changing it calls `onChange` with the new sort, and CoursesPage resets to page 1 (FR-011). Depends on T022
- [X] T024 [P] [US2] Add `courses.sort.{label,newest,oldest}` to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: US1 and US2 together satisfy the Courses list part of the spec

---

## Phase 5: User Story 3 - Search and sort the public Catalog (Priority: P2)

**Goal**: Visitors search `/catalog` by title or teacher and choose Next session (default), Newest first or Oldest first

**Independent Test**: quickstart.md S4 and S5 (second line)

### Tests for User Story 3

- [X] T025 [P] [US3] Extend tests/EducationPlatform.IntegrationTests/Catalog/CatalogReadRepositoryTests.cs per data-model.md `CatalogListFilter.Search` and `CatalogListFilter.Sort`:
  - title and teacher matches ignoring case and accents
  - Draft and Archived courses never match
  - `NextSession` keeps today's order
  - `Newest` and `Oldest` order by creation date with stable ties
  - `totalCount` counts matches only
- [X] T026 [P] [US3] Extend tests/EducationPlatform.UnitTests/Application/Catalog/GetCatalogCoursesQueryValidatorTests.cs (search over 200 characters after trimming fails, undefined `Sort` fails) and GetCatalogCoursesQueryHandlerTests.cs (the handler builds `CatalogListFilter` with the trimmed search, and blank becomes null)
- [X] T027 [P] [US3] Extend tests/EducationPlatform.UnitTests/Api/Endpoints/Catalog/CatalogEndpointsTests.cs:
  - `search` and `sort` reach the query
  - no `sort` gives `NextSession`
  - `next`, `newest` and `oldest` parse
  - an unknown `sort` gives 400
- [X] T028 [P] [US3] Add frontend/education-platform-web/src/features/catalog/catalog-filters.test.ts and frontend/education-platform-web/src/features/catalog/components/CatalogFilters.test.tsx:
  - address read and write
  - the default `next` is not written
  - an unknown sort reads as `next`
  - the 300 ms wait
  - the order note follows the order
  - after typing one search and then another, only the second search's results are shown (FR-007)

### Implementation for User Story 3

- [X] T029 [P] [US3] Add src/EducationPlatform.Application/Catalog/Models/CatalogSort.cs (values per data-model.md `CatalogSort`) and src/EducationPlatform.Application/Catalog/Models/CatalogListFilter.cs (data-model.md `CatalogListFilter.Search`, `CatalogListFilter.Sort`)
- [X] T030 [US3] Add `Search` and `Sort` to src/EducationPlatform.Application/Catalog/UseCases/Queries/GetCatalogCourses/GetCatalogCoursesQuery.cs per data-model.md `GetCatalogCoursesQuery.Search` and `GetCatalogCoursesQuery.Sort`. Add the 200-character rule (reuse `GetCoursesQueryValidator.MaxSearchLength`) and `IsInEnum` to GetCatalogCoursesQueryValidator.cs, and build the filter in GetCatalogCoursesQueryHandler.cs. Depends on T029
- [X] T031 [US3] Change `GetPageAsync` in src/EducationPlatform.Application/Catalog/Interfaces/ICatalogReadRepository.cs to take `CatalogListFilter` (data-model.md "ICatalogReadRepository.GetPageAsync"), and implement it in src/EducationPlatform.Infrastructure/Persistence/Repositories/CatalogReadRepository.cs:
  - add `CreatedAt` to `PublishedCourseRow`
  - filter with `TextSearch` on `Title` or `TeacherDisplayName` before counting
  - order per `CatalogSort`, keeping today's `NextSession` order exactly
  - depends on T003 and T029
- [X] T032 [US3] Add `Search` and `Sort` to src/EducationPlatform.Api/Endpoints/Catalog/DTO/GetCatalogCoursesRequest.cs. Parse `sort` in src/EducationPlatform.Api/Endpoints/Catalog/GetCatalogCoursesEndpoint.cs (`next`, `newest`, `oldest`, case ignored; missing means `NextSession`; anything else is 400) and pass both into the query (contracts/catalog-list-api.md). Keep `AllowAnonymous` and `CatalogPerIp`. Depends on T030
- [X] T033 [US3] Add frontend/education-platform-web/src/features/catalog/catalog-filters.ts (data-model.md "Frontend state", `/catalog` `search`, `sort`, `page`). Add `search` and `sort` to `CatalogListParams` in frontend/education-platform-web/src/features/catalog/types.ts and to the request in frontend/education-platform-web/src/features/catalog/api/catalog-api.ts, leaving out empty search and the default sort
- [X] T034 [US3] Add frontend/education-platform-web/src/features/catalog/components/CatalogFilters.tsx: a search box with the 300 ms wait (follow `CourseFilters`) and the order select, per contracts/ui.md "Catalog page". Depends on T033
- [X] T035 [US3] In frontend/education-platform-web/src/pages/CatalogPage.tsx:
  - read and write the filters from the address with `catalog-filters.ts`
  - render `CatalogFilters`
  - show the order note for the chosen order (`catalog.sortNote`, `catalog.sortNoteNewest` or `catalog.sortNoteOldest`)
  - show the no-match state with Clear when a search matches nothing; `catalog.empty` stays for no Published courses
  - put the count in `role="status"`
  - depends on T034
- [X] T036 [P] [US3] Add `catalog.filters.{search,searchPlaceholder,noMatchTitle,clear}`, `catalog.sort.{label,next,newest,oldest}`, `catalog.sortNoteNewest` and `catalog.sortNoteOldest` to frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: All three stories work together

---

## Phase 6: Polish & Quality Gates

- [X] T037 [P] Check that every new or changed key from contracts/ui.md "Translation keys" exists in en, ro and ru with real translations (FR-015, SC-006), in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json
- [X] T038 [P] Update specs/016-admin-courses-live-classes/contracts/courses-list-api.md with a one-line pointer: `search` also matches the teacher name and ignores accents since 020 (see specs/020-course-list-search-sort/contracts/courses-list-api.md)
- [X] T039 Run the backend Commands (format, build, unit, architecture, the two integration test classes) for EducationPlatform.slnx and fix any failure
- [X] T040 Run `npm run lint`, `npm run build` and `npm test` in frontend/education-platform-web (package.json) and fix any failure
- [ ] T041 Run specs/020-course-list-search-sort/quickstart.md S1–S6 against the running API and web app, and record the results in the Notes section of specs/020-course-list-search-sort/tasks.md

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: none.
- **Foundational (Phase 2)**: after Setup. Blocks US1 (T008) and US3 (T031).
- **US1 (Phase 3)**: after Foundational.
- **US2 (Phase 4)**: needs no Foundational task, but touches the same files as US1. Do it after US1 so
  CourseRepository.cs, CourseFilters.tsx and CoursesPage.tsx have one writer at a time.
- **US3 (Phase 5)**: after Foundational. Independent of US1 and US2 (different files), so it can run
  alongside them.
- **Polish (Phase 6)**: after the stories you ship.

### Within Each Story

Tests first (they fail), then models, then the query, validator and handler, then the repository, then
the endpoint, then the frontend.

### Ownership (AGENTS.md)

- **Backend agent**: T002–T006, T008–T009, T014–T016, T018–T021, T025–T027, T029–T032, T038, T039.
- **Frontend agent**: T007, T010–T013, T017, T022–T024, T028, T033–T037, T040.
- The contracts in specs/020-course-list-search-sort/contracts/ are the hand-off.

---

## Parallel Example: User Story 1

```text
Together after Phase 2:
  T005 CourseRepositoryTests (integration)
  T006 GetCoursesQueryHandlerTests
  T007 CourseFilters.test.tsx
  T013 translations
Then T008 (repository) and T010 → T011 → T012 (frontend) in two lanes.
```

## Parallel Example: User Story 3

```text
Together:
  T025 CatalogReadRepositoryTests
  T026 validator and handler tests
  T027 endpoint tests
  T028 frontend tests
  T029 enums and filter
  T036 translations
Backend lane: T030 → T031 → T032. Frontend lane: T033 → T034 → T035.
```

---

## Implementation Strategy

### MVP First (User Story 1)

1. Phases 1–2: baseline, extension, matching helper.
2. Phase 3: search on `/courses` for every role. Validate with quickstart S1 and S2. This alone answers
   "search by teacher or title".

### Incremental Delivery

1. US1, the MVP.
2. US2: the order choice on `/courses`. Validate with S3.
3. US3: Catalog search and order. Validate with S4.
4. Polish and gates.

---

## Notes

- Line endings: CRLF for `.cs`, spec docs and translation JSON. Frontend TS/TSX keep each file's existing
  endings; new TS/TSX files are LF.
- `.specify/feature.json` stays at 002; pass `020` to later spec-kit commands.
- The migration is applied on API start by `DatabaseMigrator`; no manual `dotnet ef database update` is
  needed.
- Implementation (2026-12-07):
  - Baseline before 020: unit 2,256, architecture 26, the two integration classes 10, frontend 58 files /
    457 tests. After: unit 2,286, architecture 26, integration (CourseRepositoryTests,
    CatalogReadRepositoryTests, TextSearchTests, DatabaseMigratorTests) 30, frontend 61 files / 480 tests.
    `dotnet format --verify-no-changes`, `npm run lint` and `npm run build` pass with no warnings.
  - The running API locked `src/EducationPlatform.Api/bin`, so the migration was generated with
    `--startup-project src/EducationPlatform.Infrastructure`, and the solution was built and tested with
    `--artifacts-path` (a git-ignored `artifacts/` folder, removed afterwards).
  - `TextSearchTests` (T004) also checks that `ё` matches `е` (FR-003).
  - The order is applied after the teacher join in `CourseRepository.GetPageAsync`, so EF Core keeps it
    in the paged SQL.
  - `catalog-filters.ts` adds `CATALOG_SORT_NOTE_KEYS`, and `course-filters.ts` adds
    `clearCourseFilters` (Clear keeps the order).
  - The FR-007 checks (T007, T028) render the filter bar with the real list hook and a late first answer.
  - T041 (quickstart, 2026-12-08), run partly; the user chose to skip the Admin and Student parts:
    - Seeded 50 teachers ("Ștefan Ionescu", "Ana Popescu") and 5,005 courses, marked by ID, then deleted them.
    - S1 (Catalog and API): "stefan", "Ștefan" and "SANATATE" match by teacher and title; `%` and `_`
      match only "Algebra 50% off" and "Intro_101". Not run as an Admin on `/courses`.
    - S2: the Draft course never appears in the Catalog; a Teacher searching other teachers' names gets 0.
      The Student check is not run.
    - S3 (Teacher): Oldest first sets `sort=oldest` and drops `page`; 22 courses over 3 pages, each once.
    - S4: default Next session with its note; `popescu` lists 2 Published courses; Newest first changes the
      note; `sort=bogus` falls back and is dropped from the address; Clear search keeps the order.
    - S5: Catalog `sort=popular` and a 201-character search return 400; `/courses?search=<201>` shows 200
      characters and loads. `GET /api/courses?sort=popular` is covered by unit tests only.
    - S6 (Catalog, 2,522 Published): the API answers in about 20 ms; the list changes 320-360 ms after the
      last keystroke (300 ms of it is the debounce). The 5,000-course Admin `/courses` timing is not run.
      The trigram index (research R7) is not needed so far.
