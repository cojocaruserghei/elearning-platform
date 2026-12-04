# Implementation Plan: Background Jobs

**Branch**: `015-background-jobs` (not created; specs are kept on `develop`) | **Date**: 2026-12-04 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/015-background-jobs/spec.md`

## Summary

Add one shared, durable job mechanism for delayed, recurring and retried work. A small custom job
store in PostgreSQL (`ScheduledJobs`), written in the same EF transaction as the business change,
is processed by a hosted worker in each API instance. Workers claim rows with
`FOR UPDATE SKIP LOCKED` and a lease. Recurring jobs become ordinary rows with a unique
per-occurrence key. The first consumer is 004 FR-014: delete the LiveKit room 5 minutes after a
classroom closes. Details and rejected alternatives (Hangfire, Quartz, Redis) are in
[research.md](./research.md).

## Technical Context

**Language/Version**: C# on .NET 11 (`net11.0`, SDK per `global.json`)

**Primary Dependencies**: EF Core 11 + Npgsql (existing), `Microsoft.Extensions.Hosting` `BackgroundService` (existing), **Cronos** (NEW, cron parsing with seconds, research R4), **Microsoft.Extensions.TimeProvider.Testing** (NEW, tests only), **Testcontainers.PostgreSql** (NEW, integration tests only, research R9), LiveKit SDK (existing, for the first consumer)

**Storage**: PostgreSQL 17, new table `ScheduledJobs` ([data-model.md](./data-model.md)); Redis only for the 004 presence clean-up done by the first consumer

**Testing**: xUnit + Moq + `FakeTimeProvider` for unit tests; Testcontainers PostgreSQL for the claim query, dedup index, leases and two concurrent workers; architecture tests unchanged

**Target Platform**: the existing API process (Kestrel, orchestrated by Aspire AppHost); every instance runs a worker unless `Jobs:Enabled = false`

**Project Type**: Web application (Clean Architecture backend). No frontend changes.

**Layers touched**: Application (interfaces in `Common/Jobs`, payload and handler for the first consumer, a change to `CompleteCourseSessionCommandHandler`), Infrastructure (store, worker, planner, configuration, migration, LiveKit and presence additions), Api (`appsettings.json` section only). Domain: none.

**Schema change**: Yes: migration `AddScheduledJobs`

**Performance Goals**: a due job starts within 30 s, including after restart (SC-001); the claim query stays under 50 ms with 100,000 rows thanks to the filtered index

**Constraints**: no double run per recurring occurrence across instances (SC-002); jobs commit with their business change (FR-002); clock only through `TimeProvider`

**Scale/Scope**: up to a few thousand jobs per hour (digest at 07:00 UTC, emails, scans); 1–4 API instances

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

Pre-research and post-design results are the same.

- [x] **I. Layers**: interfaces in Application (`Common/Jobs`) with no infrastructure types; implementations in Infrastructure; nothing references Api. Architecture tests stay green.
- [x] **II. Domain**: no Domain change. `ScheduledJob` is an Infrastructure persistence record, like 009's `OutgoingEmail` (justified in data-model.md).
- [x] **III. Use cases**: no new use case folders. `CompleteCourseSessionCommandHandler` gains an `IJobScheduler` call before its existing save; handlers keep `TimeProvider` and `ICurrentUser`. Job handlers are not MediatR use cases (they have no caller to return a `Result` to) and throw to request a retry, which is the job contract (see Complexity Tracking).
- [x] **IV. Endpoints**: no endpoints.
- [x] **V. Persistence**: `ScheduledJobConfiguration` as an `IEntityTypeConfiguration`; store behind `IJobScheduler`; migration `AddScheduledJobs`.
- [x] **VI. Tests**: unit tests for the scheduler, retry and backoff, planner occurrence calculation, worker outcomes, the first consumer's handler and the changed complete handler; integration tests for SQL behavior.
- [x] **VII. Frontend**: not touched.
- [x] **VIII. Realtime**: LiveKit room deletion added in `Infrastructure/LiveKit/LiveKitRoomService.cs`; presence clear added to the Redis presence store. `ClassroomHub` unchanged.
- [x] **Quality gates**: `dotnet format`, `dotnet build`, unit, integration and architecture tests.

**Cross-agent work (AGENTS.md)**: registering the `EducationPlatform.Jobs` activity source and meter in `src/EducationPlatform.ServiceDefaults/Extensions.cs` belongs to the **Platform** agent. Everything else is **Backend**.

## Project Structure

### Documentation (this feature)

```text
specs/015-background-jobs/
├── plan.md              # This file
├── research.md          # Phase 0: decisions R1–R10
├── data-model.md        # Phase 1: ScheduledJob, states, indexes
├── quickstart.md        # Phase 1: validation guide
├── contracts/
│   ├── job-scheduler.md # Application interfaces and registration
│   └── configuration.md # Jobs options
└── tasks.md             # Phase 2 (/speckit-tasks, not created yet)
```

### Source Code (repository root)

```text
src/
├── EducationPlatform.Application/
│   ├── Common/Jobs/                                             # NEW
│   │   ├── IJobScheduler.cs
│   │   ├── IJobPayload.cs
│   │   ├── IJobHandler.cs
│   │   ├── IRecurringJob.cs
│   │   └── JobContext.cs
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
│   │   ├── JobRegistry.cs                                       # name ↔ payload/handler map
│   │   ├── JobsServiceCollectionExtensions.cs                   # AddBackgroundJobs, AddJob, AddRecurringJob
│   │   ├── EfJobScheduler.cs                                    # IJobScheduler on the scoped DbContext
│   │   ├── JobStore.cs                                          # claim, renew, complete, fail (raw SQL)
│   │   ├── JobWorker.cs                                         # BackgroundService
│   │   ├── RecurringJobPlanner.cs                               # BackgroundService
│   │   ├── RetryPolicy.cs
│   │   ├── JobsTelemetry.cs                                     # ActivitySource + Meter
│   │   └── CleanupFinishedJobs.cs                               # recurring jobs.cleanup
│   ├── Persistence/
│   │   ├── Jobs/ScheduledJob.cs, ScheduledJobStatus.cs          # NEW
│   │   ├── Configurations/ScheduledJobConfiguration.cs          # NEW
│   │   ├── EducationPlatformDbContext.cs                        # MODIFIED: DbSet<ScheduledJob>
│   │   └── Migrations/<timestamp>_AddScheduledJobs.cs           # NEW
│   ├── LiveKit/LiveKitRoomService.cs                            # MODIFIED: DeleteRoomAsync
│   ├── LiveClassrooms/RedisClassroomPresenceStore.cs            # MODIFIED: ClearAsync
│   └── DependencyInjection.cs                                   # MODIFIED: AddBackgroundJobs + registrations
├── EducationPlatform.Api/appsettings.json                       # MODIFIED: Jobs section
└── EducationPlatform.ServiceDefaults/Extensions.cs              # MODIFIED (Platform): AddSource/AddMeter

