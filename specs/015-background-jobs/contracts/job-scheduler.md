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

## Outbox and sweep (work that must not be lost)

A job is handed to Hangfire just **after** the business change commits, so a process that stops in
between loses it. Work that must happen anyway (an email that must be sent, a file that must be
scanned) uses the feature's own table as an outbox, with the job only as a fast path. 009
`OutgoingEmails` and the 012/014 scans follow this pattern.

1. **Own table with a status.** The feature adds a table (EF migration, Backend-owned) with at least
   `Id`, `Status` (`Pending`, `Processing`, `Done`, `Failed`), `Attempts`, `ClaimedAt` and the
   columns the work needs. It holds IDs and references, not secrets or large payloads.
2. **Write in the business transaction.** The use case adds the row with `Status = Pending` in the
   same `SaveChangesAsync` as the business change, so the row exists if and only if the change does.
3. **Enqueue an immediate job.** The same use case calls `jobScheduler.Enqueue(new XJob(row.Id))`.
   It runs seconds after the commit; if it is lost, the sweep catches the row.
4. **One-minute sweep.** A recurring job (`<feature>.sweep-<items>`, cron `* * * * *`) selects a batch
   of rows that are `Pending`, or `Processing` with a `ClaimedAt` older than the longest run, oldest
   first, and processes them one by one (or enqueues one job per row).
5. **Claim before working.** The immediate job and the sweep both claim a row with one conditional
   update and only work on it if exactly one row changed:

   ```sql
   UPDATE <table>
   SET "Status" = 'Processing', "ClaimedAt" = @now, "Attempts" = "Attempts" + 1
   WHERE "Id" = @id
     AND ("Status" = 'Pending' OR ("Status" = 'Processing' AND "ClaimedAt" < @staleBefore))
   ```

   In EF Core: `ExecuteUpdateAsync` with that `Where`, then check the returned count. Two instances,
   or the job and the sweep, never process the same row at once (spec US3-1).
6. **Finish.** On success set `Status = Done`. On an error the handler sets `Status` back to `Pending`
   (or `Failed` once `Attempts` reaches the feature's limit) and returns, instead of throwing, so the
   sweep retries it and Hangfire does not also retry. Handlers must be idempotent: a row can be
   processed again after a crash between the work and the status update.

The outbox table, its sweep and its claim are part of each feature and are tested there; 015 provides
`Enqueue`, `AddRecurringJob` and the guarantees above (one sweep run at a time, once per minute
across instances).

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
