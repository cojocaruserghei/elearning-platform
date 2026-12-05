# Research: Email Delivery

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

Each decision lists what was chosen, why, and what else was considered. Once these were settled, the
Technical Context had no open "NEEDS CLARIFICATION" items.

## R1. Outbox on top of 015

**Decision**: Follow 015 research R3 ("outbox for must-not-lose work"):
- The email is an `OutgoingEmails` row, added to the same `DbContext` as the business change and saved
  by the use case's single `SaveChangesAsync`.
- `IJobScheduler` then enqueues an immediate job, which 015 hands to Hangfire only after the commit.
- A recurring sweep runs every minute and covers a lost hand-over (process stopped, Hangfire storage
  error).

Neither path holds email data in Hangfire: jobs carry no payload (R3), so 015's "IDs only" rule holds.

**Rationale**: It reuses the 015 mechanism as designed, needs no distributed transaction, and the
sweep's one-minute bound keeps SC-001 within 60 seconds even when the hand-over fails.

**Alternatives considered**:
- Enqueue a Hangfire job with the email as its payload: the job would be lost if the hand-over fails,
  and job storage would keep personal data.
- Send inline in the request: blocks requests on SMTP (Clarifications) and isn't transactional.

## R2. `IEmailOutbox` and typed messages

**Decision**:
- **Messages**: Application declares
  `interface IEmailMessage { static abstract string TemplateName { get; } }`. Each email type is a
  sealed record of display values, for example `TestEmail(string RecipientName)`; 008 later adds
  `CourseInvitationEmail(CourseTitle, TeacherName, Link)`.
- **Enqueue**: `Guid IEmailOutbox.Enqueue<TMessage>(TMessage message, EmailRecipient to, EmailOptions? options = null)`,
  which returns the email ID.
  - It serializes the record with System.Text.Json (camelCase) into `ModelJson`.
  - It picks the language (R8) and adds the entity to the context.
  - On the first call in a scope, it calls `IJobScheduler.Enqueue(new SendDueEmailsJob())`.
- **Saving**: nothing is written until the caller saves, so a failed save stores and sends nothing
  (US1 scenario 2).

**Rationale**: Typed records give compile-time checks that every field a template needs is passed, and
let the template set test (SC-003) build a sample for every message type by reflection. The static
abstract member ties each record to its template folder without a string at each call site.

**Alternatives considered**:
- `Enqueue(string template, object model)`, as the spec sketches: untyped, so a misspelled template
  name only fails when it sends.
- One method per email on `IEmailOutbox`: 009 would grow every time another feature adds an email.

## R3. Immediate job and sweep share one processor

**Decision**: `EmailProcessor.ProcessDueAsync(ct)` does all the work:
1. Claim up to `Email:Sending:BatchSize` (default 100) due rows (R6).
2. Open one SMTP connection.
3. For each row: render (R5), send (R4), and record the outcome.

Two callers use it:
- **`SendDueEmailsJob`**: an empty record, the immediate job. Its handler calls the processor once, and
  it is registered with `maxAttempts: 1` because retries live on the row (R4).
- **`SweepDueEmails`**: an `IRecurringJob` with cron `* * * * *` and ID `email.sweep`. It calls the
  processor until a run claims nothing or the per-minute cap is used up (R7). It also recovers stuck
  rows (R6).

Several immediate jobs from busy saves may run at once. Each claims different rows, so that's safe.

**Rationale**: One code path covers both. No job payload means no personal data in Hangfire, and
re-running a job is harmless: it finds nothing due.

**Alternatives considered**: one job per email with its ID. Thousands of digest emails at 07:00 would
mean thousands of Hangfire jobs, each opening its own SMTP connection.

## R4. Retries and error classification (FR-003)

**Decision**: Each attempt increments `Attempts` and sets `LastAttemptAt`. Afterwards:

| Outcome | Classification | New state |
|---------|----------------|-----------|
| Sent | — | `Sent`, `SentAt = now`, `ModelJson` cleared |
| `SmtpCommandException` with a 5xx status (mailbox unavailable, rejected) | permanent | `Failed` at once (Edge Cases) |
| Template not found, render or JSON error | permanent | `Failed` at once (Edge Cases) |
| 4xx, connect, socket, timeout, TLS, protocol or authentication errors | transient | `Pending`, `NextAttemptAt = now + delay[Attempts]` |
| Transient on the 5th attempt | — | `Failed` |

- **Delays**: 1, 5, 15 and 60 minutes, configurable as `Email:Sending:RetryDelays`, with
  `MaxAttempts = 5` (US1 scenario 4).
- **Recording**: `LastError` stores the exception type and the SMTP status code. It never stores the
  recipient or the server's full reply, which can quote the address.
- **Failed emails** are logged at Error with the email ID and template name.
- **Connection failures**: if the connection or login fails, the whole claimed batch counts as a
  transient failure.

**Rationale**:
- The row owns its schedule, so the spec's exact delays apply. Hangfire's growing delay doesn't, and
  Hangfire would retry a whole batch.
