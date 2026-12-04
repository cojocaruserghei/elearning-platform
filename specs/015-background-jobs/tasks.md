---

description: "Task list for Background Jobs (Hangfire)"
---

# Tasks: Background Jobs

**Input**: Design documents from `/specs/015-background-jobs/`: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Included. Constitution Principle VI expects unit tests for new handlers and services, and SC-001 to SC-003 can only be shown with integration tests against PostgreSQL and a real Hangfire server (research R11).

**Organization**: Tasks are grouped by user story. Ownership (AGENTS.md): all tasks are **Backend** except T007 (**Platform**) and the docs part of T042 (**Platform**).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: US1 Delayed jobs · US2 Recurring jobs · US3 Queued work and recovery

## Commands

```powershell
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet format EducationPlatform.slnx --verify-no-changes
docker compose up -d   # postgres, redis, livekit
```

No EF migration is created by this feature (data-model.md).

---

## Phase 1: Setup

**Purpose**: Dependencies and test infrastructure

- [X] T001 Start local services with `docker compose up -d`, confirm the `education-platform-db` and `redis` user secrets, and confirm the baseline is green (`dotnet build EducationPlatform.slnx` and unit tests)
- [X] T002 [P] Add `Hangfire.Core`, `Hangfire.NetCore` (1.8.x) and `Hangfire.PostgreSql` (1.21.x) to src/EducationPlatform.Infrastructure/EducationPlatform.Infrastructure.csproj (not `Hangfire.AspNetCore`: constitution I, research R1), and check the build shows no Npgsql downgrade warning (research R1)
- [X] T003 [P] Add `Testcontainers.PostgreSql` and a project reference to src/EducationPlatform.Infrastructure (which brings the Hangfire packages transitively) in tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj, and delete tests/EducationPlatform.IntegrationTests/UnitTest1.cs
- [X] T004 Create a shared PostgreSQL 17 Testcontainers fixture that applies all EF migrations and gives each test a clean database in tests/EducationPlatform.IntegrationTests/PostgresFixture.cs (reusable later by 001 T060 and 002 T034); the pgvector image from compose.yaml, migrations applied once to a template database, `CreateDatabaseAsync()` copies it per test, shared through `PostgresCollection`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Contracts, options, Hangfire setup and the dispatcher that every story needs

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [X] T005 [P] Add `IJob`, `IJobHandler<TJob>`, `IRecurringJob` and `IJobScheduler` exactly as in contracts/job-scheduler.md in src/EducationPlatform.Application/Common/Jobs/ (one file per type)
- [X] T006 [P] Add `JobsOptions` and `JobsOptionsValidator` (all keys, defaults and allowed ranges from contracts/configuration.md, including `Recurring:<id>` cron overrides; reject `Dashboard:Enabled` outside Development; validated on start like `LiveKitOptions`) in src/EducationPlatform.Infrastructure/Jobs/JobsOptions.cs and JobsOptionsValidator.cs
- [X] T007 [P] (Platform) Register the `EducationPlatform.Jobs` activity source and meter (`AddSource`, `AddMeter`) in src/EducationPlatform.ServiceDefaults/Extensions.cs
- [X] T008 [P] Add `JobsTelemetry` with the `EducationPlatform.Jobs` `ActivitySource` and `Meter` (span `job.run`; counters `jobs.succeeded`, `jobs.failed`; tags `job.type`, `job.id`, `job.attempt`, `job.outcome`) per research R10 in src/EducationPlatform.Infrastructure/Jobs/JobsTelemetry.cs
- [X] T009 [P] Add architecture tests that Domain and Application don't depend on `Hangfire` and Infrastructure doesn't depend on `Hangfire.Dashboard` in tests/EducationPlatform.ArchitectureTests/ (next to the existing layer tests)
- [X] T010 Add `JobRegistry` holding the attempt limit per payload type and the recurring definitions (id, type, cron), applying `Jobs:Recurring:<id>` cron overrides, failing at startup on duplicate payload types or recurring IDs, on invalid cron expressions and on overrides for unknown IDs, in src/EducationPlatform.Infrastructure/Jobs/JobRegistry.cs
- [X] T011 Implement `JobDispatcher<TJob>.RunAsync(TJob job, PerformContext? context, CancellationToken)`: resolve `IJobHandler<TJob>` from the current scope, start `job.run` with the Hangfire job ID and retry count, call the handler, count the outcome, log failures at Error with type and job ID but no payload, and rethrow, in src/EducationPlatform.Infrastructure/Jobs/JobDispatcher.cs (depends on T005, T008)
- [X] T012 Add `AddBackgroundJobs(configuration)` in src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs: bind and validate options; `AddHangfire` with `UsePostgreSqlStorage` on `education-platform-db` (schema, `PrepareSchemaIfNecessary`, `InvisibilityTimeout`, `QueuePollInterval`), `UseRecommendedSerializerSettings` and `JobExpirationTimeout = SucceededRetention`; `AddHangfireServer` with `WorkerCount`, `SchedulePollingInterval` and `ShutdownTimeout` when `Server:Enabled`; register `JobRegistry`. Call it from src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T002, T006, T010)
- [X] T013 [P] Add the `Jobs` section with the defaults from contracts/configuration.md to src/EducationPlatform.Api/appsettings.json, and `Jobs:Dashboard:Enabled = true` to src/EducationPlatform.Api/appsettings.Development.json
- [X] T014 [P] Unit tests for `JobsOptionsValidator` (each out-of-range key, `Schema = public`, dashboard outside Development), `JobRegistry` (duplicates, invalid cron) and `JobDispatcher` (calls the handler; rethrows and counts a failure; the log has no payload) in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/JobsOptionsValidatorTests.cs, JobRegistryTests.cs and JobDispatcherTests.cs