tests/
├── EducationPlatform.UnitTests/
│   ├── Infrastructure/Jobs/                                     # NEW
│   │   ├── EfJobSchedulerTests.cs
│   │   ├── RetryPolicyTests.cs
│   │   ├── RecurringJobPlannerTests.cs
│   │   └── JobWorkerTests.cs
│   └── Application/
│       ├── LiveClassrooms/DeleteClassroomRoomJobHandlerTests.cs # NEW
│       └── CourseSessions/CompleteCourseSessionCommandHandlerTests.cs  # NEW (none exists; also 003 Gap 1)
└── EducationPlatform.IntegrationTests/
    ├── PostgresFixture.cs                                       # NEW (Testcontainers)
    └── Jobs/JobStoreTests.cs                                    # NEW: claim, SKIP LOCKED, dedup, lease, cleanup
```

**Structure Decision**: Backend only. The shared contract sits in `Application/Common/Jobs` next to
`IUnitOfWork`, because every feature uses it. The job record and worker are in
`Infrastructure/Jobs` and `Infrastructure/Persistence/Jobs`, because they are persistence and hosting
concerns, not business entities. `tests/.../Infrastructure/Jobs` is a new test folder; unit tests
mirror the source layout, as the constitution requires.

## Design Notes

- **Transactional scheduling**: `EfJobScheduler` adds a `ScheduledJob` to the scoped
  `EducationPlatformDbContext`. The caller's existing `SaveChangesAsync` commits it (FR-002).
- **Claim** (in `JobStore`, raw SQL through the same `DbContext` connection):
  `UPDATE "ScheduledJobs" SET … WHERE "Id" IN (SELECT "Id" … WHERE ("Status" = Pending AND "RunAt" <= @now) OR ("Status" = Running AND "ClaimedUntil" < @now) ORDER BY "RunAt" LIMIT @batch FOR UPDATE SKIP LOCKED) RETURNING …`.
- **Running**: each job runs in a new DI scope, so the handler gets its own `DbContext`, unit of work
  and `ICurrentUser` (a system user with no roles; handlers don't rely on it).
- **Outcome**: success marks `Succeeded` in the handler's scope after saving the handler's own changes;
  failure records `LastError` and reschedules or fails per `RetryPolicy` in a separate short transaction.
- **Planner**: every `PlannerInterval`, for each recurring job, compute occurrences between
  `max(lastCheck, now − CatchUpWindow)` and `now` with Cronos, and insert them with
  `ON CONFLICT ("DedupKey") DO NOTHING`.
- **Shutdown**: the worker stops claiming, cancels running handlers after a 20 s grace period, and
  leaves their leases to expire.
- **First consumer**: `CompleteCourseSessionCommandHandler` schedules `DeleteClassroomRoomJob` for
  `closedAt + 5 min` with dedup key `classroom.delete-room:{classroomId}`, before its existing
  `SaveChangesAsync`. The handler calls `ILiveKitRoomService.DeleteRoomAsync` (a missing room counts
  as success) and `IClassroomPresenceStore.ClearAsync`.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| New NuGet: Cronos | Cron schedules in UTC with seconds (FR-005, 07:00 UTC digest, 15 s email polling) | Hand-written parsing is error-prone; `TimeSpan`-only schedules can't express "daily at 07:00 UTC" |
| New test NuGets: Testcontainers.PostgreSql, Microsoft.Extensions.TimeProvider.Testing | `SKIP LOCKED`, unique indexes and leases need real PostgreSQL (SC-002); controlled clock for backoff and catch-up | Mocks can't prove database locking; a shared local database makes tests order-dependent |
| Job handlers throw to signal failure instead of returning `Result.Failure` | The worker must retry on any failure, including unexpected ones; there is no HTTP caller to map errors for | A `Result` return would still need exception handling for crashes, giving two failure paths for the same retry decision |
| Raw SQL for claim and recurring insert | `FOR UPDATE SKIP LOCKED` and `ON CONFLICT DO NOTHING` aren't expressible in LINQ | LINQ read-then-update races between instances |

## Follow-ups for Other Specs

- **004**: T037 is delivered by this plan's first consumer; mark it done when 015 is implemented.
- **008, 009, 011, 012, 013, 014**: register their jobs with `AddJob` and `AddRecurringJob` using
  [contracts/job-scheduler.md](./contracts/job-scheduler.md).
