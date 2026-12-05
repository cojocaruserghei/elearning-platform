# Implementation Plan: Public Course Catalog

**Branch**: `006-public-course-catalog` (not created yet; repository convention: `feature/public_course_catalog`) | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/006-public-course-catalog/spec.md`

## Summary

Guests can browse Published courses and open one to see its description, teacher and planned sessions,
without logging in. Pressing Enroll takes them through login or registration and back to the same
course, where 002's existing enroll step runs.

The backend adds a read-only `Catalog` feature:
- two anonymous, rate-limited endpoints (`GET /api/catalog/courses` and `/{id}`)
- each backed by one MediatR query
- each served by an EF Core projection that returns only public fields: the next session date, the
  upcoming session count and the teacher's display name, all computed in SQL

One composite index speeds up the next-session lookup. The enrollment response gains `isBlocked`, so the
page can show "You were removed".

The frontend adds:
- public `/catalog` routes with a guest layout
- a shared Markdown renderer
- `returnTo` handling on login and registration

See [research.md](./research.md) for each decision.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**:
- Backend (no new packages): ASP.NET Core (rate limiting), FastEndpoints 9, MediatR 15, FluentValidation 12,
  EF Core 11 + Npgsql
- Frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next
- **New**: npm `react-markdown` (research R11)

**Storage**: PostgreSQL 17. No new tables or columns; one index change on `CourseSessions`.

**Testing**:
- xUnit + Moq (`tests/EducationPlatform.UnitTests`)
- Testcontainers PostgreSQL integration tests (`tests/EducationPlatform.IntegrationTests`, existing
  `PostgresFixture`)
- NetArchTest
- Frontend: none (constitution gap)

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: Application, Infrastructure, Api, Web. Domain is unchanged.

**Schema change**: Yes. Migration `AddCourseSessionCatalogIndex`, index only (research R4).

**Performance Goals**: The catalog list p95 is under 300 ms with 1,000 Published courses (SC-003). Each
page costs one query plus one count.

**Constraints**:
- Anonymous access (FR-001)
- 60 requests per minute per IP, shared by both endpoints (FR-008)
- No private data in responses (FR-007, SC-002)
- `returnTo` accepted only as a same-origin path (FR-009)
- No caching, so data is never stale (research R7)

**Scale/Scope**:
- Up to about 1,000 Published courses, with page size at most 100
- 2 new endpoints and 1 changed response
- 2 new pages, 1 new layout, and changes to 2 existing pages

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**: `ICatalogReadRepository` and the read models are in Application. The EF projection
  and the `Users` join are in Infrastructure. The rate-limit policy and endpoints are in Api. No new
  project references.
- [x] **II. Domain**: no entity changes. The catalog only reads data.
- [x] **III. Use cases**:
  - `Catalog/UseCases/Queries/GetCatalogCourses/` has Query, Handler, Validator and Result.
  - `GetCatalogCourse/` has Query, Handler, Result and Error (`NotFound`).
  - `NotFound` is returned as `Result.Failure`, not thrown.
  - `TimeProvider` is injected for "now". `ICurrentUser` isn't needed: the result doesn't depend on the
    caller (research R9).
- [x] **IV. Endpoints**:
  - One sealed FastEndpoints class per action in `Api/Endpoints/Catalog/`, with DTOs in `DTO/`.
  - `NotFound` maps to 404, and an unexpected error value throws `InvalidOperationException`.
  - Routes are `/api/catalog/...` with `{id:guid}`.
  - **Exception**: `AllowAnonymous()` instead of a named policy. See Complexity Tracking.
- [x] **V. Persistence**:
  - `CatalogReadRepository` sits behind the Application interface, in `Persistence/Repositories/`.
  - The index change goes in `CourseSessionConfiguration` and ships as a migration.
- [x] **VI. Tests**:
  - Unit tests for both handlers (success and `NotFound`), the validator, `MarkdownExcerpt` and both
    endpoints, including the no-private-data check for SC-002.
  - Integration tests for the repository and the rate limit.
- [x] **VII. Frontend**:
  - `features/catalog/{api,hooks,components}` and `types.ts`.
  - Query hooks go through `api-client` with a `catalogQueryKeys` factory.
  - The pages are public on purpose, outside `ProtectedRoute`, per the spec.
  - All new text is in en, ro and ru.
- [x] **VIII. Realtime**: not touched. "Live now" is read from the session status; there are no SignalR
  or LiveKit changes.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, architecture and integration tests,
  `npm run lint` and `npm run build`.

**Result**: pass, with two justified exceptions (Complexity Tracking).

**Re-check after Phase 1 design**: still a pass.
- The data model adds no entities.
- The contract keeps the catalog separate from `/api/courses`.
- The only change outside the feature is the additive `EnrollmentResponse.IsBlocked`, and Backend owns
  that DTO.
- No new exceptions were found.

## Project Structure

### Documentation (this feature)

```text
specs/006-public-course-catalog/
├── spec.md              # Feature spec (input)
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R12
├── data-model.md        # Phase 1: read models, visibility rules, index change
├── quickstart.md        # Phase 1: end-to-end validation guide
├── contracts/
│   └── catalog-api.md   # Phase 1: catalog endpoints, EnrollmentResponse change, routes
├── checklists/          # Reviewer-owned (privacy, security, testing, ux)
└── tasks.md             # Phase 2 (/speckit-tasks; not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   └── Catalog/                                                          # NEW feature folder
│       ├── MarkdownExcerpt.cs                                            # NEW (R5)
│       ├── DTO/
│       │   ├── CatalogCourseSummary.cs                                   # NEW
│       │   ├── CatalogCoursePage.cs                                      # NEW
│       │   ├── CatalogCourseDetails.cs                                   # NEW
│       │   └── CatalogSession.cs                                         # NEW
│       ├── Interfaces/ICatalogReadRepository.cs                          # NEW
│       └── UseCases/Queries/
│           ├── GetCatalogCourses/
│           │   ├── GetCatalogCoursesQuery.cs                             # NEW
│           │   ├── GetCatalogCoursesQueryHandler.cs                      # NEW
│           │   ├── GetCatalogCoursesQueryValidator.cs                    # NEW
│           │   └── GetCatalogCoursesResult.cs                            # NEW
│           └── GetCatalogCourse/
│               ├── GetCatalogCourseQuery.cs                              # NEW
│               ├── GetCatalogCourseQueryHandler.cs                       # NEW
│               ├── GetCatalogCourseResult.cs                             # NEW
│               └── GetCatalogCourseError.cs                              # NEW
├── EducationPlatform.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/CourseSessionConfiguration.cs                  # MODIFIED (composite index)
│   │   ├── Repositories/CatalogReadRepository.cs                         # NEW (R2, R3)
│   │   └── Migrations/<timestamp>_AddCourseSessionCatalogIndex.cs        # NEW (+ snapshot MODIFIED)
│   └── DependencyInjection.cs                                            # MODIFIED (register repository)
└── EducationPlatform.Api/
    ├── Endpoints/
    │   ├── Catalog/
    │   │   ├── GetCatalogCoursesEndpoint.cs                              # NEW
    │   │   ├── GetCatalogCourseEndpoint.cs                               # NEW
    │   │   └── DTO/
    │   │       ├── GetCatalogCoursesRequest.cs                           # NEW (page, pageSize)
    │   │       ├── GetCatalogCourseRequest.cs                            # NEW (id)
    │   │       ├── CatalogCourseListResponse.cs                          # NEW
    │   │       ├── CatalogCourseItemResponse.cs                          # NEW
    │   │       ├── CatalogCourseDetailsResponse.cs                       # NEW
    │   │       └── CatalogSessionResponse.cs                             # NEW
    │   └── Enrollments/DTO/EnrollmentResponse.cs                         # MODIFIED (+IsBlocked)
    ├── Services/
    │   ├── CatalogRateLimiting.cs                                        # NEW (R6)
    │   └── IdentityRateLimiting.cs                                       # MODIFIED (neutral 429 text)
    └── Program.cs                                                        # MODIFIED (AddCatalogRateLimiting)

