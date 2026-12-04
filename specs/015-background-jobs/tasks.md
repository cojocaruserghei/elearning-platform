---

description: "Task list for Background Jobs"
---

# Tasks: Background Jobs

**Input**: Design documents from `/specs/015-background-jobs/`: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Included. Constitution Principle VI expects unit tests for new handlers and services, and SC-001 and SC-002 can only be shown with integration tests against PostgreSQL (research R9).

**Organization**: Tasks are grouped by user story. Ownership (AGENTS.md): all tasks are **Backend** except T008 (**Platform**).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: US1 Delayed jobs · US2 Recurring jobs · US3 Queued work (leases and recovery)

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet ef migrations add AddScheduledJobs --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations
docker compose up -d   # postgres, redis, livekit
```

---

## Phase 1: Setup

**Purpose**: Dependencies and test infrastructure

- [ ] T001 Start local services with `docker compose up -d`, confirm the `education-platform-db` and `redis` user secrets, and confirm the baseline is green (`dotnet build EducationPlatform.slnx` and unit tests)
- [ ] T002 [P] Add the `Cronos` package (research R4) to src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj
- [ ] T003 [P] Add `Microsoft.Extensions.TimeProvider.Testing` to tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
- [ ] T004 [P] Add `Testcontainers.PostgreSql`, `Microsoft.Extensions.TimeProvider.Testing` and a project reference to src/EducationPlatform.Infrastructure in tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj, and delete tests/EducationPlatform.IntegrationTests/UnitTest1.cs
- [ ] T005 Create a shared PostgreSQL 17 Testcontainers fixture that applies all EF migrations and gives each test a clean database in tests/EducationPlatform.IntegrationTests/PostgresFixture.cs (reusable later by 001 T042 and 002 T034)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Contracts, storage and options that every story needs

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [ ] T006 [P] Add `IJobPayload`, `IJobHandler<TPayload>`, `IJobScheduler`, `IRecurringJob` and `JobContext` exactly as in contracts/job-scheduler.md in src/EducationPlatform.Application/Common/Jobs/ (one file per type)
- [ ] T007 [P] Add `JobsOptions` and `JobsOptionsValidator` (all keys, defaults and allowed ranges from contracts/configuration.md; validated on start like `LiveKitOptions`) in src/EducationPlatform.Infrastructure/Jobs/JobsOptions.cs and JobsOptionsValidator.cs
- [ ] T008 [P] (Platform) Register the `EducationPlatform.Jobs` activity source and meter (`AddSource`, `AddMeter`) in src/EducationPlatform.ServiceDefaults/Extensions.cs
- [ ] T009 [P] Add `JobsTelemetry` with the `EducationPlatform.Jobs` `ActivitySource` and `Meter` (counters for succeeded, failed and retried runs; tags `job.type`, `job.attempt`, outcome) per research R8 in src/EducationPlatform.Infrastructure/Jobs/JobsTelemetry.cs
- [ ] T010 [P] Add the `ScheduledJob` persistence record and `ScheduledJobStatus` enum (data-model.md `ScheduledJob.Id`, `.Type`, `.PayloadJson`, `.RunAt`, `.Status`, `.Attempts`, `.MaxAttempts`, `.ClaimedBy`, `.ClaimedUntil`, `.DedupKey`, `.LastError`, `.CreatedAt`, `.CompletedAt`) in src/EducationPlatform.Infrastructure/Persistence/Jobs/ScheduledJob.cs and ScheduledJobStatus.cs
- [ ] T011 Add `ScheduledJobConfiguration` with the column types, lengths and the three filtered indexes from data-model.md (`ScheduledJob.Type`, `.PayloadJson` as `jsonb`, `.ClaimedBy`, `.DedupKey`, `.LastError`, Indexes section) in src/EducationPlatform.Infrastructure/Persistence/Configurations/ScheduledJobConfiguration.cs, and add `DbSet<ScheduledJob>` to src/EducationPlatform.Infrastructure/Persistence/EducationPlatformDbContext.cs (depends on T010)
- [ ] T012 Create the migration `AddScheduledJobs` with `dotnet ef migrations add AddScheduledJobs --project src/EducationPlatform.Infrastructure --output-dir Persistence/Migrations` and check that the generated indexes match data-model.md (depends on T011)
- [ ] T013 Add `JobRegistry` mapping each stable name to its payload type, handler type and `MaxAttempts` (data-model.md `ScheduledJob.Type`, `ScheduledJob.MaxAttempts` range 1–20), failing at startup on duplicate names, in src/EducationPlatform.Infrastructure/Jobs/JobRegistry.cs
- [ ] T014 [P] Unit tests for `JobsOptionsValidator` (each out-of-range key, base delay above max delay) and `JobRegistry` (duplicate name, unknown type lookup, `MaxAttempts` outside 1–20) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/JobsOptionsValidatorTests.cs and JobRegistryTests.cs

**Checkpoint**: `dotnet build` and architecture tests pass; the migration applies in the T005 fixture.

---

## Phase 3: User Story 1 - Delayed jobs (Priority: P1) 🎯 MVP

**Goal**: A use case schedules work for later in its own transaction; exactly one instance runs it when due, also after a restart, with retries on failure. First consumer: delete the LiveKit room 5 minutes after a classroom closes (004 FR-014).

**Independent Test**: Complete a session, restart the API within 5 minutes, and confirm the room is deleted about 5 minutes after closing (quickstart.md §2).

### Tests for User Story 1

- [ ] T015 [P] [US1] Unit tests for `EfJobScheduler`: the row is only added to the context (not saved), `RunAt` and `CreatedAt` come from `TimeProvider`, an existing `DedupKey` returns `false`, an unregistered payload throws, and a payload over 16 KB throws (data-model.md `ScheduledJob.DedupKey`, `.PayloadJson`) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/EfJobSchedulerTests.cs
- [ ] T016 [P] [US1] Unit tests for `RetryPolicy`: delays grow as `2^attempt × base` up to the cap with at most 10% jitter, and the last attempt returns "fail" (research R5) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/RetryPolicyTests.cs
- [ ] T017 [P] [US1] Unit tests for `JobWorker` outcomes with a fake `IJobStore` and `FakeTimeProvider`: success marks `Succeeded`, a throw reschedules with the policy delay, the last attempt marks `Failed` and logs the type and ID without the payload, and an unknown type fails the job (data-model.md `ScheduledJob.Status`, `.Attempts`, `.LastError`) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/JobWorkerTests.cs
- [ ] T018 [P] [US1] Unit tests for `DeleteClassroomRoomJobHandler`: it deletes room `classroom-{id:N}` and clears presence; a missing room counts as success; a LiveKit error is rethrown so the job retries, in tests/EducationPlatform.UnitTests/Application/LiveClassrooms/DeleteClassroomRoomJobHandlerTests.cs
- [ ] T019 [P] [US1] Unit tests for `CompleteCourseSessionCommandHandler`: success schedules `DeleteClassroomRoomJob` at `closedAt + 5 min` with key `classroom.delete-room:{classroomId}` before the save; nothing is scheduled when there is no classroom; plus each existing `Error` value (also closes part of 003 Gap 1) in tests/EducationPlatform.UnitTests/Application/CourseSessions/CompleteCourseSessionCommandHandlerTests.cs
- [ ] T020 [US1] Integration tests in the T005 fixture: a job saved with a business change is claimable; a rolled-back save leaves no job (FR-002); a claimed job is not claimed again before its lease ends; a job due in the past runs at the next poll, in tests/EducationPlatform.IntegrationTests/Jobs/JobStoreTests.cs

### Implementation for User Story 1

- [ ] T021 [P] [US1] Implement `EfJobScheduler : IJobScheduler`, adding a `ScheduledJob` (UUIDv7 `Id`, `Status = Pending`, `MaxAttempts` from the registry) to the scoped `EducationPlatformDbContext` without saving, and checking `DedupKey` against the database and tracked entries (data-model.md `ScheduledJob.Id`, `.DedupKey`, `.PayloadJson`; contracts/job-scheduler.md) in src/EducationPlatform.Infrastructure/Jobs/EfJobScheduler.cs
- [ ] T022 [P] [US1] Implement `RetryPolicy` (research R5; options `RetryBaseDelay`, `RetryMaxDelay`) in src/EducationPlatform.Infrastructure/Jobs/RetryPolicy.cs
- [ ] T023 [US1] Implement `IJobStore` and `JobStore` with raw SQL on the context's connection: `ClaimDueAsync(now, batch, workerId, lease)` using `FOR UPDATE SKIP LOCKED` (plan.md Design Notes), `MarkSucceededAsync`, `RescheduleAsync(nextRunAt, error)` and `MarkFailedAsync(error)`, with `LastError` truncated to 2000 characters (data-model.md `ScheduledJob.Status`, `.Attempts`, `.ClaimedBy`, `.ClaimedUntil`, `.LastError`, `.CompletedAt`, State transitions) in src/EducationPlatform.Infrastructure/Jobs/JobStore.cs
- [ ] T024 [US1] Implement `JobWorker : BackgroundService`: poll every `PollingInterval` while `Enabled`, claim up to `BatchSize`, run each job in a new DI scope with up to `MaxConcurrency` at once, deserialize the payload through `JobRegistry`, call the handler, save the handler's unit of work, then record the outcome through `JobStore` and `RetryPolicy`, with a `job.run` span and counters from `JobsTelemetry` (depends on T013, T022, T023) in src/EducationPlatform.Infrastructure/Jobs/JobWorker.cs
- [ ] T025 [US1] Add `AddBackgroundJobs(configuration)` and `AddJob<TPayload, THandler>(name, maxAttempts)` (options binding and validation, registry, `IJobScheduler`, `IJobStore`, `JobWorker` as a hosted service) in src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs, and call it from src/EducationPlatform.Infrastructure/DependencyInjection.cs
- [ ] T026 [P] [US1] Add the `Jobs` section with the defaults from contracts/configuration.md to src/EducationPlatform.Api/appsettings.json
- [ ] T027 [P] [US1] Add `DeleteRoomAsync(Guid classroomId, CancellationToken)` to src/EducationPlatform.Application/LiveClassrooms/Interfaces/ILiveKitRoomService.cs and implement it with `RoomServiceClient.DeleteRoom` for room `classroom-{id:N}`, treating "not found" as success, in src/EducationPlatform.Infrastructure/LiveKit/LiveKitRoomService.cs
- [ ] T028 [P] [US1] Add `ClearAsync(Guid classroomId, CancellationToken)` to src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomPresenceStore.cs and implement it by deleting the classroom's presence keys in src/EducationPlatform.Infrastructure/LiveClassrooms/RedisClassroomPresenceStore.cs
- [ ] T029 [US1] Add the `DeleteClassroomRoomJob(Guid ClassroomId)` payload and `DeleteClassroomRoomJobHandler` (calls T027 and T028; idempotent) in src/EducationPlatform.Application/LiveClassrooms/Jobs/DeleteClassroomRoom/, and register it as `classroom.delete-room` with `maxAttempts: 5` in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T025, T027, T028)
- [ ] T030 [US1] Inject `IJobScheduler` into src/EducationPlatform.Application/CourseSessions/UseCases/Commands/CompleteCourseSession/CompleteCourseSessionCommandHandler.cs and schedule `DeleteClassroomRoomJob` at `closedAt + 5 minutes` with key `classroom.delete-room:{classroomId}` before the existing `SaveChangesAsync` (004 FR-014; depends on T029)

**Checkpoint**: Delayed jobs work end to end; quickstart.md §2 and §4 pass. 004 T037 is done.

---

## Phase 4: User Story 2 - Recurring jobs (Priority: P1)

**Goal**: Jobs run on UTC cron schedules, once per occurrence across all instances, with catch-up after downtime.

**Independent Test**: Run two API instances and confirm one `jobs.cleanup` row per occurrence (quickstart.md §3).

### Tests for User Story 2

- [ ] T031 [P] [US2] Unit tests for occurrence calculation in `RecurringJobPlanner` with `FakeTimeProvider`: occurrences between the last check and now, occurrences older than the catch-up window skipped and logged, cases just inside and just outside the window, and the dedup key format `recurring:{name}:{occurrenceUtc:O}` (data-model.md `RecurringJobRegistration.Cron`, `.CatchUpWindow`; `ScheduledJob.DedupKey`) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/RecurringJobPlannerTests.cs
- [ ] T032 [P] [US2] Unit tests for `CleanupFinishedJobs`: deletes `Succeeded` older than `SucceededRetention` and `Failed` older than `FailedRetention` by `CompletedAt`, in batches (data-model.md `ScheduledJob.Status`, `.CompletedAt`), in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/CleanupFinishedJobsTests.cs
- [ ] T033 [US2] Integration test: two planners insert the same occurrence and only one row exists (`ON CONFLICT DO NOTHING` on `IX_ScheduledJobs_DedupKey`), and a recurring row runs once, in tests/EducationPlatform.IntegrationTests/Jobs/RecurringJobTests.cs

### Implementation for User Story 2

- [ ] T034 [US2] Add `AddRecurringJob<TJob>(name, cron, catchUpWindow?, maxAttempts = 3)` that parses the cron with Cronos (seconds format, UTC) and fails startup on invalid expressions or duplicate names (data-model.md `RecurringJobRegistration.Name`, `.Cron`, `.CatchUpWindow`, `.MaxAttempts`) in src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs and src/EducationPlatform.Infrastructure/Jobs/JobRegistry.cs
- [ ] T035 [US2] Add `JobStore.InsertOccurrencesAsync` using `INSERT … ON CONFLICT ("DedupKey") DO NOTHING` in src/EducationPlatform.Infrastructure/Jobs/JobStore.cs
- [ ] T036 [US2] Implement `RecurringJobPlanner : BackgroundService` running every `PlannerInterval` while `Enabled`, computing occurrences per research R3 and inserting them through T035 (depends on T034, T035) in src/EducationPlatform.Infrastructure/Jobs/RecurringJobPlanner.cs
- [ ] T037 [US2] Let `JobWorker` run recurring rows by calling `IRecurringJob.RunAsync(occurrence)`, with the occurrence read from the row's `RunAt`, in src/EducationPlatform.Infrastructure/Jobs/JobWorker.cs
- [ ] T038 [US2] Implement `CleanupFinishedJobs : IRecurringJob` deleting in batches of 1,000 (FR-008) in src/EducationPlatform.Infrastructure/Jobs/CleanupFinishedJobs.cs, and register it as `jobs.cleanup` with cron `0 30 3 * * *` in src/EducationPlatform.Infrastructure/DependencyInjection.cs

**Checkpoint**: Recurring jobs run once per occurrence with two instances; quickstart.md §3 passes.

---

## Phase 5: User Story 3 - Queued work: leases and recovery (Priority: P1)

**Goal**: Batches are claimed with a lease; a dead worker's jobs are picked up by another; long jobs keep their lease; shutdown is clean.

**Independent Test**: Kill a worker mid-run and confirm another worker finishes the job after the lease expires (integration test T040).

### Tests for User Story 3

- [ ] T039 [P] [US3] Unit tests for lease renewal in `JobWorker` with `FakeTimeProvider`: renewal every `LeaseDuration / 3`, cancellation of the handler when renewal finds the lease taken, and a 20-second shutdown grace period, in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/JobWorkerLeaseTests.cs
- [ ] T040 [US3] Integration tests: two workers claiming concurrently get disjoint batches (`SKIP LOCKED`); a `Running` row past `ClaimedUntil` is reclaimed and its `Attempts` increases; renewal fails when `ClaimedBy` changed (data-model.md `ScheduledJob.ClaimedBy`, `.ClaimedUntil`, `.Attempts`) in tests/EducationPlatform.IntegrationTests/Jobs/JobLeaseTests.cs

### Implementation for User Story 3

- [ ] T041 [US3] Add `JobStore.RenewLeaseAsync(jobId, workerId, until)` that updates only when `ClaimedBy` still matches and returns whether it succeeded (data-model.md `ScheduledJob.ClaimedBy`, `.ClaimedUntil`) in src/EducationPlatform.Infrastructure/Jobs/JobStore.cs
- [ ] T042 [US3] Add lease renewal and lost-lease cancellation to each running job, a unique worker ID (`{machine}:{processId}:{guid}`), and graceful shutdown (stop claiming, cancel handlers after 20 s) in src/EducationPlatform.Infrastructure/Jobs/JobWorker.cs (depends on T041)
- [ ] T043 [US3] Document the pattern for feature-owned queues (a recurring job every N seconds that claims its own rows with a lease, as 009 `OutgoingEmails` and 012 scans will do) in specs/015-background-jobs/contracts/job-scheduler.md

**Checkpoint**: All three stories work; integration tests prove SC-002.

---

## Phase 6: Polish & Quality Gates

**Purpose**: Make sure the feature passes every gate in the constitution

- [ ] T044 [P] Add a "due but unclaimed" gauge to `JobsTelemetry` and check the spans and counters in the Aspire dashboard (quickstart.md §5) in src/EducationPlatform.Infrastructure/Jobs/JobsTelemetry.cs
- [ ] T045 [P] Update specs/004-live-classrooms/tasks.md to mark T037 done and point it to this feature, and add the `Jobs` settings to docs/ (Platform)
- [ ] T046 `dotnet format EducationPlatform.slnx --verify-no-changes`
- [ ] T047 `dotnet build EducationPlatform.slnx` and unit tests
- [ ] T048 Integration tests: `dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj`
- [ ] T049 Architecture tests: `dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj`
- [ ] T050 Run quickstart.md §2–§4 against two running API instances

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies. T005 needs T004.
- **Foundational (Phase 2)**: needs Setup. Blocks all stories. T011 → T012; T013 needs T010.
- **US1 (Phase 3)**: needs Phase 2. It delivers the worker, so it is the MVP.
- **US2 (Phase 4)**: needs US1's `JobWorker` (T024) and `JobStore` (T023).
- **US3 (Phase 5)**: needs US1's `JobWorker` and `JobStore`. Can run in parallel with US2, except that T037 and T042 both edit `JobWorker.cs`: do them one after the other.
- **Polish (Phase 6)**: after the stories you ship.

### Within Each User Story

- Tests first, failing before implementation.
- US1: T021, T022 [P] → T023 → T024 → T025 → T027, T028 [P] → T029 → T030.

### Parallel Opportunities

- Setup: T002, T003, T004 together.
- Foundational: T006, T007, T008, T009, T010 together; then T011 → T012; T014 after T007 and T013.
- US1 tests: T015–T019 together. US1 implementation: T021, T022, T026, T027, T028 together.
- US2 tests T031, T032 together; US3 test T039 alongside them.

### Parallel Example: User Story 1

```text
Tests together:   T015 EfJobSchedulerTests · T016 RetryPolicyTests · T017 JobWorkerTests
                  T018 DeleteClassroomRoomJobHandlerTests · T019 CompleteCourseSessionCommandHandlerTests
Code together:    T021 EfJobScheduler · T022 RetryPolicy · T026 appsettings · T027 DeleteRoomAsync · T028 ClearAsync
Then in order:    T023 JobStore → T024 JobWorker → T025 registration → T029 handler → T030 complete handler
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 Setup and Phase 2 Foundational.
2. Phase 3 (US1): delayed jobs plus room deletion after a class.
3. **Stop and validate**: quickstart.md §2 (restart) and §4 (retries).
4. Other features can now schedule delayed jobs.

### Incremental Delivery

1. US1 → delayed jobs (unblocks 004, 008 expiry).
2. US2 → recurring jobs (unblocks the 011 digest and all cleanup jobs).
3. US3 → leases and recovery (needed before running more than one instance in production, and before 009 and 012 build their queues).

---

## Notes

- [P] tasks = different files, no dependencies.
- Specs stay on `develop`; implementation work goes on a `feature/background_jobs` branch.
- Never read the clock directly: use `TimeProvider` everywhere, including the SQL `now` parameter (research R7).
- Job payloads carry IDs only, never emails or tokens (research R6).
