# EducationPlatform Constitution

EducationPlatform is an e-learning platform where teachers run courses, students enroll, and course sessions are held as live classrooms with video (LiveKit) and chat (SignalR). It has a .NET 11 backend built with Clean Architecture and a React 19 single-page frontend, both in this repository.

Every rule below comes from code, configuration, or tests that already exist in this repository. Where the codebase has no consistent pattern, this document says so instead of making one up.

## Core Principles

### I. Clean Architecture Layer Boundaries (NON-NEGOTIABLE)

The backend is split into four layers. Dependencies point inward only:

| Layer | Project | May reference |
|-------|---------|---------------|
| Domain | `src/EducationPlatform.Domain` | nothing |
| Application | `src/EducationPlatform.Application` | Domain |
| Infrastructure | `src/EducationPlatform.Infrastructure` | Domain, Application |
| Api | `src/EducationPlatform.Api` | Application, Infrastructure, ServiceDefaults |

- Domain MUST NOT reference any project or outside framework.
- Application MUST NOT reference Infrastructure, Api, or infrastructure frameworks such as EF Core, Npgsql, or Redis. It declares interfaces (repositories, `IUnitOfWork`, `ICurrentUser`), and Infrastructure implements them.
- Infrastructure MUST NOT reference Api or ASP.NET-only frameworks.
- These rules are enforced by `tests/EducationPlatform.ArchitectureTests` (`LayerDependencyTests`, `ProjectReferenceTests`). A change that breaks these tests is wrong, even if it compiles.

*Source: the `.csproj` project references and the architecture tests.*

### II. Rich Domain Entities

- Entities in `Domain/Entities` are `sealed`. They have a private parameterless constructor for EF and `private set` properties.
- New instances are made through a static factory (`Course.Create(...)`). Factories check their inputs and throw `ArgumentException` when an invariant is broken.
- State changes go through methods on the entity (`course.Publish(now)`), never by setting properties from outside.
- Child collections are exposed as `IReadOnlyCollection<T>` backed by a private `List<T>`.
- Lifecycle states are enums in `Domain/Enums` (`CourseStatus`, `CourseSessionStatus`, `EnrollmentStatus`, `LiveClassroomStatus`).
- Entities receive time as a `DateTimeOffset` argument and never read the clock themselves.

### III. Use Cases as CQRS Handlers with Explicit Results

- Each use case lives in its own folder: `Application/<Feature>/UseCases/{Commands|Queries}/<UseCase>/`.
- The folder holds: `<UseCase>Command` or `Query`, `<UseCase>CommandHandler` or `QueryHandler`, an optional `<UseCase>CommandValidator` (FluentValidation), `<UseCase>Result`, and `<UseCase>Error` (an enum).
- Handlers are `sealed`, implement MediatR `IRequestHandler<,>`, and take their dependencies through primary constructors.
- Expected business failures (not found, forbidden, wrong status) are returned as `Result.Failure(Error.X)`, never thrown. A result has a `Succeeded` flag and static `Success(...)` and `Failure(...)` factories.
- Input is validated by FluentValidation validators. `ValidationBehavior<,>` in `Application/Common/Behaviors` runs them as a MediatR pipeline step.
- Handlers get the time from an injected `TimeProvider` and the caller from `ICurrentUser`. They MUST NOT call `DateTime.Now` or `DateTimeOffset.UtcNow` directly.
- Writes are saved through `IUnitOfWork.SaveChangesAsync`.
- Feature-level interfaces go in `Application/<Feature>/Interfaces`; shared ones go in `Application/Common/Interfaces`.

### IV. Thin HTTP Endpoints

- REST endpoints use FastEndpoints, one `sealed` class per endpoint, in `Api/Endpoints/<Feature>/<Action>Endpoint.cs`. Request and response types go in `Api/Endpoints/<Feature>/DTO/`. Courses, CourseSessions, Enrollments, and LiveClassrooms follow this. The older `Identity/`, `Users/`, and `Health/` folders keep request types next to the endpoint. New features MUST use `DTO/`.
- An endpoint does three things: map the request to a command or query, send it through MediatR `ISender`, and turn each `Error` value into an HTTP response:
  - `NotFound` → 404
  - `Forbidden` → 403
  - a status or conflict error → 409 with a `ProblemDetails` body
  - an unexpected error value → throw `InvalidOperationException`
- Routes use the `/api/<resource>` prefix and constrain IDs with `{id:guid}`.
- Authorization: each endpoint declares one of the named policies, `AdminOnly`, `TeacherOrAdmin` or `AuthenticatedUser`. Ownership checks (for example, "the teacher owns this course") are done in the handler, not in the endpoint.
- Business logic MUST NOT live in endpoints.

### V. Persistence Belongs to Infrastructure

- EF Core with Npgsql (PostgreSQL 17 with pgvector). The context is `EducationPlatformDbContext`.
- Entity mappings are written as `IEntityTypeConfiguration<T>` in `Infrastructure/Persistence/Configurations/<Entity>Configuration.cs`.
- Repositories go in `Infrastructure/Persistence/Repositories/` and implement the Application interfaces.
- Every schema change ships as an EF migration in `Infrastructure/Persistence/Migrations/`, named in PascalCase after the change (`AddCourseSessions`, `FixEnrollmentCourseRelationship`).
- At design time the connection string comes from User Secrets (`education-platform-db`) through `EducationPlatformDbContextFactory`. Connection strings and secrets MUST NOT be committed.