**Checkpoint**: `dotnet build` and architecture tests pass; the API starts and Hangfire creates the `hangfire` schema; the server appears in the log.

---

## Phase 3: User Story 1 - Delayed jobs (Priority: P1) 🎯 MVP

**Goal**: A use case schedules work for later; the job is handed to Hangfire only after the save succeeds, runs once when due (also after a restart), and is retried on failure. First consumer: delete the LiveKit room 5 minutes after a classroom closes (004 FR-014).

**Independent Test**: Complete a session, restart the API within 5 minutes, and confirm the room is deleted about 5 minutes after closing (quickstart.md §2).

### Tests for User Story 1

- [X] T015 [P] [US1] Unit tests for `HangfireJobScheduler` and `PendingJobsInterceptor` with a mocked `IBackgroundJobClient.Create(Job, IState)`: nothing is handed over before the save; after a successful save `Enqueue` gives `EnqueuedState` and `Schedule` gives `ScheduledState` at `runAt`; a failed save clears the buffer; with an explicit transaction hand-over waits for commit and a rollback clears it; a hand-over error is logged and not thrown, in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/PendingJobsInterceptorTests.cs *Done as tests/EducationPlatform.UnitTests/Infrastructure/Jobs/HangfireJobSchedulerTests.cs (buffer, hand-over states, discard, error logged). The interceptor's save, failed-save, commit and rollback paths need a real DbContext, so they are covered by T019.*
- [X] T016 [P] [US1] Unit tests for `JobRetryFilter`: for `JobDispatcher<TJob>` the attempt limit comes from `JobRegistry` (default `DefaultMaxAttempts`), a failure with attempts left moves the job to `ScheduledState` with a growing delay, and the last failure leaves it `Failed`; for `RecurringJobDispatcher<T>` the first failure moves the job to `DeletedState` with no retry; and `GlobalJobFilters` holds no `AutomaticRetryAttribute` (research R5), in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/JobRetryFilterTests.cs *Done as policy tests (`GetPolicy`) plus the global-filter replacement; the resulting Hangfire state changes (retry scheduled, then Failed) are covered by T019.*
- [X] T017 [P] [US1] Unit tests for `DeleteClassroomRoomJobHandler`: it deletes room `classroom-{id:N}` and clears presence; a missing room counts as success; a LiveKit error is rethrown so the job retries, in tests/EducationPlatform.UnitTests/Application/LiveClassrooms/DeleteClassroomRoomJobHandlerTests.cs
- [X] T018 [P] [US1] Unit tests for `CompleteCourseSessionCommandHandler`: success calls `IJobScheduler.Schedule(DeleteClassroomRoomJob, now + 5 min)` before the save, using `TimeProvider`; nothing is scheduled when there is no classroom; plus each existing `Error` value (also closes part of 003 Gap 1), in tests/EducationPlatform.UnitTests/Application/CourseSessions/CompleteCourseSessionCommandHandlerTests.cs
- [X] T019 [US1] Integration tests in the T004 fixture with a real `BackgroundJobServer`: a scheduled test job runs within 30 s of its due time after the first server is disposed and a new one started (SC-001); a save that throws hands over no job and the `hangfire` schema has none (SC-003); a throwing job is retried and ends `Failed` after its limit, in tests/EducationPlatform.IntegrationTests/Jobs/DelayedJobTests.cs

