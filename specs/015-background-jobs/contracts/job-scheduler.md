# Contract: Job Scheduler

The interfaces every feature uses to run background work. They live in
`src/EducationPlatform.Application/Common/Jobs/` and contain no Hangfire types (constitution I,
FR-001). Infrastructure implements them with Hangfire ([research R4](../research.md)).

## Application interfaces

```csharp
namespace EducationPlatform.Application.Common.Jobs;

/// Marker for a job payload. Records with IDs and simple values only (data-model.md).
public interface IJob;

/// Runs one job. Throw to request a retry; return normally on success.
/// Must be idempotent: a job can run more than once (FR-003).
public interface IJobHandler<in TJob> where TJob : IJob
{
    Task HandleAsync(TJob job, CancellationToken cancellationToken);
}

/// A recurring job. Runs once per cron occurrence across all instances, never overlapping itself.
/// Not retried: the next occurrence does the work (research R5).
public interface IRecurringJob
{
    Task RunAsync(CancellationToken cancellationToken);
}

/// Hands jobs to the background mechanism after the current unit of work commits (FR-002).
/// Calls before SaveChangesAsync are buffered; a failed save discards them.
public interface IJobScheduler
{
    void Enqueue<TJob>(TJob job) where TJob : IJob;

    void Schedule<TJob>(TJob job, DateTimeOffset runAt) where TJob : IJob;
}
```

Rules for callers:

- Call `IJobScheduler`, then `IUnitOfWork.SaveChangesAsync` as usual. Jobs are handed over only when the
  save succeeds; a use case that never saves never hands anything over.
- Compute `runAt` from the injected `TimeProvider`, never the system clock.
- Don't rely on `ICurrentUser` in a job handler: it runs outside any request, as no user.
- Work that must not be lost if the process stops right after commit also needs an outbox row and a
  sweep (research R3).

## Registration

Feature registrations go in `src/EducationPlatform.Infrastructure/DependencyInjection.cs`, next to the
other registrations of that feature:

```csharp
services.AddBackgroundJobs(configuration);   // once: Hangfire, storage, server, scheduler, cleanup

services.AddJob<DeleteClassroomRoomJob, DeleteClassroomRoomJobHandler>(maxAttempts: 5);

services.AddRecurringJob<CleanupFailedJobs>(
    id: "jobs.cleanup-failed",
    cron: "0 3 * * *");                      // UTC, minute granularity (FR-005)
```

| Method | Does |
|--------|------|
| `AddBackgroundJobs(IConfiguration)` | Binds and validates `Jobs` options, adds Hangfire with `Hangfire.PostgreSql` (schema `hangfire`), the server when `Jobs:Server:Enabled`, `IJobScheduler`, the post-commit interceptor, `JobRetryFilter`, the recurring-job registrar and `jobs.cleanup-failed` |
| `AddJob<TJob, THandler>(int? maxAttempts = null)` (null: `Jobs:DefaultMaxAttempts`) | Registers `IJobHandler<TJob>` as scoped and the attempt limit for `JobRetryFilter` |
| `AddRecurringJob<T>(string id, string cron)` | Registers `T` as scoped and adds it to the registrar, which calls `AddOrUpdate` in UTC at startup and removes stale IDs. `Jobs:Recurring:<id>` in configuration overrides the cron (contracts/configuration.md) |

Recurring job IDs are lowercase `<feature>.<action>` and stay stable: renaming one creates a new
recurring job and removes the old one at the next start.

## Infrastructure types (not part of the contract)

| Type | Role |
|------|------|
| `HangfireJobScheduler` | Scoped `IJobScheduler`; buffers calls |
| `PendingJobsInterceptor` | EF interceptor; after a successful save or commit calls `IBackgroundJobClient.Enqueue/Schedule` for buffered jobs; clears them on failure |
| `JobDispatcher<TJob>` | Hangfire entry point for one-off jobs; resolves `IJobHandler<TJob>`, traces and logs |
| `RecurringJobDispatcher<T>` | Hangfire entry point for recurring jobs; `[DisableConcurrentExecution]` |
| `JobRetryFilter` | The only retry filter (global): per-job attempt limits with Hangfire's backoff for one-off jobs; 0 retries and delete on failure for recurring jobs |
| `RecurringJobRegistrar` | Hosted service; `AddOrUpdate` for registered recurring jobs, removes stale ones |
| `CleanupFailedJobs` | `IRecurringJob`; deletes Failed jobs older than 30 days |
| `JobsTelemetry` | `ActivitySource` and `Meter` named `EducationPlatform.Jobs` |

## Initial registrations

| Job | Kind | Registered by |
|-----|------|---------------|
| `DeleteClassroomRoomJob` | One-off, 5 attempts | 015 (first consumer, 004 FR-014) |
| `jobs.cleanup-failed` | Recurring, `0 3 * * *` | 015 |

Other features add theirs with the same methods (spec, Initial jobs).
