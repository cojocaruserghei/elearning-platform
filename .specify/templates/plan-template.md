# Implementation Plan: [FEATURE]

**Branch**: `[###-feature-name]` | **Date**: [DATE] | **Spec**: [link]

**Input**: Feature specification from `/specs/[###-feature-name]/spec.md`

**Note**: This template is filled in by the `/speckit-plan` command; its definition describes the execution workflow.

## Summary

[Extract from feature spec: primary requirement + technical approach from research]

## Technical Context

<!--
  Pre-filled with the EducationPlatform stack. Keep what applies, delete layers this
  feature does not touch, and add any NEW dependency with its justification.
-->

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`); TypeScript 6 for the frontend

**Primary Dependencies**: ASP.NET Core, FastEndpoints 9, MediatR 15, FluentValidation 12, EF Core 11 + Npgsql, ASP.NET Identity (bearer tokens), SignalR + Redis backplane, LiveKit SDK, .NET Aspire 17; frontend: React 19, Vite 8, Tailwind 4, TanStack Query 5, React Router 7, i18next

**Storage**: PostgreSQL 17 + pgvector (EF Core migrations in `src/EducationPlatform.Infrastructure/Persistence/Migrations`); Redis for cache and SignalR

**Testing**: xUnit + Moq + coverlet (`tests/EducationPlatform.UnitTests`), NetArchTest (`tests/EducationPlatform.ArchitectureTests`); integration tests and frontend tests: none yet

**Target Platform**: Web API (Kestrel, orchestrated by Aspire AppHost) + browser SPA

**Project Type**: Web application (Clean Architecture backend + React SPA)

**Layers touched**: [Domain / Application / Infrastructure / Api / Web: list only the ones this feature changes]

**Schema change**: [Yes: migration name `<PascalCaseChange>` / No]

**Performance Goals**: [feature-specific, or NEEDS CLARIFICATION]

**Constraints**: [feature-specific, e.g., realtime latency for live classrooms, or N/A]

**Scale/Scope**: [feature-specific, or N/A]

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Gates come from `.specify/memory/constitution.md`:

- [ ] **I. Layers**: Domain has no references; Application depends only on Domain; Infrastructure does not reference Api (architecture tests stay green)
- [ ] **II. Domain**: entities change through factories and methods; no public setters; time passed in
- [ ] **III. Use cases**: one folder per use case with Command/Query, Handler, Validator, Result, Error; expected failures returned as `Result.Failure`, not thrown; `TimeProvider`/`ICurrentUser` injected
- [ ] **IV. Endpoints**: one FastEndpoints class per action, DTOs in `DTO/`, named policy declared, every `Error` value mapped to an HTTP status
- [ ] **V. Persistence**: `IEntityTypeConfiguration` per entity, repository behind an Application interface, schema change shipped as a migration
- [ ] **VI. Tests**: unit tests planned for new entities, handlers, validators and endpoints (success + each error)
- [ ] **VII. Frontend**: feature folder layout, TanStack Query hooks via `api-client`, route guards, en/ro/ru translations
- [ ] **VIII. Realtime**: SignalR/LiveKit changes stay in `ClassroomHub` / `Infrastructure/LiveKit`
- [ ] **Quality gates**: `dotnet format`, `dotnet build`, unit tests, and `npm run lint` + `npm run build` if the frontend changed

## Project Structure

### Documentation (this feature)

```text
specs/[###-feature]/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)
<!--
  ACTION REQUIRED: Keep only the paths this feature creates or changes, replace
  <Feature>/<UseCase>/<Entity>/<Action> with real names, and mark each line NEW or MODIFIED.
-->

```text
src/
├── EducationPlatform.Domain/
│   ├── Entities/<Entity>.cs                                    # factory + behavior methods
│   └── Enums/<Entity>Status.cs
├── EducationPlatform.Application/
│   └── <Feature>/
│       ├── Interfaces/I<Entity>Repository.cs
│       └── UseCases/
│           ├── Commands/<UseCase>/
│           │   ├── <UseCase>Command.cs
│           │   ├── <UseCase>CommandHandler.cs
│           │   ├── <UseCase>CommandValidator.cs
│           │   ├── <UseCase>Result.cs
│           │   └── <UseCase>Error.cs
│           └── Queries/<UseCase>/
│               ├── <UseCase>Query.cs
│               └── <UseCase>QueryHandler.cs
├── EducationPlatform.Infrastructure/
│   ├── Persistence/
│   │   ├── Configurations/<Entity>Configuration.cs
│   │   ├── Repositories/<Entity>Repository.cs
│   │   └── Migrations/<timestamp>_<PascalCaseChange>.cs
│   ├── DependencyInjection.cs                                  # register new repositories/services
│   └── LiveKit/                                                # only for video changes
└── EducationPlatform.Api/
    ├── Endpoints/<Feature>/
    │   ├── <Action>Endpoint.cs
    │   └── DTO/<Action>Request.cs, <Action>Response.cs
    └── Hubs/ClassroomHub.cs                                    # only for realtime changes

tests/
├── EducationPlatform.UnitTests/
│   ├── Domain/Entities/<Entity>Tests.cs
│   ├── Application/<Feature>/<UseCase>CommandHandlerTests.cs
│   └── Api/Endpoints/<Feature>/<Action>EndpointTests.cs
└── EducationPlatform.ArchitectureTests/                         # extend only if new layer rules

frontend/education-platform-web/src/
├── features/<feature>/
│   ├── api/<feature>-api.ts
│   ├── hooks/use-<thing>.ts
│   ├── components/<Component>.tsx
│   └── types.ts
├── pages/<Name>Page.tsx
├── components/layout/navigation.ts                             # if a new menu entry
└── i18n/locales/{en,ro,ru}/translation.json
```

**Structure Decision**: [State which layers are touched and why; justify any path
outside the layout above]

## Complexity Tracking

> **Fill ONLY if Constitution Check has violations that must be justified**

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| [e.g., new project in the solution] | [current need] | [why the existing four layers are insufficient] |
| [e.g., throwing instead of a Result error] | [specific problem] | [why a Result error does not work] |
| [e.g., new NuGet/npm dependency] | [specific problem] | [why existing dependencies do not cover it] |