### Implementation for User Story 1

- [X] T020 [US1] Implement `HangfireJobScheduler : IJobScheduler` (scoped, buffers calls) and `PendingJobsInterceptor` (`SaveChangesInterceptor` + `IDbTransactionInterceptor`) that hands buffered jobs to `IBackgroundJobClient` as `JobDispatcher<TJob>` calls after a successful save or commit and clears them on failure or rollback (plan.md Design Notes, research R3) in src/EducationPlatform.Infrastructure/Jobs/HangfireJobScheduler.cs and PendingJobsInterceptor.cs; register both and add the interceptor to the `EducationPlatformDbContext` options in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T011, T012)
- [X] T021 [US1] Implement `JobRetryFilter` as the only retry filter (per-job limits for one-off jobs; 0 retries and delete on failure for recurring jobs) and add it to `GlobalJobFilters` after removing the default `AutomaticRetryAttribute` in src/EducationPlatform.Infrastructure/Jobs/JobRetryFilter.cs and JobsServiceCollectionExtensions.cs (depends on T010, T012) *`RecurringJobDispatcher<T>` was created here because the filter recognises it; its tests and registration stay with T028/T031.*
- [X] T022 [US1] Add `AddJob<TJob, THandler>(int? maxAttempts = null)` (scoped handler, attempt limit in `JobRegistry`) in src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs
- [X] T023 [P] [US1] Add `DeleteRoomAsync(Guid classroomId, CancellationToken)` to src/EducationPlatform.Application/LiveClassrooms/Interfaces/ILiveKitRoomService.cs and implement it with `RoomServiceClient.DeleteRoom` for room `classroom-{id:N}`, treating "not found" as success, in src/EducationPlatform.Infrastructure/LiveKit/LiveKitRoomService.cs
- [X] T024 [P] [US1] Add `ClearAsync(Guid classroomId, CancellationToken)` to src/EducationPlatform.Application/LiveClassrooms/Interfaces/IClassroomPresenceStore.cs and implement it by deleting the classroom's presence keys in src/EducationPlatform.Infrastructure/LiveClassrooms/RedisClassroomPresenceStore.cs
- [X] T025 [US1] Add the `DeleteClassroomRoomJob(Guid ClassroomId) : IJob` payload and `DeleteClassroomRoomJobHandler` (data-model.md `DeleteClassroomRoomJob.ClassroomId`: a Guid, the only field; calls T023 and T024; idempotent) in src/EducationPlatform.Application/LiveClassrooms/Jobs/DeleteClassroomRoom/, and register it with `AddJob<DeleteClassroomRoomJob, DeleteClassroomRoomJobHandler>(maxAttempts: 5)` in src/EducationPlatform.Infrastructure/DependencyInjection.cs (depends on T022, T023, T024)
- [X] T026 [US1] Inject `IJobScheduler` into src/EducationPlatform.Application/CourseSessions/UseCases/Commands/CompleteCourseSession/CompleteCourseSessionCommandHandler.cs and call `Schedule(new DeleteClassroomRoomJob(classroom.Id), now + 5 minutes)` when a classroom is closed, before the existing `SaveChangesAsync` (004 FR-014; depends on T020, T025)

**Checkpoint**: Delayed jobs work end to end; quickstart.md §2 and §4 pass. 004 T037 is done.

---

## Phase 4: User Story 2 - Recurring jobs (Priority: P1)

**Goal**: Jobs run on UTC cron schedules, once per occurrence across all instances, never overlapping, and once after downtime.

**Independent Test**: Run two API instances and confirm one `jobs.cleanup-failed` run per occurrence (quickstart.md §3).

### Tests for User Story 2