### VI. Testing Discipline

- Backend tests use xUnit, Moq, and coverlet.
- Unit tests in `tests/EducationPlatform.UnitTests/` mirror the source layout: `Domain/Entities/`, `Application/<Feature>/`, `Api/Endpoints/<Feature>/`, `Api/Services/`. Files are named `<TypeUnderTest>Tests.cs`.
- New domain behavior, use-case handlers, validators, and endpoints SHOULD get unit tests that cover the success path and each `Error` value. This is the existing practice for Courses, CourseSessions, and Enrollments.
- Architecture tests MUST keep passing.
- Current gaps, recorded here rather than hidden:
  - `tests/EducationPlatform.IntegrationTests` holds only a placeholder.
  - There is no coverage threshold.
  - Adding any of these is a deliberate decision, not a requirement of this document.

### VII. Frontend Conventions

- The frontend lives in `frontend/education-platform-web/`. It uses React 19, TypeScript, Vite, Tailwind CSS 4, TanStack Query, and React Router.
- Code is grouped by feature: `src/features/<feature>/{api,hooks,components}/` plus `types.ts`. Route pages go in `src/pages/`, shared layout and UI in `src/components/{layout,ui}/`, and shared infrastructure in `src/lib/`.
- Naming: components and pages are PascalCase `.tsx`. Hooks, API modules, and other files are kebab-case `.ts` (`use-courses.ts`, `courses-api.ts`).
- Server data is read through TanStack Query hooks with query-key factories (`coursesQueryKeys`). HTTP goes through `src/lib/api-client.ts`, which handles the bearer token and refresh. Components MUST NOT call `fetch` directly.
- Protected screens are wrapped in `ProtectedRoute` or `RoleProtectedRoute`.
- User-facing text goes through i18next. The supported locales are `en`, `ro`, and `ru`. New keys SHOULD be added to all three. Today `ro` and `ru` each have 40 of the 70 keys in `en`. The missing ones include the `roles.*` and `common.*` groups. This is a known gap.

### VIII. Realtime and External Services

- Live classroom chat uses SignalR (`Api/Hubs/ClassroomHub.cs`) with a Redis backplane.
- In-app notifications are pushed over a second, send-only hub, `Api/Hubs/NotificationsHub.cs`, to `Clients.User` on the same backplane. It has no client methods; `NotificationPushInterceptor` sends only after the save commits (022).
- Video uses LiveKit through `Livekit.Server.Sdk.Dotnet`, wrapped in `Infrastructure/LiveKit`.
- Email goes out over SMTP through the outbox in `Infrastructure/Email` (MailKit). Use cases queue it with `IEmailOutbox` and never call SMTP directly.
- Local services (PostgreSQL, Redis, LiveKit, and the Mailpit mail catcher) run from `compose.yaml`. The Aspire AppHost (`src/EducationPlatform.AppHost`) connects them to the API. Observability and resilience defaults live in `src/EducationPlatform.ServiceDefaults`.

## Conventions

- **C# style**: nullable reference types and implicit usings are on for the whole solution (`Directory.Build.props`). Use file-scoped namespaces that match the folder path, one type per file, PascalCase names, and `sealed` classes and records by default.
- **Formatting**: `.editorconfig` sets UTF-8, CRLF line endings, 4-space indents (2 for JSON and YAML), trimmed trailing whitespace, and a final newline.
- **Branches**: `feature/<snake_case_name>`, for example `feature/course_sessions` or `feature/front_courses`.
- **Commits**: short free-form messages in lowercase, with no enforced format such as Conventional Commits.

## Quality Gates

The repository's git hooks (`core.hooksPath = .githooks`) enforce these gates. They MUST pass before code is shared:

| Gate | Command | When |
|------|---------|------|
| Formatting | `dotnet format EducationPlatform.slnx --verify-no-changes` | pre-commit, when .NET files change |
| Build | `dotnet build EducationPlatform.slnx` | pre-push |
| Unit tests | `dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj` | pre-push |
| Architecture tests | `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj` | not in any hook yet; run when layers change |
| Frontend lint and build | `npm run lint` and `npm run build` in `frontend/education-platform-web` | not in any hook yet |

There is no CI pipeline. The hooks are the only automated gate.

## Governance

- This constitution overrides conflicting guidance in specs, plans, and tasks. The Constitution Check in each plan MUST confirm compliance with Principles I–VIII, or justify each exception in its Complexity Tracking table.
- Amendments: change this file in the same commit as the code change that motivates it, and bump the version:
  - MAJOR when a principle is removed or redefined
  - MINOR when a principle is added
  - PATCH for clarifications
- Gaps listed as "current gaps" are known facts, not violations. Closing one is a feature in its own right.

**Version**: 1.0.3 | **Ratified**: 2026-12-04 | **Last Amended**: 2026-12-08
