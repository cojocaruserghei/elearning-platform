# Contract: Configuration

Section `Jobs` in `appsettings.json`, bound to `JobsOptions` and validated on start
(`IValidateOptions<JobsOptions>`, the same pattern as `LiveKitOptions`). Hangfire storage uses the
existing `education-platform-db` connection string; nothing new is secret.

```json
{
  "Jobs": {
    "Schema": "hangfire",
    "PrepareSchemaIfNecessary": true,
    "Server": {
      "Enabled": true,
      "WorkerCount": 4,
      "QueuePollInterval": "00:00:05",
      "SchedulePollingInterval": "00:00:05",
      "ShutdownTimeout": "00:00:20"
    },
    "InvisibilityTimeout": "00:30:00",
    "DefaultMaxAttempts": 5,
    "SucceededRetention": "7.00:00:00",
    "FailedRetention": "30.00:00:00",
    "Dashboard": {
      "Enabled": false,
      "Path": "/hangfire"
    },
    "Recurring": {}
  }
}
```

`appsettings.Development.json` sets `Jobs:Dashboard:Enabled` to `true`.

| Key | Default | Allowed | Meaning |
|-----|---------|---------|---------|
| `Schema` | `hangfire` | not `public` | PostgreSQL schema for Hangfire tables (research R2) |
| `PrepareSchemaIfNecessary` | `true` | bool | Create or upgrade Hangfire tables on start |
| `Server:Enabled` | `true` | bool | `false` makes this instance API-only; scheduling still works |
| `Server:WorkerCount` | 4 | 1 – 64 | Jobs running at once per instance |
| `Server:QueuePollInterval` | 5 s | 1 s – 1 min | How often workers look for enqueued jobs. Bounds SC-001 |
| `Server:SchedulePollingInterval` | 5 s | 1 s – 1 min | How often due scheduled jobs are moved to the queue. Bounds SC-001 |
| `Server:ShutdownTimeout` | 20 s | 1 s – 5 min | Grace period for running jobs on normal shutdown |
| `InvisibilityTimeout` | 30 min | 1 min – 24 h | After this, a job fetched by a dead instance runs again. Longer than any job |
| `DefaultMaxAttempts` | 5 | 1 – 20 | Attempts when `AddJob` doesn't set one |
| `SucceededRetention` | 7 d | ≥ 1 d | Hangfire `JobExpirationTimeout` (FR-008) |
| `FailedRetention` | 30 d | ≥ 1 d | Age at which `jobs.cleanup-failed` marks Failed jobs Deleted; they are removed `SucceededRetention` later (FR-008) |
| `Dashboard:Enabled` | `false` | bool | Turns on the dashboard, local requests only (FR-010, research R9) |
| `Dashboard:Path` | `/hangfire` | starts with `/` | Dashboard URL path |
| `Recurring:<id>` | none | 5-part cron, minute granularity | Overrides the cron of the recurring job with that ID (for example `"Recurring": { "jobs.cleanup-failed": "* * * * *" }` while testing). An unknown ID fails startup |

The validator rejects `Dashboard:Enabled = true` outside the Development environment until the Admin
filter exists (FR-010).

Integration tests set these through in-memory configuration; no environment variables are needed.
The recovery tests (`RecoveryTests`) need an `InvisibilityTimeout` of a few seconds, below the 1-minute
minimum, so their test host removes the options validator. The minimum still applies everywhere else.
