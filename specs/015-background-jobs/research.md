# Research: Background Jobs

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-04

The technology is decided: **Hangfire** (Clarifications, 2026-12-04). Each section below records how
Hangfire is used, why, and what else was considered.

## R1. Hangfire with PostgreSQL storage

**Decision**: `Hangfire.Core` + `Hangfire.NetCore` 1.8.x with the community `Hangfire.PostgreSql`
storage (1.21.x) in Infrastructure. A Hangfire server (`AddHangfireServer`) runs inside every API
instance. `Hangfire.AspNetCore` is referenced only by Api, for the dashboard middleware (R9).

**Rationale**:
- Durable delayed jobs, recurring jobs, retries, distributed locks, crash recovery and a dashboard are
  built in, so the project writes no claim queries, lease logic or cron planner.
- PostgreSQL is already running and backed up; no new service in `compose.yaml` or AppHost.
- Widely used with .NET hosts; `Hangfire.NetCore` registers Hangfire with the generic host and creates a
  DI scope per job, so handlers get their own `DbContext` like a request does.
- Package split (constitution I): Infrastructure must not reference ASP.NET-only frameworks.
  `Hangfire.NetCore` has no ASP.NET dependency; only the dashboard needs `Hangfire.AspNetCore`, and
  middleware belongs to Api.

**Alternatives considered**:
- *Custom `ScheduledJobs` table with a hosted worker* (the previous plan): full control and a truly
  transactional enqueue, but the project would own claim SQL, leases, the planner and their tests.
  Dropped in favour of Hangfire.
- *Quartz.NET with ADO.NET job store*: also durable and clustered, but more configuration (triggers,
  misfire rules per trigger, its own SQL scripts to apply), and no dashboard.
- *Hangfire with Redis storage*: Redis is used today for presence and SignalR, but not configured for
  durability; jobs must survive a Redis restart.

**Risks**:
- `Hangfire.PostgreSql` depends on Npgsql; NuGet resolves the version EF Core uses. Confirm the build
  has no downgrade warnings (T002).
- Hangfire is LGPL-3.0 (used unmodified as a NuGet package, which the licence allows); Hangfire Pro
  features (batches, Redis storage) are not used.

## R2. Storage layout

**Decision**: Use the `education-platform-db` connection string, schema `hangfire`,
`PrepareSchemaIfNecessary = true`. Hangfire creates and upgrades its own tables on startup.

**Rationale**: One database to back up and run. A separate schema keeps Hangfire tables out of EF's
model and out of `public`. EF migrations never touch the `hangfire` schema, and Hangfire never touches
EF tables.

**Notes**:
- The database user needs `CREATE` on the database for the first start (true for the local compose
  user). Production can pre-create the schema and set `PrepareSchemaIfNecessary = false`.
- Integration tests get the schema created by Hangfire in the Testcontainers database.

## R3. Enqueue after commit, outbox for must-not-lose work

**Decision**: `IJobScheduler` buffers jobs in the request scope. An EF `SaveChangesInterceptor`
(`PendingJobsInterceptor`) hands them to Hangfire after `SaveChangesAsync` succeeds, and discards them
when it fails. If an explicit transaction is open, it waits for the transaction to commit
(`IDbTransactionInterceptor.TransactionCommittedAsync`).

**Rationale**:
- Hangfire writes through its own `NpgsqlConnection`; the EF transaction can't include it without a
  distributed transaction, which Npgsql doesn't support across connections.
- Enqueuing before the save would run jobs for changes that were rolled back (for example a session
  completion that failed validation in `SaveChangesAsync`).
- Keeping the existing "change entities, then save once" pattern: handlers call `IJobScheduler` and
  then `IUnitOfWork.SaveChangesAsync` as they do today; nothing new to remember.

