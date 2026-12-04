# Research: Background Jobs

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-04

The spec left one open choice (Assumptions): a library or a small custom mechanism. Each section below
records a decision, why it was chosen, and what else was considered.

## R1. Library or custom mechanism

**Decision**: A small custom job store in PostgreSQL, run by a hosted service in the API process.

**Rationale**:
- FR-002 requires a job to be stored **in the same transaction** as the business change. The use cases
  already save through `IUnitOfWork` (the EF `EducationPlatformDbContext`). A custom `ScheduledJob` row
  added to that context is saved by the same `SaveChangesAsync` call with no extra work.
- Hangfire and Quartz keep their own connections and tables. Enlisting them in the EF transaction
  needs a shared `DbConnection` and transaction juggling in every use case, which breaks the simple
  "change entities, then save once" pattern the handlers follow today (for example
  `CompleteCourseSessionCommandHandler`).
- The needs are small: delayed one-off jobs, a handful of recurring jobs, retries and a lease. That
  is a few hundred lines, fully testable with `TimeProvider`.
- No dashboard is needed (spec Assumptions), which removes Hangfire's main advantage.

**Alternatives considered**:
- **Hangfire + Hangfire.PostgreSql**: mature, has a dashboard and retries. Rejected: no transactional
  enqueue with EF without extra plumbing, adds its own schema and serializer conventions, and its
  dashboard would need securing (security checklist CHK005 of 015).
- **Quartz.NET with the ADO.NET job store**: strong cron and clustering support. Rejected: heavy
  configuration (its own 11 tables and SQL scripts outside EF migrations), same transaction problem.
- **Redis-based queue**: fast, but jobs could be lost on Redis eviction or restart unless persistence
  is tuned, and it can't join the PostgreSQL transaction. Rejected.
- **In-memory timers (`Task.Delay`)**: what 004 would do today. Rejected by FR-002: lost on restart.

## R2. How several API instances avoid running a job twice

**Decision**: Claim due rows with a single SQL statement using `FOR UPDATE SKIP LOCKED` and a lease
(`ClaimedUntil`, `ClaimedBy`). A worker that dies leaves the lease to expire, and another worker
reclaims the row.

**Rationale**: `SKIP LOCKED` is PostgreSQL's standard pattern for work queues. Each instance takes a
disjoint batch with no Redis lock and no leader election. Leases cover crashes (User Story 3).

**Alternatives considered**: a Redis distributed lock around the whole worker (only one instance works,
a lock outage stops all jobs); advisory locks per job (harder to observe and to test).

## R3. Recurring jobs without double runs

**Decision**: A planner loop turns each due recurring occurrence into an ordinary `ScheduledJob` row
with `DedupKey = "recurring:{name}:{occurrenceUtc:O}"`. A unique filtered index on `DedupKey` makes
the insert succeed on exactly one instance (`ON CONFLICT DO NOTHING`).

**Rationale**: one mechanism (the worker) runs everything; FR-003 "once per occurrence" is enforced by
the database, not by timing. Missed occurrences inside the catch-up window (default 1 hour) are
inserted when an instance starts; older ones are skipped and logged (User Story 2, scenario 2).

**Alternatives considered**: a lock per recurring job checked at run time (two instances can still both
decide to run around a lock expiry); a "last run" column per job (needs row locks and careful updates).

## R4. Schedule format

**Decision**: Cron expressions in UTC, parsed with **Cronos** (MIT, no dependencies), with the
seconds field enabled for short intervals such as "every 15 seconds" (009 email sending).

**Rationale**: FR-005 asks for UTC schedules; the 011 digest is `0 0 7 * * *`. Cronos is small and
widely used for this. Writing a cron parser is not worth it.

**Alternatives considered**: `TimeSpan` intervals only (can't express "07:00 UTC daily" cleanly);
NCrontab (no seconds field in the same format, less maintained).

## R5. Retries and backoff

**Decision**: Exponential backoff `min(2^attempt × base, cap)` with `base = 30 s` and `cap = 1 h`,
plus up to 10% random jitter. `MaxAttempts` is set per job type at registration (default 5). After
the last attempt the job is `Failed` and logged at Error level (FR-004).

**Rationale**: covers short outages (LiveKit, SMTP) without hammering a dependency. Per-type limits let
009 use its own schedule (1, 5, 15, 60 minutes) by passing explicit delays.

## R6. Payloads and job type names

**Decision**: Payloads are small `record` types in the Application layer, serialized with
`System.Text.Json`. Each job type is registered under a **stable string name** (for example
`classroom.delete-room`) so renaming a C# type never breaks stored rows. Payloads carry IDs, never
emails or tokens (privacy checklist CHK001 of 015).

**Alternatives considered**: storing CLR type names (break on rename or move).

## R7. Clock

**Decision**: All due-time decisions use `TimeProvider` (already registered in `DependencyInjection`)
and pass "now" into SQL as a parameter. Tests use `FakeTimeProvider`.

**Rationale**: constitution (inject `TimeProvider`, never read the clock directly) and testability
(testing checklist CHK006 of 015). Clock skew between instances is small compared with a 5-second
polling interval and is accepted.

## R8. Observability

**Decision**: An `ActivitySource` and a `Meter` named `EducationPlatform.Jobs`. Each run gets a span
with `job.type`, `job.id`, `job.attempt` and outcome; counters for succeeded, failed and retried jobs
and a gauge for due-but-unclaimed jobs. Error logs include job type and ID only, never the payload
(FR-007; security checklist CHK002).

**Note**: registering the source and meter in `src/EducationPlatform.ServiceDefaults/Extensions.cs` is
Platform-owned work (AGENTS.md).

## R9. Integration testing

**Decision**: Add **Testcontainers.PostgreSql** to `tests/EducationPlatform.IntegrationTests` and test
the claim SQL, the dedup index, leases and two concurrent workers against a real PostgreSQL 17 image.

**Rationale**: `SKIP LOCKED` and unique-index behavior can't be proven with mocks (SC-002). The
integration test project is a placeholder today, so this also gives other specs (001 T042, 002 T034)
a starting point.

**Alternatives considered**: a shared local database (tests interfere, not repeatable in CI).

## R10. First consumer

**Decision**: Prove the mechanism with 004 FR-014: schedule `classroom.delete-room` from
`CompleteCourseSessionCommandHandler`, 5 minutes after the classroom closes. This needs a new
`ILiveKitRoomService.DeleteRoomAsync` and a presence-clear call. It is the same work as 004 T037.

**Rationale**: it's the oldest open need, it's small, and it exercises delayed jobs, retries and
restart survival end to end (SC-001).
