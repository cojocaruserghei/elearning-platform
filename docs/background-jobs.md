# Background jobs (Hangfire)

Delayed, immediate and recurring jobs run on Hangfire inside each API instance
([spec 015](../specs/015-background-jobs/spec.md)). No extra secret or service is needed: Hangfire uses
the `education-platform-db` connection string and creates its own `hangfire` schema at startup.

## Dashboard

- URL: `http://localhost:5253/hangfire` (the API's `http` launch profile; adjust the port if you run the
  API on another one).
- Development only (`Jobs:Dashboard:Enabled` is `true` in `appsettings.Development.json`), and it answers
  local requests only. Startup fails if it is turned on in any other environment.
- Pages worth knowing: **Servers** (one row per running API instance), **Recurring Jobs**, **Scheduled**,
  **Failed** (with **Requeue**).

## Settings

All settings live in the `Jobs` section of `appsettings.json`. The full list, with ranges, is in
[contracts/configuration.md](../specs/015-background-jobs/contracts/configuration.md).

| Setting | Default | Notes |
|---------|---------|-------|
| `Jobs:Server:Enabled` | `true` | `false` makes the instance API-only |
| `Jobs:Server:WorkerCount` | 4 | Jobs running at once per instance |
| `Jobs:Server:QueuePollInterval`, `Jobs:Server:SchedulePollingInterval` | 5 s | How quickly due jobs start |
| `Jobs:Server:ShutdownTimeout` | 20 s | Grace period for running jobs on shutdown |
| `Jobs:InvisibilityTimeout` | 30 min | A job held by a crashed instance runs again after this |
| `Jobs:DefaultMaxAttempts` | 5 | Attempts before a job is Failed |
| `Jobs:SucceededRetention` / `Jobs:FailedRetention` | 7 d / 30 d | Failed jobs are marked Deleted after 30 days and removed 7 days later |
| `Jobs:Dashboard:Enabled`, `Jobs:Dashboard:Path` | `false`, `/hangfire` | Development only |
| `Jobs:Recurring:<id>` | none | Overrides a recurring job's UTC cron (5 fields) |

## Running a recurring job every minute while testing

Recurring job IDs contain a dot (`jobs.cleanup-failed`), so set the override in
`appsettings.Development.json`, or as an environment variable in PowerShell:

```powershell
[Environment]::SetEnvironmentVariable('Jobs__Recurring__jobs.cleanup-failed', '* * * * *', 'Process')
```

Remove it afterwards with `Remove-Item 'env:Jobs__Recurring__jobs.cleanup-failed'` (an empty value
fails startup) and start the API once more, so the stored schedule goes back to the default.

## Telemetry

Under Aspire (`dotnet run --project src/EducationPlatform.AppHost`), job runs show as `job.run` traces
from the `EducationPlatform.Jobs` source, and the `EducationPlatform.Jobs` meter has `jobs.succeeded`
and `jobs.failed` counters by `job.type`.
