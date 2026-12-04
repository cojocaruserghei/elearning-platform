# Feature Specification: Background Jobs

**Feature Branch**: `015-background-jobs` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04. Several features need work that runs later, on a schedule, or
outside the request: 004 room deletion 5 minutes after close (FR-014), 008 invitation expiry, 009 email
sending, 011 morning digest and cleanup, 012 virus scanning, 014 avatar scanning. There is no background
work mechanism today. This spec defines one shared mechanism, built on **Hangfire** with PostgreSQL
storage, so each feature doesn't build its own.

**Used by**: [004](../004-live-classrooms/spec.md), [008](../008-course-invitations/spec.md),
[009](../009-email-delivery/spec.md), [011](../011-notifications/spec.md),
[012](../012-course-materials/spec.md), [013](../013-session-recordings/spec.md),
[014](../014-user-profiles/spec.md).

## Clarifications

### Session 2026-12-04

- Q: What must the mechanism guarantee? → A: Jobs survive an API restart, run once even with several API instances, retry on failure, and recurring jobs are idempotent.
- Q: Which technology runs background jobs? → A: Hangfire, with its PostgreSQL storage (`Hangfire.PostgreSql`) in the existing database, and a Hangfire server inside each API instance. A custom job table was considered and dropped.
- Q: Can a job be stored in the same transaction as the business change? → A: No. Hangfire uses its own connection. Jobs are handed to Hangfire right **after** the change commits. Work that must not be lost if the process stops in between is recorded in the feature's own table and picked up by a recurring job (outbox pattern, as 009 does with `OutgoingEmails`).
- Q: Is there a jobs dashboard? → A: Hangfire's dashboard, in Development only for now. Other environments keep it off until an Admin can be authenticated on a browser page (bearer tokens aren't sent when navigating, and 005's refresh cookie is meant only for the refresh endpoint); then it opens for Admins only. *(Confirmed 2026-12-04.)*

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Delayed jobs (Priority: P1)

A use case schedules work for later, for example "delete this LiveKit room in 5 minutes".

**Why this priority**: 004 FR-014 needs it, and an in-memory timer is lost on restart.

**Independent Test**: Complete a session, restart the API within 5 minutes, and confirm the room is still
deleted about 5 minutes after closing.

**Acceptance Scenarios**:

1. **Given** a use case calls `IJobScheduler.Schedule(payload, runAt)` and then saves, **When** the save succeeds, **Then** the job is handed to Hangfire.
2. **Given** the save fails, **Then** no job is handed to Hangfire.
3. **Given** `runAt` has passed, **Then** exactly one instance runs the job.
4. **Given** the API restarts before `runAt`, **Then** the job still runs after restart.
5. **Given** the job throws, **Then** Hangfire retries it with growing delays up to its retry limit, then marks it Failed and the failure is logged.

---

### User Story 2 - Recurring jobs (Priority: P1)

Jobs run on a schedule, such as the digest at 07:00 UTC and cleanup jobs daily.

**Independent Test**: Run two API instances and confirm a recurring job runs once per occurrence.

**Acceptance Scenarios**:

1. **Given** a recurring job with a cron schedule in UTC, **Then** it runs once per occurrence across all instances.
2. **Given** all instances were down at the scheduled time, **Then** the job runs once when an instance starts, however many occurrences were missed. A job for which a late run is useless (for example the digest after noon) checks the time itself and does nothing.
3. **Given** a recurring job is still running when its next occurrence arrives, **Then** the next run waits or is skipped; two runs of the same recurring job never overlap.

---

### User Story 3 - Queued work and recovery (Priority: P1)

Items such as pending emails and unscanned files are picked up and processed in batches, and work
interrupted by a crash is picked up again.

**Independent Test**: Stop an API instance while a job is running and confirm another instance finishes it.

**Acceptance Scenarios**:

