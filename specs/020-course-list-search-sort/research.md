# Research: Course List Search and Sort (020)

All unknowns from the plan's Technical Context are resolved here. Each section gives the decision, why it
was chosen and what else was considered.

## R1. Matching that ignores accents and letter case

**Decision**: Use PostgreSQL's `unaccent` extension together with `ILIKE`. Both sides are stripped of
accents in SQL: `unaccent(column) ILIKE unaccent(pattern)`. EF Core writes this through
`EF.Functions.Unaccent(...)` and `EF.Functions.ILike(..., escape)`, both from
Npgsql.EntityFrameworkCore.PostgreSQL 11 (already referenced). The extension is declared in the model with
`modelBuilder.HasPostgresExtension("unaccent")` and created by a new migration, `AddUnaccentExtension`.

**Rationale**:

- `unaccent` ships with PostgreSQL's contrib modules. It is present in the `pgvector/pgvector:0.8.7-pg17`
  image used by `compose.yaml` and by the integration-test container (checked: `unaccent.control` is
  installed).
- It has been a "trusted" extension since PostgreSQL 13, so the app's database user can create it without
  superuser rights.
- Its default rules cover Romanian (ă â î ș ț, including the cedilla forms ş ţ), French and German accents,
  and Russian ё → е, which covers the three UI languages (spec FR-003).
