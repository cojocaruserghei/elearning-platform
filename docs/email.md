# Email delivery

The API sends email through an outbox ([spec 009](../specs/009-email-delivery/spec.md)). A use case
calls `IEmailOutbox.Enqueue` before its own save, so the email is stored in the `OutgoingEmails` table in
the same transaction. A background job then renders the email in the recipient's language (en, ro or
ru) and hands it to the SMTP server, at most once, with retries. How to add a new email type is in
[contracts/email-outbox.md](../specs/009-email-delivery/contracts/email-outbox.md).

## Email types

| Template | Sent by | Optional |
|----------|---------|----------|
| `TestEmail` | Admin test endpoint, Development only | No |
| `SessionScheduled`, `SessionRescheduled`, `SessionCancelled`, `DailyDigest` | Notifications ([notifications.md](notifications.md)) | Yes |
| `CourseInvitation` | Course invitations ([spec 008](../specs/008-course-invitations/spec.md)) | No |

A `CourseInvitation` email holds the plain invitation link in its stored model until it is Sent or
Failed; after that the model is cleared, so only the token hash is kept (008 FR-007).

## Mailpit (local mail catcher)

`docker compose up -d` starts Mailpit with the other local services. Nothing leaves your machine.

- Web UI: `http://localhost:8025`. Every email the API sends in Development shows up here.
- SMTP: `localhost:1025`, with no TLS and no login. `appsettings.Development.json` already points at it.
- Under Aspire, the dashboard lists `mailpit` with a link to the UI.
- Caught mail isn't kept: the container has no volume.

## Sending a test email

In Development only, an Admin can queue a test email:

```powershell
$token = '<an Admin access token>'
Invoke-RestMethod -Method Post -Uri http://localhost:5253/api/dev/test-email `
  -Headers @{ Authorization = "Bearer $token" } -ContentType 'application/json' `
  -Body '{ "to": "someone@example.com", "language": "ro" }'
```

The answer is `202` with `{ "emailId": "..." }`. `language` is optional, and anything other than `ro` or
`ru` gives English. The route doesn't exist in any other environment (404). It's also in Swagger at
`http://localhost:5253/swagger`.

## Settings

All settings live in the `Email` section and are checked when the API starts. The full list is in
[contracts/configuration.md](../specs/009-email-delivery/contracts/configuration.md).

| Setting | Default | Notes |
|---------|---------|-------|
| `Email:Smtp:Host` | none | Required outside Development |
| `Email:Smtp:Port` | 587 | |
| `Email:Smtp:Security` | `Auto` | `None`, `StartTls`, `SslOnConnect` or `Auto`. `None` is refused outside Development |
| `Email:Smtp:UserName`, `Email:Smtp:Password` | none | User secrets or environment variables only, never `appsettings*.json` |
| `Email:From:Address` | none | Required outside Development |
| `Email:From:Name` | `Education Platform` | At most 100 characters |
| `Email:PublicBaseUrl` | none | Required. The frontend origin used to build links in emails |
| `Email:Sending:BatchSize` | 100 | Emails claimed per run |
| `Email:Sending:MaxPerMinute` | 600 | Attempts per minute across all API instances |
| `Email:Sending:MaxAttempts` | 5 | Attempts before an email is Failed |
| `Email:Sending:RetryDelays` | 1, 5, 15, 60 min | Delay after each failed attempt |
| `Email:Sending:ClaimTimeout` | 5 min | An email still Sending after this is marked Failed, never sent twice |
| `Email:Retention` | 30 days | Sent and Failed emails are deleted after this |

Outside Development, set the values as environment variables (`Email__Smtp__Host`,
`Email__Smtp__Password`, ...) or with user secrets. `.env.example` lists the names.

## Recurring jobs

| ID | Default cron (UTC) | What it does |
|----|--------------------|--------------|
| `email.sweep` | `* * * * *` | Sends due emails, including retries and any whose immediate job was lost; marks emails stuck in Sending as Failed |
| `email.cleanup` | `30 3 * * *` | Deletes Sent and Failed emails past `Email:Retention` |

`email.sweep` already runs every minute. To run `email.cleanup` every minute while testing, override its
cron as described in [background-jobs.md](background-jobs.md#running-a-recurring-job-every-minute-while-testing):

```powershell
[Environment]::SetEnvironmentVariable('Jobs__Recurring__email.cleanup', '* * * * *', 'Process')
```

## When an email fails

- A temporary problem (the server is down, a 4xx reply, a timeout) is retried after 1, 5, 15 and 60
  minutes. Each retry logs a Warning.
- A permanent rejection (a 5xx reply) or a template error fails the email at once.
- A Failed email logs an Error with the email ID and template name only, never the address or content.
  Find the row with `SELECT * FROM "OutgoingEmails" WHERE "Id" = '<id>'`. `LastError` holds the
  exception type and SMTP status code.
- There's no requeue yet: queue the email again from its use case.

## Telemetry

The `EducationPlatform.Email` meter has `email.sent`, `email.retried` and `email.failed` counters, each
tagged with `template`. Under Aspire they show on the API's Metrics page.
