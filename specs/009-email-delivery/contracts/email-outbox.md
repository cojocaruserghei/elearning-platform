# Contract: Email Outbox (Application interface)

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md) | **Data model**: [../data-model.md](../data-model.md)

009 exposes no business HTTP API. Its contract is the in-process interface that other features call,
plus the rules for adding a new email type. 008, 011, 012 and 013 build against this page.

## `IEmailOutbox` (`Application/Common/Email/IEmailOutbox.cs`)

```csharp
public interface IEmailOutbox
{
    /// Queues an email in the current unit of work. Nothing is stored until the caller's
    /// IUnitOfWork.SaveChangesAsync succeeds; if it fails, nothing is stored or sent.
    /// Returns the email's ID.
    Guid Enqueue<TMessage>(TMessage message, EmailRecipient to, EmailOptions? options = null)
        where TMessage : IEmailMessage;
}
```

Guarantees:

| # | Guarantee | Source |
|---|-----------|--------|
| 1 | Stored in the same transaction as the caller's save | FR-002, US1 scenarios 1 and 2 |
| 2 | Handed to SMTP within about 60 seconds when the server is up | SC-001 |
| 3 | Sent at most once, with any number of API instances | FR-004, SC-002 |
| 4 | Transient failures retried at 1, 5, 15 and 60 minutes, then Failed | FR-003 |
| 5 | A permanent rejection or template error → Failed at once | Edge Cases |
| 6 | The model is rendered in `options.Language`, normalized to en, ro or ru, with English as the fallback | US2, research R8 |
| 7 | Every model value is HTML-encoded in the HTML body | FR-005 |
| 8 | `options.UnsubscribeUrl` adds `List-Unsubscribe` and `List-Unsubscribe-Post` headers and a footer link | FR-006, research R10 |

**Caller rules**:
- Call `Enqueue` **before** `SaveChangesAsync`, in the same handler.
- Pass display values only. A secret in the model (such as an invitation link) is acceptable: it's
  cleared once the email is Sent or Failed (research R9).
- Don't call `Enqueue` from an endpoint. Use cases own email, the same way 011 FR-004 says for
  notifications.
- `Enqueue` throws `ArgumentException` for a blank or malformed address. Validate user input before
  calling it, and report a bad address as a business outcome (as 008 does with `invalidEmail`).

## Adding an email type (for 008, 011, 012, 013)

1. Add a sealed record in the feature's Application folder, for example
   `Application/CourseInvitations/Emails/CourseInvitationEmail.cs`. It implements `IEmailMessage`,
   with `public static string TemplateName => "CourseInvitation";`.
2. Add nine files under `Infrastructure/Email/Templates/CourseInvitation/`: `en`, `ro` and `ru`, each
   with `.subject.liquid`, `.html.liquid` and `.txt.liquid`. Model members are camelCase
   (`{{ courseTitle }}`). The layout wraps the body.
3. Add a sample model to `EmailTemplateSetTests`, or let it build one by reflection from the record's
   constructor. The test fails until all nine files exist and render.
4. Call `emailOutbox.Enqueue(new CourseInvitationEmail(...), new EmailRecipient(address), new EmailOptions(language))`
   in the use case.

## Development-only endpoint

### `POST /api/dev/test-email`

Mapped only when `ASPNETCORE_ENVIRONMENT=Development`. **Policy**: `AdminOnly`.

**Request**: `{ "to": "someone@example.com", "language": "ro" }`. `language` is optional.

**202 Accepted**: `{ "emailId": "guid" }`.

**Errors**: 400 for an invalid address, 401, 403. The route doesn't exist outside Development (404).

## Telemetry

- **Meter** `EducationPlatform.Email`: counters `email.sent`, `email.retried`, `email.failed`, each
  tagged `template`.
- **Logs**: they carry the email ID and template name, never the address or model.
