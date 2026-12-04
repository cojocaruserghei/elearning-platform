# Contract: Job Scheduler (Application ↔ Infrastructure)

This feature has no HTTP endpoints. Its contract is the set of Application-layer interfaces other
features use, and the registration API used at startup. Everything here lives in
`src/EducationPlatform.Application/Common/Jobs/` unless stated otherwise.

## Scheduling a delayed job

```csharp
public interface IJobScheduler
{
    // Adds a job to the current unit of work. Nothing is written until the caller's
    // IUnitOfWork.SaveChangesAsync succeeds, so the job and the business change commit together.
    // Returns false when dedupKey is given and a job with that key already exists
    // (checked against the database and the current unit of work).
    Task<bool> ScheduleAsync<TPayload>(
        TPayload payload,
        DateTimeOffset runAt,
        string? dedupKey = null,
        CancellationToken cancellationToken = default)
        where TPayload : IJobPayload;
}

// Marker for payload records. Payloads carry IDs only (no emails, tokens or free text).
public interface IJobPayload;
```

**Rules**

- Must be called inside a request or job scope that later calls `IUnitOfWork.SaveChangesAsync`.
- If the save fails, the job is not stored (FR-002).
- `TPayload` must be registered (below), otherwise `InvalidOperationException`.
- A duplicate `dedupKey` caught only at save time (a race) surfaces as the existing
  `UniqueConstraintViolationException` with constraint `IX_ScheduledJobs_DedupKey`; callers that use
  dedup keys treat it as "already scheduled".

## Handling a job

```csharp
public interface IJobHandler<in TPayload> where TPayload : IJobPayload
{
    // Runs in its own DI scope. Throw to request a retry. Must be idempotent (FR-003):
    // a job can run more than once after a crash or a lost lease.
    Task HandleAsync(TPayload payload, JobContext context, CancellationToken cancellationToken);
}

public sealed record JobContext(
    Guid JobId,
    int Attempt,          // 1-based
    int MaxAttempts,
    DateTimeOffset ScheduledFor);
```

**Rules**

- Handlers re-check current state and permissions instead of trusting the state at scheduling time
  (security checklist CHK003).
- `cancellationToken` is cancelled on shutdown or when the lease is lost; handlers should pass it on.
- Handlers may schedule follow-up jobs; the worker saves the handler's unit of work after a
  successful run.

## Recurring jobs

```csharp
public interface IRecurringJob
{
    // occurrence is the scheduled UTC time this run stands for (not "now").
    Task RunAsync(DateTimeOffset occurrence, CancellationToken cancellationToken);
}
```

## Registration (startup)

In `src/EducationPlatform.Infrastructure/Jobs/JobsServiceCollectionExtensions.cs`:

```csharp
services.AddBackgroundJobs(configuration)                       // worker, planner, store, options
    .AddJob<DeleteClassroomRoomJob, DeleteClassroomRoomJobHandler>(
        name: "classroom.delete-room", maxAttempts: 5)
    .AddRecurringJob<CleanupFinishedJobs>(
        name: "jobs.cleanup", cron: "0 30 3 * * *");          // 03:30:00 UTC daily
```

- `name` is stored in `ScheduledJobs.Type` and must never change once used.
- Startup fails if two registrations share a name or a cron expression is invalid.

## Jobs this feature ships

| Name | Kind | Payload / schedule | Handler behavior |
|------|------|--------------------|------------------|
| `jobs.cleanup` | Recurring, `0 30 3 * * *` | — | Deletes `Succeeded` older than 7 days and `Failed` older than 30 days, in batches of 1,000 (FR-008). |
| `classroom.delete-room` | Delayed | `DeleteClassroomRoomJob(Guid ClassroomId)`, 5 min after close | Deletes the LiveKit room `classroom-{id:N}` (a missing room counts as success) and clears the classroom's Redis presence (004 FR-014). |

Jobs from 008, 009, 011, 012, 013 and 014 are registered by those features using this contract.
