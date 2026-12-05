# Data Model: Email Delivery

**Feature**: [spec.md](./spec.md) | **Plan**: [plan.md](./plan.md) | **Date**: 2026-12-05

## OutgoingEmail (new, Infrastructure persistence: `Infrastructure/Email/OutgoingEmail.cs`)

This is not a Domain entity. It belongs to the email infrastructure, like Hangfire's tables (plan,
Constitution Check II). It follows the same style all the same: sealed, `private set`, a factory, and
methods for each change.

| Field | Type | Rules |
|-------|------|-------|
| `Id` | `Guid` | Primary key; `Guid.CreateVersion7` |
| `Template` | `string` | Required; at most 100 characters; the message type's `TemplateName` |
| `ToAddress` | `string` | Required; at most 256 characters; trimmed. Personal data |
| `ToName` | `string?` | At most 200 characters. Personal data |
| `Language` | `string` | Required; `en`, `ro` or `ru` (research R8) |
| `ModelJson` | `string?` (`jsonb`) | Required while Pending or Sending; set to `null` on Sent or Failed (research R9) |
| `UnsubscribeUrl` | `string?` | At most 2048 characters; absolute URL (research R10) |
| `Status` | `OutgoingEmailStatus` | Stored as `int` |
| `Attempts` | `int` | 0–`MaxAttempts`; increased when a claimed send finishes |
| `NextAttemptAt` | `DateTimeOffset` | When it's due; `CreatedAt` at first |
| `LockedUntil` | `DateTimeOffset?` | Set while `Sending` (research R6) |
| `LastAttemptAt` | `DateTimeOffset?` | Drives the rate cap (R7) and retention (FR-008) |
| `LastError` | `string?` | At most 500 characters; exception type and SMTP status code only, never the address or full reply (research R4) |
| `CreatedAt` | `DateTimeOffset` | Required |
| `SentAt` | `DateTimeOffset?` | Set on Sent |

**Factory**: `Create(template, to, toName, language, modelJson, unsubscribeUrl, now)`. It throws
`ArgumentException` on a blank template, address or model, or a language other than en, ro or ru.

**Methods**:
- `MarkSent(now)`
- `MarkFailed(error, now)`
- `ScheduleRetry(error, nextAttemptAt, now)`
- `MarkInterrupted(now)`, for the stuck-row recovery in research R6

The claim itself is a set-based SQL update in `OutgoingEmailStore` (research R6), not an entity
method.

### OutgoingEmailStatus

`Pending = 1`, `Sending = 2`, `Sent = 3`, `Failed = 4`.

The spec lists Pending, Sent and Failed. `Sending` is added to mark a claimed row (research R6, plan
Complexity Tracking).

### Table and indexes (`OutgoingEmails`, migration `AddOutgoingEmails`)

| Index | Columns | Purpose |
|-------|---------|---------|
| `IX_OutgoingEmails_Status_NextAttemptAt` | `Status, NextAttemptAt` | Claim due Pending rows (spec Data & Migrations) |
| `IX_OutgoingEmails_LastAttemptAt` | `LastAttemptAt` | Rate cap count (R7) and cleanup (FR-008) |
| `IX_OutgoingEmails_Status_LockedUntil` | `Status, LockedUntil` (filter `"Status" = 2`) | Find stuck Sending rows (R6) |

Existing data: none. Retention: Sent and Failed rows are deleted 30 days after `LastAttemptAt`.

## State transitions

```text
              claim (SKIP LOCKED)
 Pending ─────────────────────────▶ Sending ──sent──────────────────▶ Sent
    ▲                                  │
    │      transient, attempts < max   │
    └──────────────────────────────────┤
                                       ├──permanent, or attempts = max──▶ Failed
                                       └──LockedUntil passed (sweep)────▶ Failed ("Interrupted; outcome unknown")
```

Sent and Failed are final. Nothing in 009 moves a row out of them. An admin requeue is out of scope.

## Retry schedule (research R4)

| Attempt that failed | Next attempt after |
|---------------------|--------------------|
| 1 | 1 minute |
| 2 | 5 minutes |
| 3 | 15 minutes |
| 4 | 60 minutes |
| 5 | none: Failed |

The delays come from `Email:Sending:RetryDelays`, and the limit from `Email:Sending:MaxAttempts`
(default 5). The settings validator requires `RetryDelays.Count >= MaxAttempts - 1`.

## Application contract types (`Application/Common/Email`)

| Type | Shape | Notes |
|------|-------|-------|
| `IEmailMessage` | `static abstract string TemplateName { get; }` | Marker for message records |
| `EmailRecipient` | `record(string Address, string? DisplayName = null)` | Address trimmed; validated by the outbox |
| `EmailOptions` | `record(string? Language = null, Uri? UnsubscribeUrl = null)` | Research R8, R10 |
| `EmailLanguages` | `En`, `Ro`, `Ru`, `All`, `Normalize(string?)` | Fallback `en` |
| `TestEmail` | `record(string RecipientName) : IEmailMessage`, `TemplateName = "TestEmail"` | Research R11 |

Message records hold only display values (strings, numbers, dates, absolute URLs). They never hold
entities, IDs needed for lookups, or HTML. Templates encode every value (FR-005).
