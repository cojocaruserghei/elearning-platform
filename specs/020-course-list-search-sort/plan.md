# Implementation Plan: Course List Search and Sort

**Branch**: `020-course-list-search-sort` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/020-course-list-search-sort/spec.md`

## Summary

Both course lists get one search box that matches part of the course title **or** the teacher's display
name, ignoring letter case and accents, plus a choice of order by creation date:

- The **Courses list** (`/courses`) gets the search box and the order choice for every signed-in role. The
  choices are Newest first (default) and Oldest first. The Admin's status and teacher filters stay as they
  are.
- The public **Catalog** (`/catalog`) gets the same search box. Its order choices are Next session
  (default, today's order), Newest first and Oldest first.

**Technical approach**:

- **Matching**: accent-free matching uses PostgreSQL's `unaccent` extension with `ILIKE`, through
  `EF.Functions.Unaccent` (research R1). The extension is created by one migration.
- **Teacher names**: matched through a correlated `EXISTS` on users (R2), applied after the existing
  visibility rules (R3).
- **Orders**: two small enums, each ending in `Id` so paging stays stable (R4).
- **Frontend**: extends the 016 address-based filters and the search box (R8).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql 11
(`EF.Functions.Unaccent`, `EF.Functions.ILike`); frontend: React 19, TanStack Query 5, React Router 7,
i18next. No new packages.

**Storage**: PostgreSQL 17 + pgvector. New: the `unaccent` extension (contrib, already in the image).

**Testing**: xUnit + Moq (unit), Testcontainers PostgreSQL (`tests/EducationPlatform.IntegrationTests`),
NetArchTest (architecture), Vitest + Testing Library (frontend)

**Target Platform**: Web API + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure, Api, Web. Domain is unchanged.

**Schema change**: Yes: migration `AddUnaccentExtension` (creates the extension only; no table changes)

**Performance Goals**: results within 1 s of the user stopping typing, for up to 5,000 courses (SC-002);
no index needed at that size (R7)

**Constraints**:

- A search never widens what a role can see (FR-005, SC-004).
- The Catalog's limit of 60 requests a minute per IP is unchanged (R6).
- Search text is limited to 200 characters.

**Scale/Scope**: two list pages, two GET endpoints, no new endpoints

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- [x] **I. Layers**: the enums and filter records are plain Application types. `EF.Functions.Unaccent`
  is used only in Infrastructure repositories. Application gains no EF or Npgsql reference.
- [x] **II. Domain**: no entity changes.
- [x] **III. Use cases**: the two existing query folders (`GetCourses`, `GetCatalogCourses`) gain fields
  and validator rules. Both queries have no error enum today and need none: bad input is a validation
  failure.
- [x] **IV. Endpoints**: the two existing endpoints read `sort` and map it to the enum. A bad value
  becomes a validation error (400), like `ParseStatus` today. Policies are unchanged
  (`AuthenticatedUser`, and anonymous with `CatalogPerIp` for the Catalog).
- [x] **V. Persistence**: the filtering lives in `CourseRepository` and `CatalogReadRepository`, behind
  their existing interfaces. The extension is declared with `HasPostgresExtension` and shipped as the
  migration `AddUnaccentExtension`.
- [x] **VI. Tests**:
  - unit tests for the validators, handlers and endpoints
  - integration tests for matching, visibility and ordering against PostgreSQL
  - Vitest for the address helpers, filter bars and empty states
- [x] **VII. Frontend**:
  - code stays in `features/courses` and `features/catalog`
  - data goes through the TanStack Query hooks and `api-client`
  - routes and guards are unchanged
  - new keys are added to en, ro and ru
- [x] **VIII. Realtime**: not touched.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, architecture and integration tests, and
  `npm run lint`, `npm run build` and `npm test`.

No violations, so Complexity Tracking is empty.

**Post-design re-check (after Phase 1)**: still passes. The contracts change only the query parameters
of two existing GET endpoints. The response shapes are unchanged. The one schema change is an extension
created by a named migration.

## Project Structure

### Documentation (this feature)

```text
specs/020-course-list-search-sort/
├── spec.md
├── plan.md              # this file
├── research.md          # R1–R9
├── data-model.md        # query models, sort enums, database extension
├── quickstart.md        # validation scenarios S1–S5
├── contracts/
│   ├── courses-list-api.md   # GET /api/courses: search (title or teacher) and sort
│   ├── catalog-list-api.md   # GET /api/catalog/courses: search and sort
│   └── ui.md                 # Courses and Catalog filter bars, states, translation keys
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks, not created here
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   ├── Courses/
│   │   ├── Models/CourseListFilter.cs                     # MODIFIED: + Sort (CourseListSort)
│   │   ├── Models/CourseListSort.cs                       # NEW: Newest, Oldest
│   │   └── UseCases/Queries/GetCourses/
│   │       ├── GetCoursesQuery.cs                         # MODIFIED: + Sort
│   │       ├── GetCoursesQueryHandler.cs                  # MODIFIED: passes Sort into the filter
│   │       └── GetCoursesQueryValidator.cs                # MODIFIED: Sort is a defined value
│   └── Catalog/
│       ├── Interfaces/ICatalogReadRepository.cs           # MODIFIED: GetPageAsync takes CatalogListFilter
│       ├── Models/CatalogListFilter.cs                    # NEW: Search, Sort
│       ├── Models/CatalogSort.cs                          # NEW: NextSession, Newest, Oldest
│       └── UseCases/Queries/GetCatalogCourses/
│           ├── GetCatalogCoursesQuery.cs                  # MODIFIED: + Search, Sort
│           ├── GetCatalogCoursesQueryHandler.cs           # MODIFIED: builds CatalogListFilter
│           └── GetCatalogCoursesQueryValidator.cs         # MODIFIED: search ≤ 200, Sort defined
├── EducationPlatform.Infrastructure/
│   └── Persistence/
│       ├── EducationPlatformDbContext.cs                  # MODIFIED: HasPostgresExtension("unaccent")
│       ├── TextSearch.cs                                  # NEW: shared "contains, any case, any accent" pattern
│       ├── Repositories/CourseRepository.cs               # MODIFIED: title-or-teacher search, sort
│       ├── Repositories/CatalogReadRepository.cs          # MODIFIED: search, sort, CreatedAt on the row
│       └── Migrations/<timestamp>_AddUnaccentExtension.cs # NEW
└── EducationPlatform.Api/
    └── Endpoints/
        ├── Courses/GetCoursesEndpoint.cs                  # MODIFIED: parse sort
        ├── Courses/DTO/GetCoursesRequest.cs               # MODIFIED: + Sort
        ├── Catalog/GetCatalogCoursesEndpoint.cs           # MODIFIED: parse sort, pass search
        └── Catalog/DTO/GetCatalogCoursesRequest.cs        # MODIFIED: + Search, Sort

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/Courses/GetCoursesQueryHandlerTests.cs + validator tests     # MODIFIED
│   ├── Application/Catalog/GetCatalogCoursesQueryHandlerTests.cs + validator    # MODIFIED
│   └── Api/Endpoints/{Courses,Catalog}/*EndpointTests.cs                        # MODIFIED: sort parsing, 400
└── EducationPlatform.IntegrationTests/
    ├── Courses/CourseRepositoryTests.cs                   # MODIFIED: accents, teacher, visibility, order
    └── Catalog/CatalogReadRepositoryTests.cs              # MODIFIED: same for the Catalog

frontend/education-platform-web/src/
├── features/courses/
│   ├── course-filters.ts (+ test)                         # MODIFIED: + sort in the address
│   ├── components/CourseFilters.tsx (+ test)              # MODIFIED: search + order for all, Admin-only filters
│   ├── hooks/use-courses.ts                               # MODIFIED: keepPreviousData
│   └── types.ts                                           # MODIFIED: GetCoursesParams.sort
├── features/catalog/
│   ├── catalog-filters.ts (+ test)                        # NEW: search, sort, page in the address
│   ├── components/CatalogFilters.tsx (+ test)             # NEW
│   ├── api/catalog-api.ts                                 # MODIFIED: search, sort
│   └── types.ts                                           # MODIFIED: CatalogListParams
├── pages/CoursesPage.tsx                                  # MODIFIED: bar for every role, no-match state
├── pages/CatalogPage.tsx                                  # MODIFIED: bar, order note, no-match state
└── i18n/locales/{en,ro,ru}/translation.json               # MODIFIED: new keys (contracts/ui.md)
```

**Structure Decision**:

- The feature changes two existing read paths end to end. The backend changes stay inside the existing
  `GetCourses` and `GetCatalogCourses` use cases and their repositories.
- `TextSearch` is a small Infrastructure helper. It builds the escaped pattern, so both repositories match
  the same way.
- Backend work (`src/`, `tests/`) and frontend work (`frontend/`) follow the AGENTS.md ownership table.
  The two contracts in `contracts/` are the hand-off between them.

## Complexity Tracking

No constitution violations.
