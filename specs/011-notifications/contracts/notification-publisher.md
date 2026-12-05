# Contract: Notification Publisher (Application interfaces)

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md) | **Data model**: [../data-model.md](../data-model.md)

The in-process contract that 003 uses now and 008, 012 and 013 use when they are built.

## `INotificationPublisher` (`Application/Notifications/Interfaces/INotificationPublisher.cs`)

```csharp
public interface INotificationPublisher
{
    /// Adds one notification per active recipient to the current unit of work, and queues the
    /// optional email for those who want it. Nothing is stored or sent unless the caller's
    /// IUnitOfWork.SaveChangesAsync succeeds.
    Task PublishAsync(NotificationRequest request, CancellationToken cancellationToken);
}

public sealed record NotificationRequest(
    NotificationType Type,
    IReadOnlyCollection<Guid> RecipientIds,
    object Payload,                                   // a record from Notifications/Payloads
    Func<Recipient, NotificationEmail>? Email = null, // null: in-app only; NotificationEmail.Of(message)
    string? CombineKey = null,                        // combinable types only (FR-008)
    Func<Recipient, string>? DedupKey = null);        // the digest only
```

Guarantees:

| # | Guarantee | Source |
|---|-----------|--------|
| 1 | Stored in the same save as the caller's change; nothing if it fails | FR-004 |
| 2 | Inactive or unknown recipients get nothing | Edge Cases, research R3 |
| 3 | A recipient appears once even if listed twice | research R1 |
| 4 | The email is queued only when `Email` is set **and** the recipient's `EmailNotificationsEnabled` is true | FR-005 |
| 5 | Each optional email carries the unsubscribe header and footer link | FR-006, research R10 |
| 6 | The email uses the recipient's preferred language, English otherwise | FR-010 |
| 7 | With `CombineKey`, an unread notification of the same type and key from the last 5 minutes is updated instead of a new one added | FR-008, research R7 |

`NotificationEmail.Of(new SomeEmail(...))` wraps an `IEmailMessage` so the publisher can queue it without
knowing its type (a static-abstract `TemplateName` can't be called through the interface).

**Caller rules**:
- Call it before `SaveChangesAsync`, in the use case. Endpoints never call it (FR-004).
- A use case that saves in parts (the digest) calls `IUnitOfWork.DiscardChanges()` after a failed part,
  so the next part doesn't carry its rows.
- Pass display data only in the payload (research R4).
- Leave out the user who caused the change unless the spec says they're notified.
- For a type whose email isn't optional (`InvitationReceived`), pass `Email = null` and send the email
  with `IEmailOutbox` directly in the same use case.

## `ISessionChangeNotifier` (003 FR-015)

```csharp
public interface ISessionChangeNotifier
{
    Task SessionScheduledAsync(Course course, CourseSession session, CancellationToken ct);
    Task SessionRescheduledAsync(Course course, CourseSession session,
        DateTimeOffset previousStartsAt, DateTimeOffset previousEndsAt, string? reason, CancellationToken ct);
    Task SessionCancelledAsync(Course course, CourseSession session, string? reason, CancellationToken ct);
}
```

Recipients: the course's Active-enrollment students. Called by the Create, Reschedule and Cancel
handlers right before `SaveChangesAsync`. A handler that returns a failure before saving doesn't call
it. Course archiving doesn't call it (research R2, Known Gap).

## `IUnsubscribeLinks`

```csharp
public interface IUnsubscribeLinks
{
    UnsubscribeLinks For(Guid userId);    // (Uri OneClickUrl, Uri PageUrl)
    Guid? Verify(string token);           // the user ID, or null for any invalid token
}
```

Implemented by `Infrastructure/Notifications/SignedUnsubscribeLinks.cs`. The publisher uses `For` to fill `EmailOptions.UnsubscribeUrl` (one-click, API) and
`EmailOptions.UnsubscribePageUrl` (page, frontend). The unsubscribe use case uses `Verify`.

## Plugging in a later feature

| Feature | Steps |
|---------|-------|
| 012 materials | Add `IMaterialNotifier` in `Application/Notifications/Services`, raising `MaterialAdded` with `CombineKey = $"material:{courseId}"` and no email at publish time, plus `FaqUpdated` and `MaterialRejected`. Add the email types and templates (009 "Adding an email type"). For `MaterialAdded`, schedule a delayed job at the end of the 5-minute window that reads the combined notification and queues one email per recipient who still wants email. |
| 013 recordings | Add `IRecordingNotifier` raising `RecordingAvailable` to Active students and the course teacher, with an email type and templates. |
| 008 invitations | In the send handler, for a registered student, publish `InvitationReceived` with `Email = null`; 008's own invitation email goes out regardless of the preference. |
| 014 profiles | Add the preferred language column; `RecipientDirectory` reads it. No caller changes. |

Each later feature adds its notifier's unit tests and, for emails, its templates to the 009 template set
test.

## Recurring jobs

| ID | Default cron (UTC) | Job |
|----|--------------------|-----|
| `notifications.daily-digest` | `0 7 * * *` | Runs `SendDailyDigestsCommand` (research R6) |
| `notifications.cleanup` | `15 4 * * *` | Deletes notifications older than 180 days (FR-009) |

Both can be overridden with 015's `Jobs:Recurring:<id>`.