tests/
├── EducationPlatform.UnitTests/
│   ├── Application/Catalog/
│   │   ├── MarkdownExcerptTests.cs                                       # NEW
│   │   ├── GetCatalogCoursesQueryHandlerTests.cs                         # NEW
│   │   ├── GetCatalogCoursesQueryValidatorTests.cs                       # NEW
│   │   └── GetCatalogCourseQueryHandlerTests.cs                          # NEW
│   └── Api/Endpoints/
│       ├── Catalog/CatalogEndpointsTests.cs                              # NEW (incl. SC-002 shape check)
│       └── Enrollments/…                                                 # MODIFIED (IsBlocked)
└── EducationPlatform.IntegrationTests/
    └── Catalog/
        ├── CatalogReadRepositoryTests.cs                                 # NEW
        └── CatalogRateLimitingTests.cs                                   # NEW

frontend/education-platform-web/
├── package.json                                                          # MODIFIED (+react-markdown)
└── src/
    ├── App.tsx                                                           # MODIFIED (public /catalog routes)
    ├── lib/
    │   ├── return-to.ts                                                  # NEW (safeReturnTo, R10)
    │   └── api-client.ts                                                 # MODIFIED only if needed (R10)
    ├── components/
    │   ├── layout/GuestLayout.tsx                                        # NEW
    │   ├── layout/CatalogLayoutSwitch.tsx                                # NEW
    │   ├── layout/navigation.ts                                          # MODIFIED ("Browse courses")
    │   └── ui/MarkdownContent.tsx                                        # NEW (shared with 007)
    ├── features/
    │   ├── catalog/
    │   │   ├── types.ts                                                  # NEW
    │   │   ├── api/catalog-api.ts                                        # NEW
    │   │   ├── hooks/use-catalog-courses.ts                              # NEW (+ catalogQueryKeys)
    │   │   ├── hooks/use-catalog-course.ts                               # NEW
    │   │   ├── hooks/use-enroll-state.ts                                 # NEW (R9 table)
    │   │   └── components/
    │   │       ├── CatalogCourseCard.tsx                                 # NEW
    │   │       ├── CatalogSchedule.tsx                                   # NEW
    │   │       └── CatalogEnrollButton.tsx                               # NEW
    │   └── auth/…                                                        # MODIFIED (returnTo-aware login/register)
    ├── pages/
    │   ├── CatalogPage.tsx                                               # NEW
    │   ├── CatalogCoursePage.tsx                                         # NEW
    │   ├── LoginPage.tsx                                                 # MODIFIED (returnTo, register link)
    │   └── RegisterPage.tsx                                              # NEW here only if 005 T040 isn't done
    └── i18n/locales/{en,ro,ru}/translation.json                          # MODIFIED (catalog.* keys)
