# Implementation Plan: Background Jobs

**Branch**: `015-background-jobs` (not created; specs are kept on `develop`) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/015-background-jobs/spec.md`

## Summary

Add one shared, durable job mechanism for delayed, recurring and retried work, built on **Hangfire**
with `Hangfire.PostgreSql` storage in a `hangfire` schema of the existing database. A Hangfire server
runs in every API instance. Application code uses small interfaces (`IJobScheduler`, `IJobHandler<T>`,
`IRecurringJob`); Infrastructure maps them to Hangfire through generic dispatchers that add tracing,
logging and per-job retry limits. Jobs are handed to Hangfire after the business change commits (an EF
interceptor); must-not-lose work uses a feature outbox plus a sweep. The first consumer is 004
FR-014: delete the LiveKit room 5 minutes after a classroom closes. Decisions are in
[research.md](./research.md).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`)

**Primary Dependencies**: **Hangfire.Core**, **Hangfire.NetCore** (NEW, 1.8.x, Infrastructure), **Hangfire.PostgreSql** (NEW, 1.21.x, Infrastructure, research R1), **Hangfire.AspNetCore** (NEW, 1.8.x, Api only, dashboard), EF Core 11 + Npgsql (existing), **Testcontainers.PostgreSql** (NEW, integration tests only), LiveKit SDK (existing, for the first consumer)

**Storage**: PostgreSQL 17; Hangfire's tables in schema `hangfire`, created by Hangfire ([data-model.md](./data-model.md)); Redis only for the 004 presence clean-up done by the first consumer

**Testing**: xUnit + Moq for unit tests (mock `IBackgroundJobClient`); Testcontainers PostgreSQL with a real `BackgroundJobServer` for restart, two servers, failed save and crash recovery; architecture tests extended so Application and Domain can't reference `Hangfire`

**Target Platform**: the existing API process (Kestrel, orchestrated by Aspire AppHost); every instance runs a Hangfire server unless `Jobs:Server:Enabled = false`

**Project Type**: Web application (Clean Architecture backend). No frontend changes.

**Layers touched**: Application (interfaces in `Common/Jobs`, payload and handler for the first consumer, a change to `CompleteCourseSessionCommandHandler`), Infrastructure (Hangfire setup, scheduler, interceptor, dispatchers, retry filter, registrar, cleanup, LiveKit and presence additions), Api (`Program.cs` dashboard mapping, `appsettings*.json`). Domain: none.

**Schema change**: No EF migration. Hangfire manages the `hangfire` schema itself (research R2).

**Performance Goals**: a due delayed job starts within 30 s, including after restart (SC-001); polling every 5 s gives about 10 s

**Constraints**: no double run per recurring occurrence across instances (SC-002); no hand-over when the save fails (SC-003); clock only through `TimeProvider`; job payloads hold IDs only

**Scale/Scope**: up to a few thousand jobs per hour (digest at 07:00 UTC, emails, scans); 1–4 API instances

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Pre-research and post-design results are the same.

- [x] **I. Layers**: interfaces in Application (`Common/Jobs`) with no Hangfire types; Hangfire only in Infrastructure and Api (dashboard). Infrastructure uses `Hangfire.NetCore`, which has no ASP.NET dependency; the ASP.NET-specific `Hangfire.AspNetCore` is referenced by Api only. An architecture test keeps `Hangfire` out of Domain and Application, and `Hangfire.Dashboard` out of Infrastructure.
- [x] **II. Domain**: no Domain change.
- [x] **III. Use cases**: no new use case folders. `CompleteCourseSessionCommandHandler` gains an `IJobScheduler.Schedule` call before its existing save; handlers keep `TimeProvider` and `ICurrentUser`. Job handlers are not MediatR use cases (no caller to return a `Result` to) and throw to request a retry (Complexity Tracking).
- [x] **IV. Endpoints**: no endpoints. The dashboard is middleware, Development only (FR-010).
- [x] **V. Persistence**: no EF entity. The `hangfire` schema is created and upgraded by Hangfire, not by an EF migration; this exception to "every schema change ships as an EF migration" is justified in Complexity Tracking. No change to EF-owned tables. The post-commit interceptor is registered with the existing `DbContext` options.
- [x] **VI. Tests**: unit tests for the scheduler and interceptor, dispatchers, retry filter, registrar, cleanup, the first consumer's handler and the changed complete handler; integration tests for Hangfire behavior on PostgreSQL.
- [x] **VII. Frontend**: not touched.
- [x] **VIII. Realtime**: LiveKit room deletion added in `Infrastructure/LiveKit/LiveKitRoomService.cs`; presence clear added to the Redis presence store. `ClassroomHub` unchanged.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, integration and architecture tests.

**Cross-agent work (AGENTS.md)**: registering the `EducationPlatform.Jobs` activity source and meter in `src/EducationPlatform.ServiceDefaults/Extensions.cs` belongs to the **Platform** agent. Everything else is **Backend**.

