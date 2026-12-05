# Contract: Email Configuration and Local Services

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md)

This is the hand-off between Backend (the `Email` settings) and Platform (compose, AppHost,
`.env.example`, docs), per AGENTS.md.

## `Email` section (`EmailSettings`, validated on start)

| Key | Type | Default | Rules |
|-----|------|---------|-------|
| `Email:Smtp:Host` | string | — | Required outside Development |
| `Email:Smtp:Port` | int | 587 | 1–65535 |
| `Email:Smtp:Security` | enum | `Auto` | `None`, `StartTls`, `SslOnConnect`, `Auto` |
| `Email:Smtp:UserName` | string | — | Optional; secret store only |
| `Email:Smtp:Password` | string | — | Optional; **secret store only, never in appsettings** (FR-007) |
| `Email:From:Address` | string | — | Required outside Development; a valid address |
| `Email:From:Name` | string | `Education Platform` | At most 100 characters |
| `Email:PublicBaseUrl` | URL | — | Required; absolute http or https; the frontend origin used to build links |
| `Email:Sending:BatchSize` | int | 100 | 1–1000 |
| `Email:Sending:MaxPerMinute` | int | 600 | 1–100000; all instances together (research R7) |
| `Email:Sending:MaxAttempts` | int | 5 | 1–10 |
| `Email:Sending:RetryDelays` | TimeSpan[] | `00:01:00`, `00:05:00`, `00:15:00`, `01:00:00` | At least `MaxAttempts − 1` entries, each positive |
| `Email:Sending:ClaimTimeout` | TimeSpan | `00:05:00` | 1–60 minutes |
| `Email:Retention` | TimeSpan | `30.00:00:00` | At least 1 day (FR-008) |

Recurring job IDs, with cron overridable through 015's `Jobs:Recurring:<id>`:

| ID | Default cron (UTC) | Job |
|----|--------------------|-----|
| `email.sweep` | `* * * * *` | Send due emails missed by the immediate job; recover stuck rows (research R3, R6) |
| `email.cleanup` | `30 3 * * *` | Delete Sent and Failed rows past retention (FR-008) |

### Development (`src/EducationPlatform.Api/appsettings.Development.json`)

```json
"Email": {
  "Smtp": { "Host": "localhost", "Port": 1025, "Security": "None" },
  "From": { "Address": "no-reply@education-platform.local" },
  "PublicBaseUrl": "http://localhost:5173"
}
```

### Production

Set each value with an environment variable (`Email__Smtp__Host`, `Email__Smtp__Password`, …) or with
user secrets. `.env.example` lists the variable names with empty values.

## Platform changes

### `compose.yaml`

```yaml
  mailpit:
    image: axllent/mailpit:latest
    container_name: education-platform-mailpit
    restart: unless-stopped
    ports:
      - "127.0.0.1:1025:1025"   # SMTP
      - "127.0.0.1:8025:8025"   # Web UI and API
```

No volume: caught mail is disposable.

### AppHost (`src/EducationPlatform.AppHost/AppHost.cs`)

`builder.AddExternalService("mailpit", "http://localhost:8025");`, next to the existing external
services, so the Aspire dashboard links to Mailpit's UI.

### `docs/email.md` (new)

It covers:
- the settings table above
- opening Mailpit at `http://localhost:8025`
- the Development test endpoint (`POST /api/dev/test-email`)
- how to run the sweep every minute while testing (015 `Jobs:Recurring`)
- what an operator sees when an email fails (an Error log with the email ID)
