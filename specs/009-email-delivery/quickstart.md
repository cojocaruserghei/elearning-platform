# Quickstart: Email Delivery

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Contracts**: [contracts/email-outbox.md](./contracts/email-outbox.md), [contracts/configuration.md](./contracts/configuration.md)

A run guide that proves the feature works end to end. Use test accounts from your user secrets or seed
data, and never paste credentials or SMTP passwords into the spec or logs.

## 1. Prerequisites

- Docker running `compose.yaml`, including the new `mailpit` service: `docker compose up -d`
- Mailpit UI open at `http://localhost:8025`
- The `AddOutgoingEmails` migration applied: `dotnet ef database update --project
  src/EducationPlatform.Infrastructure --startup-project src/EducationPlatform.Api`
- An Admin test account

## 2. Automated checks

From the repository root:

```powershell
dotnet format EducationPlatform.slnx --verify-no-changes
dotnet build EducationPlatform.slnx
dotnet test tests/EducationPlatform.UnitTests/EducationPlatform.UnitTests.csproj
dotnet test tests/EducationPlatform.ArchitectureTests/EducationPlatform.ArchitectureTests.csproj
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj
```

Expected: everything passes, including:
- the template set test (SC-003)
- the two-processor claim test (SC-002)
- the same-transaction test
- the real send to a Mailpit container

## 3. Send and read (US1, US3, SC-001)

1. Start the API (`dotnet run --project src/EducationPlatform.Api --launch-profile http`).
2. As Admin, `POST http://localhost:5253/api/dev/test-email` with `{ "to": "test@example.com" }` →
   202 with an `emailId`.
3. Within a few seconds, Mailpit shows the email:
   - From `no-reply@education-platform.local`
   - an English subject
   - an HTML part and a text part
4. In PostgreSQL, the `OutgoingEmails` row is `Status = 3` (Sent), with `SentAt` set and `ModelJson`
   null (research R9).
5. Repeat with `"language": "ro"` and `"ru"`: the Romanian and Russian template, and the same layout.
   With `"language": "de"`: English.

## 4. Retries and failures (US1 scenario 4, Edge Cases)

1. Stop Mailpit (`docker compose stop mailpit`) and queue a test email.
2. Expected: the row goes back to Pending with `Attempts = 1`, `NextAttemptAt` about 1 minute later,
   and `LastError` naming a connection error with no address. An Error log carries the email ID only.
3. Start Mailpit again. The sweep sends it on its next run after `NextAttemptAt`.
4. To check the full schedule quickly, set `Email:Sending:RetryDelays` to seconds in
   `appsettings.Development.json`, keep Mailpit stopped, and watch the 5 attempts end in `Failed`.
5. **Permanent failure**: a Mailpit started with `--smtp-require-tls` or a reject rule, or the unit
   tests' 5xx case → Failed after one attempt.

## 5. Lost hand-over and stuck rows (FR-002, research R6)

1. Insert a Pending row directly, with no job queued. The `email.sweep` job sends it within a minute.
   Watch the Recurring Jobs page in the Hangfire dashboard, `/hangfire`.
2. Set a row to `Status = 2` with `LockedUntil` in the past. The next sweep marks it `Failed` with
   "Interrupted; outcome unknown", and it is not sent.

## 6. Two instances (SC-002)

Run a second API instance on another port (`--urls http://localhost:5254`). Queue 200 test emails
with a small script against the dev endpoint. Mailpit shows exactly 200 messages, and no row stays in
Sending.

## 7. Retention (FR-008)

Set `LastAttemptAt` on a Sent row to 31 days ago and trigger `email.cleanup` from the dashboard. The
row is deleted, and Pending rows and recent rows stay.

## 8. Configuration safety (FR-007)

1. `git grep -n "Smtp" -- "*.json"` shows no password or user name.
2. Start the API with `ASPNETCORE_ENVIRONMENT=Production` and no `Email__Smtp__Host` → startup fails
   with a validation message naming the missing key.
3. In Production, `POST /api/dev/test-email` → 404.