**Gap and how it is covered**: if the process stops between commit and hand-over, or Hangfire's storage
call fails, the job is lost. The interceptor logs an Error with the job type and IDs.
- Work where that is acceptable: 004 room deletion (LiveKit closes empty rooms by itself after its
  `empty_timeout`), 013 stop recording (LiveKit egress also stops when the room closes).
- Work where it is not: emails (009) and scans (012, 014). These features store a row in their own
  table in the same transaction (outbox), enqueue an immediate job for speed, and a recurring sweep
  every minute picks up any Pending row the immediate job missed.

**Alternatives considered**: sharing the EF connection with Hangfire's storage per call (Hangfire
storage isn't built for that); enqueueing before save (runs jobs for rolled-back work).

## R4. Application abstraction and the dispatcher

**Decision**: Application defines `IJob` (payload marker), `IJobHandler<TJob>`, `IRecurringJob` and
`IJobScheduler` ([contracts/job-scheduler.md](./contracts/job-scheduler.md)). Infrastructure enqueues
a call to a generic `JobDispatcher<TJob>.RunAsync(TJob job, PerformContext? context, CancellationToken)`
(Hangfire fills in the context, which gives the job ID and retry count for tracing). The dispatcher
resolves `IJobHandler<TJob>` from the job's scope, starts a trace span and logs the outcome.

**Rationale**:
- Constitution I: Application can't reference Hangfire. The architecture test that keeps
  infrastructure packages out of Application covers `Hangfire*`.
- One dispatcher gives telemetry, logging and retry rules in one place for every job.

**Consequences**:
- Hangfire stores the dispatcher's type name, the job's type name and the payload as JSON. Payloads hold
  IDs and simple values only (no emails, names or tokens), so the `hangfire` tables hold no personal
  data beyond IDs.
- Renaming or moving a job type breaks stored jobs of that type. Rename only after they finish, or keep
  the old type until then (spec Edge Cases).

## R5. Retries

**Decision**: A global `JobRetryFilter` replaces Hangfire's default `AutomaticRetryAttribute` (removed
from `GlobalJobFilters`), and it is the **only** retry filter: no job or dispatcher carries its own
`[AutomaticRetry]`, because two retry filters of different types would both run and the result would
depend on their order.
- One-off jobs (`JobDispatcher<TJob>`): the attempt limit registered with the job
  (`AddJob<TJob, THandler>(maxAttempts)`, default `DefaultMaxAttempts`) and Hangfire's built-in growing
  delay. When attempts run out the job goes to `Failed` and the dispatcher's Error log names the job
  type and Hangfire job ID, without the payload.
- Recurring jobs (`RecurringJobDispatcher<T>`): 0 retries, and the job is deleted on failure: the next
  occurrence does the same work, and a failing one-minute sweep would otherwise fill the Failed list.

**Rationale**: Per-job limits (FR-004) without a Hangfire attribute in Application. Hangfire's backoff
(roughly attempt⁴ seconds plus jitter: about 15 s, 30 s, 1.5 min, 4.5 min, 11 min) fits LiveKit and
SMTP outages.

## R6. Recurring jobs

**Decision**: At startup a hosted service calls
`IRecurringJobManager.AddOrUpdate<RecurringJobDispatcher<T>>(id, d => d.RunAsync(CancellationToken.None), cron, new RecurringJobOptions { TimeZone = TimeZoneInfo.Utc, MisfireHandling = MisfireHandlingMode.Relaxed })`
for every registered recurring job, and removes stored recurring jobs whose IDs are no longer
registered. `RecurringJobDispatcher<T>.RunAsync` carries `[DisableConcurrentExecution]` so two runs
of one recurring job never overlap.

**Rationale**:
- Hangfire's recurring scheduler takes a distributed lock, so one occurrence is enqueued once across
  instances (SC-002).
- `Relaxed` runs a missed job once on startup however many occurrences were missed (spec US2-2).
- One-minute cron granularity (FR-005) avoids relying on second-level cron. Fast reactions come from
  immediate jobs after commit, not from frequent polling.