- A wrong password or a down server is fixed by an operator, so retrying is right.
- A 5xx answer to one recipient won't improve.

**Alternatives considered**: letting Hangfire retry each email. That only works with one job per
email (rejected in R3), and its delays don't match.

## R5. Templates: Liquid with Fluid

**Decision**:
- **Engine**: `Fluid.Core`, with `TemplateOptions` set to `HtmlEncoder.Default`, so every `{{ value }}`
  in the HTML body is encoded unless a template opts out. The text and subject renders use
  `NullEncoder`.
- **Files**: per message type, `Templates/<TemplateName>/<lang>.subject.liquid`, `<lang>.html.liquid`
  and `<lang>.txt.liquid`, plus a shared `_layout.<lang>.html.liquid` and `_layout.<lang>.txt.liquid`.
  They are embedded resources, parsed once and cached.
- **Model**: the record's JSON is parsed back into a model object. Only the model's members are
  visible to the template.
- **Missing files**: `EmailTemplateCatalog` maps each `IEmailMessage` type to its files at startup and
  fails startup if a file is missing, so a broken deployment never starts sending.
- **Test**: `EmailTemplateSetTests` finds every `IEmailMessage` type by reflection and checks, for en,
  ro and ru, that all three files exist, that each renders with a sample model, that the subject is one
  line, and that HTML in a model value comes out encoded (SC-003, FR-005).

**Rationale**:
- Liquid templates are readable by non-developers and keep the text in files that translators can edit.
- Fluid is sandboxed: no reflection over arbitrary objects and no code execution. It is fast and
  MIT-licensed.
- Encoding by default meets FR-005 without relying on each template author.

**Alternatives considered**:
- Razor templates (RazorLight, or `HtmlRenderer`): `HtmlRenderer` needs ASP.NET Components in
  Infrastructure, which Principle I forbids, and RazorLight is unmaintained.
- Scriban: similar to Fluid, but no built-in HTML encoder option.
- C# string interpolation with resx: encoding is manual and easy to forget.

## R6. Claiming: at most one send (FR-004, SC-002)

**Decision**:
- **Claim**: one SQL statement in `OutgoingEmailStore.ClaimDueAsync`:

  ```sql
  UPDATE "OutgoingEmails" SET "Status" = 2 /* Sending */, "LockedUntil" = @lockedUntil
  WHERE "Id" IN (
    SELECT "Id" FROM "OutgoingEmails"
    WHERE "Status" = 1 /* Pending */ AND "NextAttemptAt" <= @now
    ORDER BY "NextAttemptAt" LIMIT @batch
    FOR UPDATE SKIP LOCKED)
  RETURNING *;
  ```

- **Lock length**: `LockedUntil = now + Email:Sending:ClaimTimeout` (default 5 minutes).
- **Outcome**: each outcome is written with a conditional update (`WHERE "Id" = @id AND "Status" = 2`).
- **Stuck rows**: a row still `Sending` after `LockedUntil` belonged to an instance that stopped
  mid-send. The sweep marks it `Failed` with `LastError = "Interrupted; outcome unknown"`, and does
  **not** retry it.

**Rationale**:
- `SKIP LOCKED` lets two instances claim disjoint batches without waiting, and the status change
  commits before any SMTP traffic.
- The SMTP server may already have accepted a row that was interrupted mid-send, so re-sending could
  break "at most once". Failing it visibly is the safe reading of FR-004.
- Such crashes are rare, and the log line names the email.

**Alternatives considered**:
- Reset stuck rows to Pending: at least once, which breaks FR-004.
- Advisory locks per email: more round trips, and the same crash question remains.
- A single sender instance: loses throughput and needs leader election.

## R7. Batches and rate limit

**Decision**:
- **Batch**: `Email:Sending:BatchSize` (default 100).
- **Cap**: `Email:Sending:MaxPerMinute` (default 600). Before claiming, the processor counts rows with
  `LastAttemptAt` in the last 60 seconds, across all instances, using the `(Status, LastAttemptAt)`
  index. It claims at most `MaxPerMinute − count`, and nothing when the cap is reached.
- **Leftovers**: whatever is left waits for the next sweep, at most a minute later.

**Rationale**: The database is the one place all instances share, and an approximate cap is enough to
stay under a provider's limit.

**Alternatives considered**: an in-process limiter per instance. The cap would multiply with the
number of instances.

## R8. Language (US2)

**Decision**:
- **Choosing**: `EmailOptions.Language` is set by the caller. `EmailLanguages.Normalize` maps it to
  `en`, `ro` or `ru` (`ro-MD` → `ro`), and anything else to `en`.
- **Before 014**: there is no stored preferred language yet, so:
  - callers for registered users pass nothing and get English
  - 008 passes the teacher's chosen language for email invitations (US2 scenario 2)
- **After 014**: 014 adds an `IUserLanguageProvider`, and the outbox looks it up when the caller passes
  none. That is one extra branch in `EfEmailOutbox`, recorded as a 014 task.
- **Storage**: the resolved language is stored on the row, so a later language change doesn't alter an
  email that is already queued.