## Project Structure

### Documentation (this feature)

```text
specs/015-background-jobs/
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R12
├── data-model.md        # Phase 1: Hangfire schema, states, payload rules, retention
├── quickstart.md        # Phase 1: validation guide
├── contracts/
│   ├── job-scheduler.md # Application interfaces and registration
│   └── configuration.md # Jobs options
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   ├── Common/Jobs/                                             # NEW
│   │   ├── IJob.cs
│   │   ├── IJobHandler.cs
│   │   ├── IRecurringJob.cs
│   │   └── IJobScheduler.cs
│   ├── LiveClassrooms/
│   │   ├── Interfaces/ILiveKitRoomService.cs                    # MODIFIED: DeleteRoomAsync
│   │   ├── Interfaces/IClassroomPresenceStore.cs                # MODIFIED: ClearAsync
│   │   └── Jobs/DeleteClassroomRoom/                            # NEW (first consumer, 004 FR-014)
│   │       ├── DeleteClassroomRoomJob.cs
│   │       └── DeleteClassroomRoomJobHandler.cs
│   └── CourseSessions/UseCases/Commands/CompleteCourseSession/
│       └── CompleteCourseSessionCommandHandler.cs               # MODIFIED: schedule room deletion
├── EducationPlatform.Infrastructure/
│   ├── Jobs/                                                    # NEW
│   │   ├── JobsOptions.cs, JobsOptionsValidator.cs
│   │   ├── JobsServiceCollectionExtensions.cs                   # AddBackgroundJobs, AddJob, AddRecurringJob
│   │   ├── JobRegistry.cs                                       # attempt limits, recurring definitions
│   │   ├── HangfireJobScheduler.cs                              # IJobScheduler, buffers calls
│   │   ├── PendingJobsInterceptor.cs                            # hand-over after save or commit
│   │   ├── JobDispatcher.cs                                     # JobDispatcher<TJob>
│   │   ├── RecurringJobDispatcher.cs                            # RecurringJobDispatcher<T>
│   │   ├── JobRetryFilter.cs
│   │   ├── RecurringJobRegistrar.cs                             # hosted service
│   │   ├── CleanupFailedJobs.cs                                 # recurring jobs.cleanup-failed
│   │   └── JobsTelemetry.cs                                     # ActivitySource + Meter
│   ├── EducationPlatform.Infrastructure.csproj                  # MODIFIED: Hangfire packages
│   ├── LiveKit/LiveKitRoomService.cs                            # MODIFIED: DeleteRoomAsync
│   ├── LiveClassrooms/RedisClassroomPresenceStore.cs            # MODIFIED: ClearAsync
│   └── DependencyInjection.cs                                   # MODIFIED: AddBackgroundJobs, interceptor, registrations
├── EducationPlatform.Api/
│   ├── EducationPlatform.Api.csproj                             # MODIFIED: Hangfire.AspNetCore (dashboard)
│   ├── Program.cs                                               # MODIFIED: dashboard when enabled
│   ├── appsettings.json                                         # MODIFIED: Jobs section
│   └── appsettings.Development.json                             # MODIFIED: dashboard on
└── EducationPlatform.ServiceDefaults/Extensions.cs              # MODIFIED (Platform): AddSource/AddMeter

tests/
├── EducationPlatform.UnitTests/
│   ├── Infrastructure/Jobs/                                     # NEW
│   │   ├── PendingJobsInterceptorTests.cs
│   │   ├── JobDispatcherTests.cs
│   │   ├── JobRetryFilterTests.cs
│   │   ├── RecurringJobRegistrarTests.cs
│   │   └── JobsOptionsValidatorTests.cs
│   └── Application/
│       ├── LiveClassrooms/DeleteClassroomRoomJobHandlerTests.cs # NEW
│       └── CourseSessions/CompleteCourseSessionCommandHandlerTests.cs  # NEW (none exists; also 003 Gap 1)
├── EducationPlatform.ArchitectureTests/                         # MODIFIED: no Hangfire in Domain/Application
└── EducationPlatform.IntegrationTests/
    ├── PostgresFixture.cs                                       # NEW (Testcontainers)
    └── Jobs/
        ├── DelayedJobTests.cs                                   # restart survival, failed save (SC-001, SC-003)
        ├── RecurringJobTests.cs                                 # two servers (SC-002), no overlap
        └── RecoveryTests.cs                                     # invisibility timeout, shutdown requeue
```

**Structure Decision**: Backend only, apart from the ServiceDefaults line. The shared contract sits
in `Application/Common/Jobs` next to `IUnitOfWork`, because every feature uses it. All Hangfire code
is in `Infrastructure/Jobs`; the only Hangfire call in Api is the dashboard mapping, because
middleware belongs to the host. `tests/.../Infrastructure/Jobs` is a new test folder; unit tests mirror
the source layout, as the constitution requires.