## R7. Several instances, crashes and shutdown

**Decision**:
- Every instance runs a Hangfire server (`Jobs:Server:Enabled`, default `true`); an instance can be
  API-only by turning it off.
- `Hangfire.PostgreSql` `InvisibilityTimeout` = 30 min: a job fetched by an instance that dies becomes
  visible again after that, and another instance runs it (US3-2). No job may run longer than this
  (spec Edge Cases); jobs are short (one email, one room, one scan, one batch).
- `QueuePollInterval` = 5 s and `SchedulePollingInterval` = 5 s, so a due delayed job starts within
  about 10 s (SC-001 asks for 30 s).
- `ShutdownTimeout` = 20 s: on normal shutdown the job's `CancellationToken` is cancelled and an
  unfinished job is put back in the queue (US3-3).

## R8. Retention

**Decision**: `JobExpirationTimeout` = 7 days for Succeeded and Deleted jobs (Hangfire's own expiry).
Failed jobs never expire in Hangfire, so a recurring job `jobs.cleanup-failed` (daily, 03:00 UTC)
deletes Failed jobs older than 30 days through the monitoring API (`FailedJobs`, then
`IBackgroundJobClient.Delete`), after which they expire like Deleted jobs (FR-008).

## R9. Dashboard

**Decision**: `app.UseHangfireDashboard("/hangfire")` only when `Jobs:Dashboard:Enabled` is `true`,
which `appsettings.Development.json` sets. Its authorization filter allows local requests only.

**Rationale**: The dashboard is a browser page; the API uses bearer tokens, which a browser can't send
on navigation, and 005 FR-006b's refresh cookie is meant only for the refresh endpoint. Once an Admin
can be authenticated on a browser page (for example a short-lived dashboard cookie issued by an
`AdminOnly` endpoint), a filter that requires the `Admin` role can replace the local-only filter
(FR-010). The dashboard can retry and delete jobs, so it must never be open
without that check.

## R10. Observability

**Decision**: The dispatchers use an `ActivitySource` and `Meter` named `EducationPlatform.Jobs`:
span `job.run` with tags `job.type`, `job.id` (Hangfire ID), `job.attempt` and `job.outcome`;
counters `jobs.succeeded` and `jobs.failed`. `ServiceDefaults` adds the source and meter (Platform
agent). Hangfire's own logs go through `ILogger` (`Hangfire.NetCore` wires this up).

## R11. Testing

**Decision**:
- **Unit tests** (xUnit + Moq): mock `IBackgroundJobClient.Create(Job, IState)` (the interface method
  that `Enqueue` and `Schedule` call) to show jobs are handed over only after a successful save;
  dispatcher tests with a fake handler; registration tests for UTC and cron; the first consumer's
  handler and the changed complete handler.
- **Integration tests** (Testcontainers PostgreSQL 17, real `BackgroundJobServer`): a delayed job
  survives disposing and starting a new server (SC-001); two servers run a recurring job once per
  occurrence (SC-002); a failed save hands over no job (SC-003); a short `InvisibilityTimeout` shows
  crash recovery.

**Rationale**: Locks, the invisibility timeout and the recurring scheduler live in Hangfire and
PostgreSQL; only a real database shows them working together. The integration test project is a
placeholder today (constitution VI); this feature creates its PostgreSQL fixture.

## R12. First consumer: 004 FR-014

**Decision**: `CompleteCourseSessionCommandHandler` calls
`jobScheduler.Schedule(new DeleteClassroomRoomJob(classroomId), closedAt + 5 min)` before its existing
`SaveChangesAsync`. `DeleteClassroomRoomJobHandler` calls `ILiveKitRoomService.DeleteRoomAsync` (a
missing room counts as success) and `IClassroomPresenceStore.ClearAsync`. Both are idempotent, so a
re-run after a crash is safe (FR-003).