**Rationale**: It meets US2's fallback rule today and leaves one clear place for 014.

## R9. Personal data and secrets in the outbox

**Decision**:
- `ToAddress` and `ModelJson` are personal data. Logs and telemetry use only the email ID and template
  name.
- When a row reaches `Sent` or `Failed`, `ModelJson` is set to `null`, so a link with a secret (008's
  invitation token) stays in the database only until delivery.
- FR-008 cleanup deletes the whole row 30 days after `LastAttemptAt` (`Email:Retention`), in a daily
  recurring job (`email.cleanup`, `30 3 * * *`).

**Rationale**:
- 008 stores token hashes only (008 R2). Keeping the plain link in the outbox for 30 days would undo
  that.
- After sending, a row is needed only for the history (status, attempts, error).

**Alternatives considered**: encrypting `ModelJson` with Data Protection. That needs key management,
and clearing the field does the job.

## R10. Unsubscribe header (FR-006)

**Decision**:
- **Input**: `EmailOptions.UnsubscribeUrl` (absolute), stored on the row.
- **When set**, the sender adds two headers, and the layout shows a footer link (translated "Stop these
  emails"):
  - `List-Unsubscribe: <url>`
  - `List-Unsubscribe-Post: List-Unsubscribe=One-Click` (RFC 8058)
- **Split with 011**: 011 decides which emails are optional and builds the signed URL (011 FR-006).
  009 only carries it.

**Rationale**: It keeps the HMAC secret and the preference logic in 011, where the spec puts them.

## R11. Development-only test email

**Decision**:
- **Endpoint**: `POST /api/dev/test-email` with `{ "to": "…", "language": "ro" }`, `AdminOnly`,
  registered only when `IHostEnvironment.IsDevelopment()`.
- **Handler**: it sends `QueueTestEmailCommand`, which calls `IEmailOutbox.Enqueue(new TestEmail(...))`
  and saves.
- **Response**: 202 with the email ID.

**Rationale**: 009 has no business email until 008 or 011, and the US1 and US3 checks ("see it in
Mailpit") need something to send. Limiting the endpoint to Development and to Admins keeps it out of
any real surface. It's the one recorded deviation from "No HTTP endpoints".

**Alternatives considered**: only the integration test against a Mailpit container. That proves the
code, but not the local setup a developer uses.

## R12. Tests

**Decision**:
- **Unit tests**:
  - `EfEmailOutbox`: one job per scope, language normalization, JSON shape
  - `EmailProcessor`: each R4 row, with a fake `IEmailSender` and a fake store
  - retry delays
  - the renderer, including encoding
  - the template set
  - settings validation
  - `SmtpEmailSender` error classification, using MailKit exception instances
- **Integration tests** (Testcontainers PostgreSQL, plus a generic `axllent/mailpit` container):
  - a use-case-style save stores the row; a failing save stores nothing
  - two `EmailProcessor` instances on 200 Pending rows: each row is sent exactly once (a counting fake
    sender), and none stays `Sending` (SC-002)
  - stuck-row recovery
  - cleanup deletes only rows past retention
  - `SmtpEmailSender` delivers to Mailpit, checked through Mailpit's HTTP API: the subject, both body
    parts, and the `List-Unsubscribe` header when set

**Rationale**: SC-002 asks for a test with two instances. Two processors racing on one database tests
the same claim logic without starting two hosts.

## R13. Settings and local setup (FR-007, US3)

**Decision**:
- **Section**: `Email`, bound to `EmailSettings` and validated on start:
  - `Smtp`: `Host`, `Port`, `UserName`, `Password`, `Security` (`None`, `StartTls`, `SslOnConnect`,
    `Auto`)
  - `From`: `Address`, `Name`
  - `PublicBaseUrl`: the frontend origin for absolute links
  - `Sending`: `BatchSize`, `MaxPerMinute`, `MaxAttempts`, `RetryDelays`, `ClaimTimeout`
  - `Retention`
- **Secrets**: none are in `appsettings.json`. Production sets `Email__Smtp__Password` and the others
  through environment variables or user secrets.
- **Development** (`appsettings.Development.json`): `localhost:1025`, `Security = None`, From
  `no-reply@education-platform.local`, `PublicBaseUrl = http://localhost:5173`.
- **Startup**: it fails when `Smtp:Host` or `From:Address` is missing outside Development.
- **Mailpit** in `compose.yaml`: `axllent/mailpit`, ports `127.0.0.1:1025` (SMTP) and
  `127.0.0.1:8025` (UI), with no volume because mail is disposable.
- **AppHost**: `AddExternalService("mailpit", "http://localhost:8025")`, matching how the AppHost
  already lists PostgreSQL, Redis and LiveKit, so the dashboard links to the UI.
- **Docs**: `docs/email.md` describes the settings, Mailpit and the test endpoint.

**Rationale**: It follows the existing pattern: compose runs the services, and the AppHost lists them
as external services.

**Alternatives considered**: `AddContainer` in the AppHost. The AppHost doesn't own containers today,
and mixing the two would start Mailpit twice.
