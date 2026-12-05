# Implementation Plan: Course Invitations

**Branch**: `008-course-invitations` (not created yet; repository convention: `feature/course_invitations`) | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/008-course-invitations/spec.md`

## Summary

The owning teacher of a Published course invites people in two ways:
- registered Students, found by display name or exact email
- email addresses, which may not have an account yet

Each invitation has a secret token, stored only as a hash. A student accepts by enrolling. That
enrollment skips and clears a removal block, and marks the invitation Accepted in the same save
(002 FR-006d). A student can also decline, which is final.

The teacher lists and revokes invitations. Unpublishing or archiving the course revokes the Pending
ones, and the course's first session start expires them, both in the same save as that change
(001 FR-019, 003 FR-017).

**Delivery (009, 011)**: both features are built. Before its single save, the send handler:
- queues one `CourseInvitation` email per new invitation through `IEmailOutbox.Enqueue`, ignoring the
  email opt-out (FR-010)
- publishes `InvitationReceived` with `Email = null` for each invited registered student (FR-011)

The send response still returns each new invitation's link, so the teacher can copy it. See spec FR-007
for where the plain token is kept.

The backend adds a `CourseInvitation` entity, one table, the `GET /api/students` search, and seven
invitation endpoints. It also changes four existing handlers: enroll, unpublish, archive and start
session. The frontend adds:
- an Invitations tab on the 007 management page
- the "My invitations" page
- invitation handling on the 006 catalog page

See [research.md](./research.md) for each decision.

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**:
- Backend (no new packages): ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core +
  Npgsql, ASP.NET Identity, ASP.NET Core rate limiting
- Token generation and hashing use `System.Security.Cryptography` from the BCL (research R2)
- Frontend (no new packages): React 19, TanStack Query 5, React Router 7, i18next, Tailwind 4, Vitest
  (from 007)

**Storage**: PostgreSQL 17. New `CourseInvitations` table, with filtered unique indexes and a unique
token-hash index (data-model.md). Migration `AddCourseInvitations`.

**Testing**:
- xUnit + Moq unit tests for the entity, every handler and validator, and every endpoint
- Testcontainers PostgreSQL integration tests:
  - the filtered unique indexes
  - the student search, including exact-email matching
  - enrolling with an invitation in one save
  - revoke on unpublish and archive, expire on start (SC-003)
- NetArchTest stays green
- Vitest for the email-list parsing and the invitation status rules in the frontend

**Target Platform**: Web API (Kestrel, Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: all four.
- Domain: entity and enum
- Application: new `CourseInvitations` feature, the student search, and changes to four existing handlers
- Infrastructure: configuration, repository, migration, the identity search method
- Api: endpoints and a rate-limit policy
- Web: the tab, the page and the catalog changes

**Schema change**: Yes, one new table (`AddCourseInvitations`).

**Performance Goals**:
- SC-001: invite 20 students in one action in under a minute. One request handles up to 50 recipients
  with a fixed number of queries; there is no per-recipient round trip (research R6).
- Revoking and expiring are set-based, in the same save as the course or session change.

**Constraints**:
- Only the owning teacher sends, lists and revokes. Admins get 403 (FR-001).
- At most 50 recipients per request and 200 new invitations per course per UTC day (FR-013).
- Tokens are 256-bit random values, stored only as SHA-256 hashes (FR-007).
- The student search never returns emails and matches emails only exactly (FR-014).
- An invitation is never usable after the first session start, an unpublish or an archive (SC-003).

**Scale/Scope**:
- 1 entity, 1 enum, 1 table
- 8 new endpoints (1 search, 7 invitation) and 1 changed endpoint (enroll)
- 4 changed handlers
- 1 new tab, 1 new page, 1 changed page
- about 80 new translation keys in en, ro and ru

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [x] **I. Layers**:
  - `CourseInvitation` and `InvitationStatus` are in Domain.
  - Use cases and `ICourseInvitationRepository` are in Application.
  - The EF configuration, repository and migration are in Infrastructure.
  - Endpoints are in Api.
  - Token hashing uses only the BCL, so Application gains no framework reference.
- [x] **II. Domain**:
  - `CourseInvitation` is sealed, with `private set`.
  - Factories: `CreateForStudent` and `CreateForEmail`. They validate their inputs and throw
    `ArgumentException`.
  - Methods `Accept`, `Decline`, `Revoke` and `Expire` take the time and throw
    `InvalidOperationException` when the invitation isn't Pending (BR-001, BR-002).
  - Status is an enum in `Domain/Enums`.
- [x] **III. Use cases**:
  - Each command or query has its own folder under `Application/CourseInvitations/UseCases/`.
  - Each folder has its Result and Error enum.
  - Expected failures are returned, never thrown: `NotOwner`, `CourseNotPublished`, `CourseStarted`,
    `DailyLimitReached`, `NotPending`, `ConcurrentChange` and the others.
  - Time comes from `TimeProvider`, the caller from `ICurrentUser`, and writes go through
    `IUnitOfWork`.
- [x] **IV. Endpoints**:
  - One sealed class per endpoint, in `Api/Endpoints/CourseInvitations/` and `Api/Endpoints/Students/`,
    with DTOs in `DTO/`.
  - Policies are `AuthenticatedUser` or `TeacherOrAdmin`; ownership is checked in the handlers.
  - Error values map to 403, 404, 409 or 429.
  - The public token preview is the one anonymous endpoint, rate-limited like the catalog (research
    R10).
- [x] **V. Persistence**: `CourseInvitationConfiguration`, `CourseInvitationRepository`, and the
  `AddCourseInvitations` migration. No connection strings change.
- [x] **VI. Tests**:
  - Unit tests for every new type and for the changed handlers' new paths.
  - Integration tests for the indexes, the search and the one-save rules.
- [x] **VII. Frontend**:
  - Code goes in `features/invitations/{api,hooks,components}` plus `types.ts`, and pages in `src/pages`.
  - All HTTP goes through `api-client`, using query-key factories.
  - `/invitations` uses `RoleProtectedRoute(['Student'])`.
  - All new text is in en, ro and ru.
- [x] **VIII. Realtime**: not touched.
- [x] **Quality gates**: `dotnet format`, build, unit, architecture and integration tests,
  `npm run lint`, `npm run build`, `npm run test`.

**Result**: pass. No exceptions.

**Re-check after Phase 1 design**: still a pass.
- The data model adds one entity and one table.
- The contract adds `/api/students` and the invitation endpoints, and changes the enroll body
  compatibly: `invitationToken` is optional.
- Delivery uses 009's outbox and 011's publisher in the same save as the invitations, following their
  published contracts.

## Project Structure

### Documentation (this feature)

```text
specs/008-course-invitations/
├── spec.md              # Feature spec (input)
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R16
├── data-model.md        # Phase 1: entity, indexes, transitions, validity, result codes
├── quickstart.md        # Phase 1: end-to-end validation guide
├── contracts/
│   └── course-invitations-api.md   # Phase 1: endpoints, enroll change, error texts, routes
├── checklists/          # Reviewer-owned (privacy, security, testing, ux)
└── tasks.md             # Phase 2 (/speckit-tasks; not created here)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/CourseInvitation.cs                                        # NEW
│   └── Enums/InvitationStatus.cs                                           # NEW
├── EducationPlatform.Application/
│   ├── CourseInvitations/                                                  # NEW feature
│   │   ├── Interfaces/ICourseInvitationRepository.cs
│   │   ├── InvitationTokens.cs                                             # generate + hash (R2)
│   │   ├── InvitationValidity.cs                                           # usable-now rule (R4)
│   │   ├── InvitationRules.cs                                              # limits (50, 200, 256)
│   │   └── UseCases/
│   │       ├── Commands/SendCourseInvitations/                             # R6, R7, R8
│   │       ├── Commands/RevokeCourseInvitation/
│   │       ├── Commands/DeclineInvitation/
│   │       ├── Queries/GetCourseInvitations/
│   │       ├── Queries/GetMyInvitations/
│   │       └── Queries/GetInvitationPreview/                               # R10
│   ├── Identity/
│   │   ├── Interfaces/IIdentityService.cs                                  # MODIFIED (+SearchStudentsAsync, +FindByEmailsAsync, +FindByIdsAsync)
│   │   ├── DTO/StudentOption.cs                                            # NEW (Id, DisplayName, AvatarUrl)
│   │   └── UseCases/Queries/SearchStudents/                                # NEW (R9)
│   ├── Common/Interfaces/IUserProfileRepository.cs                         # MODIFIED (+GetDisplayNamesAsync)
│   ├── CourseSessions/Interfaces/ICourseSessionRepository.cs               # MODIFIED (+HasStartedSessionAsync)
│   ├── Enrollments/UseCases/Commands/EnrollStudent/                        # MODIFIED (token, auto-match; R3)
│   ├── Courses/UseCases/Commands/{UnpublishCourse,ArchiveCourse}/          # MODIFIED (revoke Pending; R5)
│   └── CourseSessions/UseCases/Commands/StartCourseSession/                # MODIFIED (expire Pending; R5)
├── EducationPlatform.Infrastructure/
│   ├── Persistence/Configurations/CourseInvitationConfiguration.cs         # NEW
│   ├── Persistence/Repositories/CourseInvitationRepository.cs              # NEW
│   ├── Persistence/Migrations/<timestamp>_AddCourseInvitations.cs          # NEW
│   ├── Persistence/EducationPlatformDbContext.cs                           # MODIFIED (DbSet)
│   ├── Identity/IdentityService.cs                                         # MODIFIED (search, find by emails)
│   └── DependencyInjection.cs                                              # MODIFIED (repository)
└── EducationPlatform.Api/
    ├── Endpoints/CourseInvitations/                                        # NEW (7 endpoints + DTO/ + InvitationConflicts.cs)
    ├── Endpoints/Students/SearchStudentsEndpoint.cs (+ DTO/)               # NEW
    ├── Endpoints/Enrollments/EnrollStudentEndpoint.cs (+ DTO)              # MODIFIED (optional body, new errors)
    ├── Endpoints/Courses/{Unpublish,Archive}CourseEndpoint.cs              # unchanged (handlers change)
    └── Services/InvitationRateLimiting.cs                                  # NEW (anonymous preview, R10)

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/Entities/CourseInvitationTests.cs                            # NEW
│   ├── Application/CourseInvitations/*Tests.cs                             # NEW (handlers, validators, tokens, validity)
│   ├── Application/Identity/SearchStudents*Tests.cs                        # NEW
│   ├── Application/Enrollments/EnrollStudentCommandHandlerTests.cs         # MODIFIED (invitation paths)
│   ├── Application/Courses/{Unpublish,Archive}CourseCommandHandlerTests.cs # MODIFIED (revoke)
│   ├── Application/CourseSessions/StartCourseSessionCommandHandlerTests.cs # MODIFIED (expire)
│   └── Api/Endpoints/{CourseInvitations,Students,Enrollments}/*Tests.cs    # NEW / MODIFIED
└── EducationPlatform.IntegrationTests/
    ├── CourseInvitations/CourseInvitationRepositoryTests.cs                # NEW (indexes, token lookup, daily count)
    ├── CourseInvitations/InvitationLifecycleTests.cs                       # NEW (one-save rules, SC-003)
    └── Identity/SearchStudentsTests.cs                                     # NEW (exact email, Active Students only)

frontend/education-platform-web/src/
├── features/invitations/                                                   # NEW feature folder
│   ├── types.ts
│   ├── api/invitations-api.ts
│   ├── hooks/{use-course-invitations,use-my-invitations,use-invitation-preview,use-invitation-mutations,use-student-search}.ts
│   ├── email-list.ts (+ .test.ts)                                          # paste parsing (R13)
│   └── components/{InvitationsTab,InviteDialog,StudentPicker,InviteResults,InvitationBanner}.tsx
├── features/courses/components/CourseManagementView.tsx                    # MODIFIED (Invitations tab, owner only)
├── features/enrollments/api/enrollments-api.ts                             # MODIFIED (enroll with token)
├── features/catalog/components/CatalogEnrollButton.tsx                     # MODIFIED (uses the invitation)
├── pages/CatalogCoursePage.tsx                                             # MODIFIED (?invitation=, banner)
├── pages/MyInvitationsPage.tsx                                             # NEW (/invitations)
├── pages/DashboardPage.tsx, components/layout/AppSidebar.tsx               # MODIFIED (count, nav item)
├── lib/problem-messages.ts                                                 # MODIFIED (invitation texts)
├── App.tsx                                                                 # MODIFIED (/invitations)
└── i18n/locales/{en,ro,ru}/translation.json                                # MODIFIED
```

**Structure Decision**:
- Backend: a new `CourseInvitations` feature in each layer, named after the entity like
  `CourseSessions`.
- The student search goes in `Identity`, because users and roles live there, next to 007's
  `ListTeachers`.
- The changes to enroll, unpublish, archive and start stay in their own features. They depend only on
  `ICourseInvitationRepository`, the way session handlers already depend on the course repository.
- Frontend: a new `features/invitations` folder. The catalog page and the 007 management view get
  small changes to host it.
- **Agent hand-off (AGENTS.md)**: Backend first delivers the contract in
  [contracts/course-invitations-api.md](./contracts/course-invitations-api.md), including the enroll
  body change, plus the migration. Frontend builds against the contract.

## Complexity Tracking

No constitution violations and no scope exceptions.

## Implementation Notes (2026-12-06)

Where the build differs from this plan:

- `InvitationEmails` checks addresses with `System.Net.Mail.MailAddress` plus the length and
  normalization rules, not a FluentValidation rule, because the send handler reports a bad address
  as the `InvalidEmail` outcome instead of failing the request (T008).
- Enroll-with-invitation unit tests live in
  `tests/EducationPlatform.UnitTests/Application/Enrollments/EnrollStudentWithInvitationTests.cs`, next to
  the existing `EnrollStudentCommandHandlerTests` (T042).
- The Invitations tab decides that a course has started from `useCourseSessions`: any Live or Completed
  session closes the tab. The server still enforces the rule.
- `ServiceDefaults` rewrites the trace `url.path` of `GET /api/invitations/{token}` to the route
  template, so the plain token never reaches the trace exporter (FR-007).
- `EnrollStudentEndpoint` clears FastEndpoints' default accepts metadata and uses
  `EnrollStudentRequestBinder`, so `POST /api/courses/{id}/enrollments` still works with no body (002)
  as well as with `{ "invitationToken": "..." }`. OpenAPI no longer lists a request body for it.