- [X] T027 [P] [US2] Unit tests for `RecurringJobRegistrar` with a mocked `IRecurringJobManager` and a fake storage connection: `AddOrUpdate` is called for each registered job with its cron, `TimeZoneInfo.Utc` and `MisfireHandlingMode.Relaxed`; stored IDs that are no longer registered are removed, in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/RecurringJobRegistrarTests.cs
- [X] T028 [P] [US2] Unit tests for `RecurringJobDispatcher<T>`: it calls `IRecurringJob.RunAsync`, traces and logs a failure; and reflection checks that `RunAsync` carries `[DisableConcurrentExecution]` and no `[AutomaticRetry]` (retries come from `JobRetryFilter` only), in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/RecurringJobDispatcherTests.cs
- [X] T029 [P] [US2] Unit tests for `CleanupFailedJobs`: deletes Failed jobs older than `FailedRetention` through the monitoring API in pages, and keeps newer ones (FR-008), in tests/EducationPlatform.UnitTests/Infrastructure/Jobs/CleanupFailedJobsTests.cs
- [X] T030 [US2] Integration tests with two `BackgroundJobServer`s on one database: a recurring job with cron `* * * * *` runs once per minute, not twice (SC-002); a slow recurring job doesn't overlap its next occurrence; a job missed while no server ran runs once at start, in tests/EducationPlatform.IntegrationTests/Jobs/RecurringJobTests.cs *(The tests use a yearly cron and rewrite the job's stored `LastExecution`/`NextExecution` so an occurrence is already due, instead of waiting for minute boundaries; non-overlap is checked by triggering a 3 s job twice across two servers, and a fourth test shows two different recurring jobs do run at the same time: the lock is per job type.)*

### Implementation for User Story 2

- [X] T031 [US2] Implement `RecurringJobDispatcher<T>` with `[DisableConcurrentExecution(timeoutInSeconds: 60)]` and no retry attribute (`JobRetryFilter` handles recurring jobs, research R5) in src/EducationPlatform.Infrastructure/Jobs/RecurringJobDispatcher.cs *(Class already created in Phase 3 for T021; this task is its registration and checks.)*
- [X] T032 [US2] Add `AddRecurringJob<T>(string id, string cron)` (scoped `T`, definition in `JobRegistry`) in src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs
- [X] T033 [US2] Implement `RecurringJobRegistrar : IHostedService` (research R6) in src/EducationPlatform.Infrastructure/Jobs/RecurringJobRegistrar.cs and register it in `AddBackgroundJobs` (depends on T031, T032)
- [X] T034 [US2] Implement `CleanupFailedJobs : IRecurringJob` (research R8) in src/EducationPlatform.Infrastructure/Jobs/CleanupFailedJobs.cs, and register it in `AddBackgroundJobs` as `jobs.cleanup-failed` with cron `0 3 * * *`

**Checkpoint**: Recurring jobs run once per occurrence with two instances; quickstart.md §3 passes.

---

## Phase 5: User Story 3 - Queued work and recovery (Priority: P1)

**Goal**: A job fetched by a dead instance runs again on another; normal shutdown requeues unfinished jobs; features have a documented outbox-and-sweep pattern.

**Independent Test**: Stop a server mid-job and confirm another server finishes it (integration test T035).

**Not tested here**: US3-1 (claiming an outbox row so two workers never process it at once) needs a feature's outbox table. T037 documents the claim, and 009, 012 and 014 verify it with a race test (plan.md, Follow-ups).

### Tests for User Story 3

- [X] T035 [US3] Integration tests with `InvisibilityTimeout` of a few seconds: a job whose server is stopped without cleanup while running is run again by a second server after the timeout; a job running at normal shutdown gets a cancelled token and is run again later; a handler that observes the token stops within `ShutdownTimeout`, in tests/EducationPlatform.IntegrationTests/Jobs/RecoveryTests.cs *(The shutdown and `ShutdownTimeout` cases are one test. Hangfire leaves a requeued job in Processing until a worker takes it, so the test proves the requeue by the job running again before the invisibility timeout. The validator's 1-minute minimum is removed in this test host only.)*

### Implementation for User Story 3

- [X] T036 [US3] Make sure `JobDispatcher` and `RecurringJobDispatcher` pass Hangfire's cancellation token to handlers and treat `OperationCanceledException` at shutdown as "requeue", not as a failure, in src/EducationPlatform.Infrastructure/Jobs/JobDispatcher.cs and RecurringJobDispatcher.cs *(Already true since Phase 2; this phase added the recurring dispatcher's cancellation unit test.)*
- [X] T037 [US3] Document the outbox-and-sweep pattern for features (own table with `Status`, write in the business transaction, `Enqueue` an immediate job, one-minute sweep, claim a row with a conditional update before working on it), as 009 `OutgoingEmails` and 012/014 scans will use it, in specs/015-background-jobs/contracts/job-scheduler.md

