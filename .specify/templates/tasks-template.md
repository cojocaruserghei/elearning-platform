---

description: "Task list template for feature implementation"
---

# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Constitution Principle VI expects unit tests for new entities, handlers, validators and endpoints (success path + each `Error` value). Leave them out only if the spec says to, and note why.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions (EducationPlatform)

| Layer | Path |
|-------|------|
| Domain | `src/EducationPlatform.Domain/{Entities,Enums}/` |
| Application | `src/EducationPlatform.Application/<Feature>/{Interfaces,UseCases/{Commands,Queries}/<UseCase>}/` |
| Infrastructure | `src/EducationPlatform.Infrastructure/Persistence/{Configurations,Repositories,Migrations}/`, `DependencyInjection.cs` |
| Api | `src/EducationPlatform.Api/Endpoints/<Feature>/` (+ `DTO/`), `Hubs/ClassroomHub.cs` |
| Unit tests | `tests/EducationPlatform.UnitTests/{Domain/Entities,Application/<Feature>,Api/Endpoints/<Feature>}/` |
| Frontend | `frontend/education-platform-web/src/{features/<feature>/{api,hooks,components},pages,i18n/locales/{en,ro,ru}}/` |

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add <PascalCaseChange> --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
docker compose up -d   # postgres, redis, livekit
# frontend (from frontend/education-platform-web)
npm run lint
npm run build
```

<!--
  ============================================================================
  IMPORTANT: The tasks below are SAMPLE TASKS for illustration purposes only.

  The /speckit-tasks command MUST replace these with actual tasks based on:
  - User stories from spec.md (with their priorities P1, P2, P3...)
  - Feature requirements from plan.md
  - Entities from data-model.md
  - Endpoints from contracts/

  Tasks MUST be organized by user story so each story can be:
  - Implemented independently
  - Tested independently
  - Delivered as an MVP increment

  DO NOT keep these sample tasks in the generated tasks.md file.
  ============================================================================
-->

## Phase 1: Setup

**Purpose**: Make sure the local environment can build and run the feature

- [ ] T001 Start local services with `docker compose up -d` and confirm the `education-platform-db` user secret is set
- [ ] T002 Confirm the baseline is green: `dotnet build EducationPlatform.slnx` and unit tests pass
- [ ] T003 [P] Add any new NuGet/npm dependency approved in plan.md (Complexity Tracking)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Domain model and persistence that every story in this feature needs

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T004 [P] Add/extend entity with factory + behavior methods in src/EducationPlatform.Domain/Entities/[Entity].cs
- [ ] T005 [P] Add status enum in src/EducationPlatform.Domain/Enums/[Entity]Status.cs
- [ ] T006 [P] Unit tests for entity invariants and transitions in tests/EducationPlatform.UnitTests/Domain/Entities/[Entity]Tests.cs
- [ ] T007 Add EF mapping in src/EducationPlatform.Infrastructure/Persistence/Configurations/[Entity]Configuration.cs and DbSet in EducationPlatformDbContext.cs
- [ ] T008 Declare repository interface in src/EducationPlatform.Application/[Feature]/Interfaces/I[Entity]Repository.cs
- [ ] T009 Implement repository in src/EducationPlatform.Infrastructure/Persistence/Repositories/[Entity]Repository.cs and register it in DependencyInjection.cs
- [ ] T010 Create migration: `dotnet ef migrations add [PascalCaseChange] --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations`

**Checkpoint**: Foundation ready. `dotnet build` and architecture tests pass, so user story work can begin

---

## Phase 3: User Story 1 - [Title] (Priority: P1) 🎯 MVP

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 1

- [ ] T011 [P] [US1] Handler tests (success + each Error) in tests/EducationPlatform.UnitTests/Application/[Feature]/[UseCase]CommandHandlerTests.cs
- [ ] T012 [P] [US1] Validator tests in tests/EducationPlatform.UnitTests/Application/[Feature]/[UseCase]CommandValidatorTests.cs
- [ ] T013 [P] [US1] Endpoint tests (status code per Error) in tests/EducationPlatform.UnitTests/Api/Endpoints/[Feature]/[Action]EndpointTests.cs

### Implementation for User Story 1

- [ ] T014 [P] [US1] Command, Result, Error in src/EducationPlatform.Application/[Feature]/UseCases/Commands/[UseCase]/
- [ ] T015 [P] [US1] Validator in src/EducationPlatform.Application/[Feature]/UseCases/Commands/[UseCase]/[UseCase]CommandValidator.cs
- [ ] T016 [US1] Handler using ICurrentUser, TimeProvider, IUnitOfWork in .../[UseCase]/[UseCase]CommandHandler.cs (depends on T014)
- [ ] T017 [P] [US1] Request/response DTOs in src/EducationPlatform.Api/Endpoints/[Feature]/DTO/
- [ ] T018 [US1] Endpoint with route `/api/[resource]`, named policy, Error → HTTP mapping in src/EducationPlatform.Api/Endpoints/[Feature]/[Action]Endpoint.cs
- [ ] T019 [P] [US1] Frontend API call + types in frontend/education-platform-web/src/features/[feature]/api/[feature]-api.ts and types.ts
- [ ] T020 [US1] TanStack Query hook (with query keys) in frontend/education-platform-web/src/features/[feature]/hooks/use-[thing].ts
- [ ] T021 [US1] Page/component (+ route guard) in frontend/education-platform-web/src/pages/[Name]Page.tsx
- [ ] T022 [P] [US1] Translation keys in frontend/education-platform-web/src/i18n/locales/{en,ro,ru}/translation.json

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently

---

## Phase 4: User Story 2 - [Title] (Priority: P2)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 2

- [ ] T023 [P] [US2] Handler tests in tests/EducationPlatform.UnitTests/Application/[Feature]/[UseCase]QueryHandlerTests.cs
- [ ] T024 [P] [US2] Endpoint tests in tests/EducationPlatform.UnitTests/Api/Endpoints/[Feature]/[Action]EndpointTests.cs

### Implementation for User Story 2

- [ ] T025 [P] [US2] Query + handler in src/EducationPlatform.Application/[Feature]/UseCases/Queries/[UseCase]/
- [ ] T026 [US2] Endpoint + DTOs in src/EducationPlatform.Api/Endpoints/[Feature]/
- [ ] T027 [US2] Frontend hook + UI in frontend/education-platform-web/src/features/[feature]/

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

[Add more user story phases as needed, following the same pattern]

---

## Phase N: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution

- [ ] TXXX `dotnet format EducationPlatform.slnx --verify-no-changes` (pre-commit gate)
- [ ] TXXX `dotnet build EducationPlatform.slnx` + unit tests (pre-push gate)
- [ ] TXXX Architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj`
- [ ] TXXX [P] `npm run lint` and `npm run build` in frontend/education-platform-web (if frontend changed)
- [ ] TXXX [P] Check en/ro/ru translations are complete for new keys
- [ ] TXXX Run quickstart.md validation against the running API (Swagger) and frontend

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel
  - Or sequentially in priority order (P1 → P2 → P3)
- **Polish (Final Phase)**: Depends on all desired user stories being complete

### Within Each User Story

- Tests written first and failing before implementation
- Domain → Application (command/query, validator, handler) → Infrastructure (if needed) → Api endpoint → Frontend
- Story complete before moving to next priority

### Parallel Opportunities

- Tasks in different layers' files marked [P] can run in parallel
- Command/Result/Error, validator, DTOs and frontend API types are independent files
- Different user stories can be worked on in parallel once Phase 2 is done

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Test User Story 1 independently through Swagger and the UI
5. Demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 → Test independently → Demo (MVP!)
3. Add User Story 2 → Test independently → Demo
4. Each story adds value without breaking previous stories

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Work on a `feature/<snake_case_name>` branch
- Commit after each task or logical group; the pre-commit hook runs `dotnet format`
- Avoid: business logic in endpoints, throwing for expected failures, reading the clock directly, cross-layer references