```

**Structure Decision**:
- All four backend layers except Domain change. The catalog is its own Application feature folder
  (`Catalog/`), because it serves anyone, with its own read models. That keeps the role-filtered `Courses`
  feature unchanged, as the spec asks.
- The frontend follows the constitution's feature layout. Two shared pieces go in `components/`:
  - `MarkdownContent`, because 007 needs it too
  - the guest layout, because it isn't specific to the catalog
- **Agent hand-off (AGENTS.md)**:
  - Backend delivers the catalog endpoints and `EnrollmentResponse.IsBlocked` first, against
    [contracts/catalog-api.md](./contracts/catalog-api.md).
  - Frontend then builds against the same contract.
  - The new npm dependency is Frontend's to add.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Catalog endpoints use `AllowAnonymous()` instead of one of the named policies (Principle IV) | FR-001: guests read the catalog without a token | None of the three named policies allows anonymous users. Adding a fourth "Anonymous" policy would only rename `AllowAnonymous()`. Precedent: the `Identity` and `Health` endpoints already use `AllowAnonymous()`. |
| New npm dependency `react-markdown` | 001 FR-018 and 007 FR-003 require Markdown rendered without raw HTML. The frontend has no renderer. | Plain text doesn't meet FR-018. `marked` + `DOMPurify` takes two packages and an HTML string. Writing our own parser is error-prone and unsafe. |
