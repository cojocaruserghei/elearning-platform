# Data Model: Background Jobs

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md)

This feature adds **no EF Core entities and no migration**. Job storage belongs to Hangfire
([research R2](./research.md)).

## Hangfire schema

`Hangfire.PostgreSql` creates and upgrades these tables in schema `hangfire` of the
`education-platform-db` database on startup. The project reads them only through Hangfire's APIs and
the dashboard, never through EF or raw SQL.

| Table | Holds |
|-------|-------|
| `job` | One row per job: dispatcher type and method, arguments as JSON, current state, created and expire times |
| `state` | State history per job (Enqueued, Scheduled, Processing, Succeeded, Failed, Deleted), with the exception text for Failed |
| `jobparameter` | Per-job values such as `RetryCount` and `CurrentCulture` |
| `jobqueue` | Jobs waiting in a queue and which server fetched them |
| `set`, `hash`, `list`, `counter` | Scheduled-job set, recurring job definitions, statistics |
| `lock` | Distributed locks (recurring scheduler, `DisableConcurrentExecution`) |
| `server` | Running Hangfire servers and their heartbeats |
| `schema` | Hangfire schema version |

EF's model must not map any of these tables, and `dotnet ef migrations add` must produce no changes for
this feature.

## Job states

```text
Schedule(runAt) ──► Scheduled ──(due)──► Enqueued ──► Processing ──► Succeeded ──(7 d)──► expired
Enqueue()  ───────────────────────────►  Enqueued       │
                                                        ├─(throws, attempts left)──► Scheduled (retry delay)
                                                        ├─(throws, no attempts left)──► Failed ──(cleanup, 30 d)──► Deleted ──(7 d)──► expired
                                                        └─(server dies)──► visible again after InvisibilityTimeout ──► Processing
```

Recurring job occurrences follow the same path from `Enqueued`, with no retries; on failure they go
straight to `Deleted` (research R5).

## Job payloads

Each job is a `record` implementing `IJob`, serialized by Hangfire as JSON.

| Rule | Why |
|------|-----|
| Only IDs and simple values (Guid, int, enum, DateTimeOffset) | The `hangfire` tables and dashboard must not hold personal data (emails, names) or secrets |
| The handler reloads current data by ID | The payload may be minutes or days old |
| Type name and namespace are part of the stored data | Renaming a payload or moving it breaks stored jobs (spec Edge Cases) |

First payload:

| Payload | Fields | Handler |
|---------|--------|---------|
| `DeleteClassroomRoomJob` | `Guid ClassroomId` | `DeleteClassroomRoomJobHandler` |

## Outbox tables (owned by other specs)

Work that must not be lost between commit and hand-over (research R3) is stored in the feature's own
EF table in the same transaction, with a status column, and swept by a recurring job:

| Table | Spec | Immediate job | Sweep |
|-------|------|---------------|-------|
| `OutgoingEmails` | 009 | send one email | every minute |
| material and avatar scan status | 012, 014 | scan one file | every minute |

Each row has at least `Status` (`Pending`, `Processing`, `Done`, `Failed`), `Attempts` and `ClaimedAt`.
A handler claims a row with one conditional update before working on it: `Pending` → `Processing`, or
a `Processing` row whose `ClaimedAt` is older than the longest run (its worker crashed) →
`Processing` again, setting `ClaimedAt` and incrementing `Attempts`. It works on the row only if the
update changed exactly one row, so the immediate job and the sweep never process the same row at once.
A feature may use its own name for `Processing` (for example `Sending`), with the same rules. The
full pattern is in [contracts/job-scheduler.md](./contracts/job-scheduler.md#outbox-and-sweep-work-that-must-not-be-lost).

## Retention

| Data | Kept | Mechanism |
|------|------|-----------|
| Succeeded and Deleted jobs | 7 days | Hangfire `JobExpirationTimeout` |
| Failed jobs | 30 days, then Deleted (+7 days) | Recurring `jobs.cleanup-failed` |
| Recurring job definitions | While registered | Removed at startup when no longer registered |
