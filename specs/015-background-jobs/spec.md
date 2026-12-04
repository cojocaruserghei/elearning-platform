# Feature Specification: Background Jobs

**Feature Branch**: `015-background-jobs` (not created yet)

**Created**: 2026-12-04

**Status**: Draft

**Input**: Flow modeling, 2026-12-04. Several features need work that runs later, on a schedule, or
outside the request: 004 room deletion 5 minutes after close (FR-014), 008 invitation expiry, 009 email
sending, 011 morning digest and cleanup, 012 virus scanning, 014 avatar scanning. There is no background
work mechanism today. This spec defines one shared mechanism so each feature doesn't build its own.

**Used by**: [004](../004-live-classrooms/spec.md), [008](../008-course-invitations/spec.md),
[009](../009-email-delivery/spec.md), [011](../011-notifications/spec.md),
[012](../012-course-materials/spec.md), [013](../013-session-recordings/spec.md),
[014](../014-user-profiles/spec.md).

## Clarifications

### Session 2026-12-04

- Q: What must the mechanism guarantee? → A: Jobs survive an API restart, run once even with several API instances, retry on failure, and recurring jobs are idempotent.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Delayed jobs (Priority: P1)

A use case schedules work for later, for example "delete this LiveKit room in 5 minutes".

**Why this priority**: 004 FR-014 needs it, and an in-memory timer is lost on restart.

**Independent Test**: Complete a session, restart the API within 5 minutes, and confirm the room is still
deleted about 5 minutes after closing.

**Acceptance Scenarios**:

1. **Given** a use case calls `IJobScheduler.Schedule(job, runAt)` in its unit of work, **When** it saves, **Then** the job is stored in the same transaction.
2. **Given** `runAt` has passed, **Then** exactly one instance runs the job.
3. **Given** the API restarts before `runAt`, **Then** the job still runs after restart.
4. **Given** the job throws, **Then** it is retried with backoff up to its retry limit, then marked Failed and logged.

---

### User Story 2 - Recurring jobs (Priority: P1)

Jobs run on a schedule, such as the digest at 07:00 UTC and cleanup jobs daily.

**Acceptance Scenarios**:

1. **Given** a recurring job with a cron schedule in UTC, **Then** it runs once per occurrence across all instances (distributed lock).
2. **Given** an instance is down at the scheduled time, **Then** another instance runs it; if all were down, the job runs once when one starts, if within its catch-up window (default 1 hour).

---

### User Story 3 - Queued work (Priority: P1)

Items such as pending emails and unscanned files are picked up and processed in batches.

**Acceptance Scenarios**:

1. **Given** Pending rows, **Then** a worker claims a batch with a lease (row lock or `ClaimedUntil`), processes it, and releases or completes each item.
2. **Given** a worker dies mid-batch, **Then** the lease expires and another worker picks the items up.

### Edge Cases

- Clock differences between instances: all times come from the database or `TimeProvider` in UTC.
- A job runs longer than its lock: the lock is renewed while running; on loss the job stops.
- Thousands of due jobs at once: processed in batches with a configurable concurrency.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Application layer MUST expose `IJobScheduler` (delayed jobs) and a way to register recurring jobs; the implementation lives in Infrastructure.
- **FR-002**: Jobs MUST be stored durably in PostgreSQL in the same transaction as the business change that scheduled them.
- **FR-003**: Each job occurrence MUST run at most once at a time and at least once eventually; job handlers MUST be idempotent.
- **FR-004**: Failed jobs MUST retry with exponential backoff up to a per-job limit, then be marked Failed with the error logged.
- **FR-005**: Recurring schedules MUST be defined in UTC.
- **FR-006**: The mechanism MUST work with several API instances behind a load balancer.
- **FR-007**: Job runs MUST be traced and logged through ServiceDefaults (OpenTelemetry), with job type and outcome.
- **FR-008**: Completed job records MUST be deleted after 7 days; Failed after 30.

### Initial jobs

| Job | Kind | Owner spec |
|-----|------|------------|
| Delete LiveKit room and clear presence 5 minutes after close | Delayed | 004 FR-014 |
| Stop recording if still running after close | Delayed | 013 |
| Send pending emails | Queue, every 15 s | 009 |
| Morning digest | Recurring, 07:00 UTC | 011 |
| Delete old notifications and emails | Recurring, daily | 009, 011 |
| Scan pending materials and avatars | Queue, every 30 s | 012, 014 |
| Mark Pending invitations Expired for started courses (safety sweep) | Recurring, hourly | 008 |

## Data & Migrations

- **New or changed data**: tables for jobs and locks, from the library chosen in the plan, or a small custom `ScheduledJobs` table with `Type`, `PayloadJson`, `RunAt`, `Status`, `Attempts`, `ClaimedUntil`, `LastError`.
- **Retention / deletion**: FR-008.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A delayed job runs within 30 seconds of its due time, including after an API restart.
- **SC-002**: With two API instances, no recurring job runs twice for the same occurrence (tested).

## Assumptions

- The plan chooses between a library (e.g. Quartz.NET with the PostgreSQL job store, or Hangfire with PostgreSQL storage) and a small custom hosted service with a Redis or PostgreSQL lock. The requirements above are the same either way.
- No admin dashboard for jobs in this version.