**Checkpoint**: All three stories work; integration tests prove SC-001 to SC-003.

---

## Phase 6: Polish & Quality Gates

**Purpose**: Dashboard, docs and every gate in the constitution

- [X] T038 Add `Hangfire.AspNetCore` (1.8.x) to src/EducationPlatform.Api/EducationPlatform.Api.csproj and map the dashboard in src/EducationPlatform.Api/Program.cs only when `Jobs:Dashboard:Enabled`, at `Jobs:Dashboard:Path`, with `LocalRequestsOnlyAuthorizationFilter` (FR-010, research R9) *(In src/EducationPlatform.Api/Extensions/JobsDashboardExtensions.cs, called from Program.cs; the storage connection string is hidden on the dashboard.)*
- [X] T039 [P] Check the `job.run` spans and counters in the Aspire dashboard (quickstart.md §6) *(Seen under the AppHost: a `job.run` span from `EducationPlatform.Jobs` with `job.type` and `job.outcome`, and `jobs.succeeded` by `job.type`. Recurring runs carry no `job.id` or `job.attempt`; `jobs.failed` appears once a job fails.)*
- [X] T040 `dotnet format EducationPlatform.slnx --verify-no-changes`
- [X] T041 `dotnet build EducationPlatform.slnx`, unit tests, integration tests and architecture tests
- [X] T042 [P] Update specs/004-live-classrooms/tasks.md to mark T037 done and point it to this feature, and add the `Jobs` settings and the dashboard URL to docs/ (Platform) *(docs/background-jobs.md)*
- [X] T043 Run quickstart.md §2–§4 against two running API instances, and confirm an EF migration generated afterwards would be empty *(Passed 2026-12-04 with two instances: §2 the room deletion ran 5 min after completion across a restart of both instances, and room and presence were gone; §3 one cleanup run per minute; §4 with LiveKit stopped the job ran 5 times with growing delays, ended Failed with 5 Error logs and no payload in them, and succeeded after Requeue. Read from the `hangfire` tables. The `Check` migration was empty and was removed.)*

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies. T004 needs T003.
- **Foundational (Phase 2)**: needs Setup. Blocks all stories. T011 needs T005 and T008; T012 needs T002, T006 and T010.
- **US1 (Phase 3)**: needs Foundational. MVP.
- **US2 (Phase 4)**: needs Foundational only; can run in parallel with US1 except that T021/T022 and T032/T033 all edit `JobsServiceCollectionExtensions.cs`: do them one after the other.
- **US3 (Phase 5)**: needs US1 (T020) and US2 (T031), because it tests and changes both dispatchers.
- **Polish (Phase 6)**: after the stories it checks.

### Within Each User Story

- Tests first; they fail before the implementation.
- US1: T020, T021 → T022 → T023, T024 [P] → T025 → T026.
- US2: T031, T032 → T033 → T034.

### Parallel Opportunities

- Setup: T002, T003 together.
- Foundational: T005, T006, T007, T008, T009, T013 together; then T010 → T011 → T012; T014 after T006, T010 and T011.
- US1 tests: T015–T018 together. US1 implementation: T023, T024 together.
- US2 tests: T027, T028, T029 together.

### Parallel Example: User Story 1

```text
Tests together:   T015 PendingJobsInterceptorTests · T016 JobRetryFilterTests
                  T017 DeleteClassroomRoomJobHandlerTests · T018 CompleteCourseSessionCommandHandlerTests
Code together:    T023 DeleteRoomAsync · T024 ClearAsync
Then in order:    T020 scheduler + interceptor → T021 retry filter → T022 AddJob → T025 handler → T026 complete handler
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 and Phase 2.
2. Phase 3 (US1): delayed jobs and the 004 room deletion.
3. **Stop and validate** with quickstart.md §2 and §4.

### Incremental Delivery

1. US1 → room deletion works; 004 T037 done.
2. US2 → recurring jobs; unblocks 009, 011, 012, 014 sweeps and digests.
3. US3 → recovery proven; outbox pattern documented for 009, 012, 014.
4. Polish → dashboard (Development), docs, all gates.

### Notes

- Job payloads hold IDs only (data-model.md); review every new `IJob` for personal data.
- Don't rename or move an `IJob` type or a dispatcher while jobs of it are stored (spec Edge Cases).
- Commit after each task or logical group.