- Stripping the pattern too means a search typed with accents ("Ștefan") also finds "Stefan" (clarification 1).
- The `%`, `_` and `\` escaping in `LikePatterns.Escape` is unaffected, because `unaccent` leaves those
  characters alone.

**Alternatives considered**:

- *ICU collation that ignores accents (`und-u-ks-level1`)*: PostgreSQL 17 does not allow `LIKE` with
  nondeterministic collations, and "contains" matching needs `LIKE`. Rejected.
- *Storing an accent-free copy of the title and the display name*: two new columns, a backfill, and the
  teacher's name lives on another table (`AspNetUsers`) and changes there. More moving parts for no gain at
  this scale. Rejected.
- *Removing accents in C# before the query*: it only handles the search text, not the stored values, so
  "stefan" would still miss "Ștefan". Rejected.

## R2. Searching by teacher name

**Decision**: A course matches when its title matches **or** a user exists whose ID is the course's
`TeacherId` and whose `DisplayName` matches. This is written as a correlated `EXISTS` on `dbContext.Users`
inside the same `Where`, before counting and paging. A null or empty display name never matches.

**Rationale**: the filter has to run before `CountAsync` and `Skip`/`Take` so that the total and the pages
are right (FR-014, SC-003). The Courses list today joins the teacher only after counting, to read the
name. A correlated `EXISTS` keeps that join as it is and translates to one SQL statement. The Catalog
query already joins the teacher in `PublishedCourses`, so it filters on the joined `TeacherDisplayName`.

**Alternatives considered**: moving the teacher join before the filter in `CourseRepository` (a bigger
rewrite of a query that 016 tests cover), or loading the matching teacher IDs first (two round trips, and
it breaks when many teachers match). Rejected.

## R3. Visibility stays first

**Decision**: the role rules (Admin: every course; Teacher: own courses; Student: Published or actively
enrolled) and the Catalog's Published-only rule are applied before the search, exactly as today. The search
only adds an extra `Where` (FR-005, SC-004).

**Rationale**: `GetCoursesQueryHandler` already computes `teacherId` and `visibleToStudentId` from
`ICurrentUser`, and `CourseRepository.GetPageAsync` applies them before the 016 filters. The new search
joins those filters. The teacher-name match uses only `DisplayName`, never `Email` or `UserName` (spec
Assumptions), so a search can't be used to probe email addresses.

## R4. Order choices and stable paging

**Decision**:

- **Courses list**: new enum `CourseListSort { Newest = 1, Oldest = 2 }` in
  `Application/Courses/Models/`. `Newest` is today's order, `CreatedAt DESC, Id`. `Oldest` is
  `CreatedAt ASC, Id`.
- **Catalog**: new enum `CatalogSort { NextSession = 1, Newest = 2, Oldest = 3 }` in
  `Application/Catalog/Models/`. `NextSession` is today's order (006 FR-004): undated courses last, then
  next session, then title, then `Id`. `Newest` and `Oldest` order by `CreatedAt`, then `Id`.
  `PublishedCourseRow` gains `CreatedAt` so it can be sorted on.
- **Query string**: `sort=newest|oldest` on `/api/courses`, and `sort=next|newest|oldest` on
  `/api/catalog/courses`. Case is ignored. Leaving it out gives the default. Any other value is refused
  with 400.

**Rationale**: the final `Id` makes every order total, so courses created at the same moment never swap
places between pages (FR-010, SC-003). Short lower-case words keep shared links readable. The endpoint
parses the text the same way `GetCoursesEndpoint.ParseStatus` does today, and a bad value becomes a
validation error. The frontend never sends an unknown value: it drops one it reads from the address
(spec Edge Cases).

**Alternatives considered**: a generic `orderBy=createdAt&direction=desc` pair. It invites orders the UI
doesn't offer, and each one then has to be validated and indexed. Rejected for two fixed sets of choices.

## R5. Catalog search input

**Decision**: `GetCatalogCoursesQuery` gains `Search` and `Sort`, and `GetCatalogCoursesQueryValidator`
gains the same 200-character rule as `GetCoursesQueryValidator.MaxSearchLength` (FR-006).
`ICatalogReadRepository.GetPageAsync` gains a `CatalogListFilter(string? Search, CatalogSort Sort)`
argument. Blank search means none.

**Rationale**: this mirrors 016's `CourseListFilter`, so both lists read the same way.

## R6. Request limits on the public Catalog

**Decision**: keep `CatalogPerIp` (60 requests a minute per IP) unchanged.

**Rationale**: the search box waits 300 ms after the last keystroke (the 016 pattern in `CourseFilters`),
and TanStack Query asks only when the search, order or page changes. A visitor typing a few searches
stays far below 60 a minute. If someone goes over, the page shows the existing 429 message
(`CatalogRequestError`).

## R7. Speed

**Decision**: no new index.

**Rationale**: SC-002 asks for results within 1 second on up to 5,000 courses. A sequential scan with
`unaccent` and `ILIKE` over 5,000 short titles and names takes a few milliseconds in PostgreSQL. A
trigram index (`pg_trgm`, also installed) on an `IMMUTABLE` wrapper around `unaccent` can be added later
if lists grow by orders of magnitude. Adding it now would mean writing and maintaining that wrapper
function for no visible gain.

## R8. Frontend state and layout

**Decision**:

- **Courses list**: `features/courses/course-filters.ts` gains `sort: 'newest' | 'oldest'`, read from and
  written to the address like the 016 filters. The default is not written (FR-012). `CourseFilters` takes a
  `showAdminFilters` prop: the search box and order select show for everyone, and the status select and
  teacher combobox only for Admins. `CoursesPage` stops limiting the bar to Admins.
- **Catalog**: a new `features/catalog/catalog-filters.ts` holds `search`, `sort` (`next | newest |
  oldest`) and `page`, and a new `CatalogFilters` component gives the same search box (300 ms wait) and an
  order select. `CatalogPage` reads them from the address, and the note under the heading names the chosen
  order.
- **Query keys and requests**: `coursesQueryKeys.list(...)` and the catalog query key include the search
  and sort, so only the latest search is shown (FR-007). `useCatalogCourses` already sets
  `placeholderData: keepPreviousData`. `useCourses` gains it too, so the Courses list keeps the old page
  visible and dimmed while the next one loads, as the spec's loading state asks.
- **No match**: the "no match + Clear" state that 016 built for Admins (FR-004b) is used for every role,
  and the Catalog gets the same state.

**Rationale**: it reuses the 016 search box, its 300 ms wait, and the address handling and tests that
already exist, instead of building a second set.

## R9. Tests

**Decision**:

- **Unit tests**:
  - validators (search length, sort enum)
  - handlers (they pass the filter and sort to the repository)
  - endpoints (they read `sort`, and an unknown value gives 400)
- **Integration tests** (Testcontainers PostgreSQL), in `CourseRepositoryTests` and
  `CatalogReadRepositoryTests`:
  - letter case and accents in both directions
  - teacher-name matches
  - `%` and `_` matched literally
  - visibility per role, so a search reveals no hidden course
  - order and paging with equal `CreatedAt` values
- **Vitest**: the address helpers, `CourseFilters` (Admin vs others), `CatalogFilters`, and the no-match
  states.

**Rationale**: accent matching only exists in PostgreSQL, so it has to be checked against a real database.
The constitution's "current gaps" note (no integration or frontend tests) is out of date: both test
projects exist and are used by 014–019.
