# Contract: Configuration

Section `Jobs` in `appsettings.json`, bound to `JobsOptions` and validated on start
(`IValidateOptions<JobsOptions>`, the same pattern as `LiveKitOptions`).

```json
{
  "Jobs": {
    "Enabled": true,
    "PollingInterval": "00:00:05",
    "BatchSize": 20,
    "MaxConcurrency": 4,
    "LeaseDuration": "00:05:00",
    "PlannerInterval": "00:00:15",
    "DefaultCatchUpWindow": "01:00:00",
    "RetryBaseDelay": "00:00:30",
    "RetryMaxDelay": "01:00:00",
    "SucceededRetention": "7.00:00:00",
    "FailedRetention": "30.00:00:00"
  }
}
```

| Key | Default | Allowed | Meaning |
|-----|---------|---------|---------|
| `Enabled` | `true` | bool | `false` stops the worker and planner on this instance (scheduling still works). Lets an instance be API-only. |
| `PollingInterval` | 5 s | 1 s – 1 min | How often the worker looks for due jobs when idle. Bounds SC-001 (≤ 30 s). |
| `BatchSize` | 20 | 1 – 500 | Rows claimed per poll. |
| `MaxConcurrency` | 4 | 1 – 64 | Handlers running at once per instance. |
| `LeaseDuration` | 5 min | 30 s – 1 h | Lease length; renewed every third of it. |
| `PlannerInterval` | 15 s | 1 s – 5 min | How often recurring occurrences are inserted. Must be ≤ the shortest recurring interval used. |
| `DefaultCatchUpWindow` | 1 h | 0 – 24 h | Missed occurrences older than this are skipped. |
| `RetryBaseDelay` / `RetryMaxDelay` | 30 s / 1 h | base ≤ max | Backoff (research R5). |
| `SucceededRetention` / `FailedRetention` | 7 d / 30 d | ≥ 1 d | Cleanup (FR-008). |

Tests override these through `IOptions` and `FakeTimeProvider`; no environment variables are needed.
The section has no secrets and goes into `appsettings.json` with the defaults above.