1. **Given** a feature's own table with Pending rows, **Then** a recurring sweep processes them in batches, and two instances never process the same row at once (the feature claims a row with a conditional status update before working on it).
2. **Given** an instance dies while running a job, **Then** another instance runs the job again after Hangfire's invisibility timeout.
3. **Given** the API shuts down normally, **Then** running jobs get a grace period and unfinished ones are run again later.

### Edge Cases

- Clock differences between instances: due times are stored by Hangfire; application code uses `TimeProvider` in UTC.
- A job runs longer than Hangfire's invisibility timeout: the timeout is set longer than the longest expected job (FR-009).
- Thousands of due jobs at once: Hangfire's worker count limits concurrency per instance.
- A job type or payload type is renamed while jobs of that type are stored: the stored jobs fail. Renames need the old jobs to finish first.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Application layer MUST expose `IJobScheduler` (delayed and immediate jobs) and the job handler interfaces; Hangfire types MUST NOT appear in Domain or Application. The implementation lives in Infrastructure.
- **FR-002**: Jobs MUST be stored durably by Hangfire in PostgreSQL and handed over only after the business change that scheduled them commits. Work that must not be lost between commit and hand-over MUST use a feature-owned table drained by a recurring job.
- **FR-003**: Each job occurrence MUST run at most once at a time and at least once eventually; job handlers MUST be idempotent.
- **FR-004**: Failed jobs MUST retry with growing delays up to a per-job limit, then be marked Failed with the error logged.
- **FR-005**: Recurring schedules MUST be cron expressions in UTC, with one-minute granularity at most. Work that needs to start sooner is enqueued after commit and backed by a sweep.
- **FR-006**: The mechanism MUST work with several API instances behind a load balancer.
- **FR-007**: Job runs MUST be traced and logged through ServiceDefaults (OpenTelemetry), with job type and outcome.
- **FR-008**: Succeeded and Deleted jobs MUST be removed 7 days after they finish. Failed jobs MUST stay visible as Failed for 30 days, then be marked Deleted, so they are removed 7 days later (37 days after failing).
- **FR-009**: Hangfire settings (worker count, polling intervals, invisibility timeout, dashboard) MUST come from configuration.
- **FR-010**: The Hangfire dashboard MUST be off outside Development until it can be restricted to Admins.

### Initial jobs

| Job | Kind | Owner spec |
|-----|------|------------|
| Delete LiveKit room and clear presence 5 minutes after close | Delayed | 004 FR-014 |
| Stop recording if still running after close | Delayed | 013 |
| Send one email from `OutgoingEmails` | Immediate, after commit | 009 |
| Sweep `OutgoingEmails` for Pending rows missed by the immediate job | Recurring, every minute | 009 |
| Morning digest | Recurring, 07:00 UTC | 011 |
| Delete old notifications and emails | Recurring, daily | 009, 011 |
| Scan one uploaded material or avatar | Immediate, after commit | 012, 014 |
| Sweep for unscanned materials and avatars | Recurring, every minute | 012, 014 |
| Mark Pending invitations Expired for started courses (safety sweep) | Recurring, hourly | 008 |
| Delete Failed Hangfire jobs older than 30 days | Recurring, daily | 015 |

## Data & Migrations

- **New or changed data**: Hangfire's own tables in a separate `hangfire` schema of the existing database, created and upgraded by `Hangfire.PostgreSql` on startup. No EF Core migration; EF must not map or touch that schema.
- **Retention / deletion**: FR-008.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A delayed job runs within 30 seconds of its due time, including after an API restart.
- **SC-002**: With two API instances, no recurring job runs twice for the same occurrence (tested).
- **SC-003**: No job is handed to Hangfire when the business change it belongs to fails to save (tested).

## Assumptions

- Hangfire (`Hangfire.Core`, `Hangfire.NetCore` in Infrastructure, `Hangfire.AspNetCore` in Api for the dashboard only) and the community `Hangfire.PostgreSql` storage are acceptable dependencies (licences: LGPL-3.0 for Hangfire, MIT for the storage).
- Hangfire's job storage holds job arguments as JSON; arguments are IDs only, never emails or tokens.