## Design Notes

- **Post-commit hand-over**: `HangfireJobScheduler` (scoped) stores `Enqueue` and `Schedule` calls.
  `PendingJobsInterceptor` (scoped, added in `AddDbContext((sp, o) => o.AddInterceptors(...))`) hands
  them to `IBackgroundJobClient` in `SavedChangesAsync` when no explicit transaction is open, otherwise
  in `TransactionCommittedAsync`; it clears them in `SaveChangesFailedAsync` and
  `TransactionRolledBackAsync`. A hand-over error is logged as Error and not thrown: the business change
  is already committed (research R3).
- **Dispatch**: Hangfire runs `JobDispatcher<TJob>.RunAsync(job, PerformContext?, CancellationToken)` in a new DI scope
  (`Hangfire.NetCore` job activator), so the handler gets its own `DbContext` and unit of work. The
  dispatcher starts `job.run`, calls the handler, records the outcome and rethrows failures so
  Hangfire retries.
- **Retries**: `JobRetryFilter` is added to `GlobalJobFilters` in place of the default
  `AutomaticRetryAttribute` and is the only retry filter. For `JobDispatcher<TJob>` it looks up the
  attempt limit for the payload type in `JobRegistry`; for `RecurringJobDispatcher<T>` it allows 0
  retries and deletes the job on failure. No dispatcher carries `[AutomaticRetry]`.
- **Recurring**: `RecurringJobRegistrar` (hosted service) calls `AddOrUpdate` with UTC and
  `MisfireHandlingMode.Relaxed` for each registered job and removes stored recurring IDs that are no
  longer registered. `[DisableConcurrentExecution(timeoutInSeconds: 60)]` on the recurring dispatcher
  prevents overlap.
- **Shutdown**: Hangfire's `ShutdownTimeout` (20 s) cancels the token passed to handlers and requeues
  unfinished jobs.
- **First consumer**: `CompleteCourseSessionCommandHandler` calls
  `jobScheduler.Schedule(new DeleteClassroomRoomJob(classroom.Id), now + 5 min)` when a classroom is
  closed, before its existing `SaveChangesAsync`. The handler calls
  `ILiveKitRoomService.DeleteRoomAsync` (a missing room counts as success) and
  `IClassroomPresenceStore.ClearAsync`.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New NuGets: Hangfire.Core, Hangfire.NetCore, Hangfire.PostgreSql (Infrastructure); Hangfire.AspNetCore (Api, dashboard only) | Durable delayed and recurring jobs, retries, distributed locks and crash recovery across instances (FR-002–FR-006) | A custom job table means owning claim SQL, leases and a cron planner; Quartz needs more configuration and has no dashboard (research R1) |
| Hangfire schema (`hangfire`) created and upgraded by Hangfire instead of an EF migration (constitution V) | The schema belongs to the library: Hangfire.PostgreSql versions it, upgrades it on start and changes it between releases; EF can't model it, and a hand-copied migration would fall out of step after a package update | Copying Hangfire's install SQL into an EF migration means re-copying on every package upgrade, and a mismatch breaks job storage at runtime. Production can still pre-create the schema with `PrepareSchemaIfNecessary = false` (research R2) |
| New test NuGet: Testcontainers.PostgreSql | Restart survival, two servers and recovery need real PostgreSQL with real Hangfire storage (SC-001–SC-003) | Mocks can't show locking or invisibility timeouts; a shared local database makes tests order-dependent |
| Jobs handed over after commit, not in the same transaction | Hangfire uses its own connection (research R3) | Enqueueing before save runs jobs for rolled-back changes; must-not-lose work gets an outbox and sweep instead |
| Job handlers throw to signal failure instead of returning `Result.Failure` | Hangfire retries on exceptions; there is no HTTP caller to map errors for | A `Result` return would still need exception handling for crashes, giving two failure paths for the same retry decision |

## Follow-ups for Other Specs

- **004**: T037 is delivered by this plan's first consumer; mark it done when 015 is implemented.
- **009, 012, 014**: store work in their own table (outbox), `Enqueue` an immediate job after commit
  and register a one-minute sweep with `AddRecurringJob`, following the outbox section of
  [contracts/job-scheduler.md](./contracts/job-scheduler.md). Their plans must include an integration
  test where the immediate job and the sweep (or two instances) race for the same row and only one
  processes it. 015 has no outbox table, so that test is how spec US3-1 is verified.
- **008, 011, 013**: register their jobs with `AddJob` and `AddRecurringJob` using
  [contracts/job-scheduler.md](./contracts/job-scheduler.md).
- **Later**: to open the dashboard outside Development, add a way to authenticate an Admin on a
  browser page (005's refresh cookie is limited to the refresh endpoint), then replace the local-only
  filter with an Admin-only one (015 FR-010).
