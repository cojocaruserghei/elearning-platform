# Feature Specification: Email Delivery

**Feature Branch**: `009-email-delivery` (not created yet)

**Created**: 2026-12-04

**Status**: Implemented (2026-12-05; quickstart §3–§8 not yet run by hand)

**Input**: Flow modeling, 2026-12-04. Invitations (008), the daily digest and change notifications (011)
all need email, and the platform can't send any today: there is no `IEmailSender`, no SMTP settings and
no mail service in `compose.yaml` or AppHost.

**Depends on**:
- [015-background-jobs](../015-background-jobs/spec.md): emails are sent in the background with retries.
- [014-user-profiles](../014-user-profiles/spec.md): each user's preferred language.

**Used by**: [008-course-invitations](../008-course-invitations/spec.md),
[011-notifications](../011-notifications/spec.md), [012-course-materials](../012-course-materials/spec.md),
[013-session-recordings](../013-session-recordings/spec.md). Later: 005 email confirmation and password
reset.

## Clarifications

### Session 2026-12-04

- Q: Which languages? → A: en, ro and ru, picked from the recipient's stored preferred language, with English as the fallback.
- Q: Should a slow mail server block requests? → A: No. Emails are queued with the business change and sent by a background job.
- Q: What runs locally? → A: Mailpit in `compose.yaml` and AppHost catches all mail, with a web UI to read it.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Queue and send an email (Priority: P1)

A use case asks for an email. It is stored in the same save as the business change and sent shortly
after by a background job.

**Why this priority**: Every email feature builds on it.

**Independent Test**: Trigger an invitation locally and see the email in Mailpit within 30 seconds.

**Acceptance Scenarios**:

1. **Given** a use case that calls `IEmailOutbox.Enqueue(template, recipient, model, language)`, **When** the use case saves, **Then** an `OutgoingEmail` row is stored in the same transaction.
2. **Given** the use case's save fails, **Then** no email is stored or sent.
3. **Given** a Pending email, **When** the send job runs, **Then** it renders the template and sends it through `IEmailSender`, and marks it Sent.
4. **Given** the SMTP server fails, **Then** the email is retried with backoff (1, 5, 15, 60 minutes), then marked Failed after 5 attempts and logged.
5. **Given** two API instances, **Then** each email is sent at most once (the sending job claims the row with a conditional status update first; 015 outbox pattern).

---

### User Story 2 - Localized templates (Priority: P1)

Each email type has a subject and body in en, ro and ru.

**Independent Test**: Set a user's language to ro, trigger a digest, and see the Romanian template.

**Acceptance Scenarios**:

1. **Given** a recipient with preferred language `ro`, **Then** the ro template is used.
2. **Given** no stored language, or an unregistered email address, **Then** English is used, except for invitations, which use the teacher's chosen language if given, else English.
3. **Given** any template, **Then** it has an HTML body and a plain-text body, and all user-provided text is HTML-encoded.

---

### User Story 3 - Local mail catcher (Priority: P2)

A developer runs the platform and reads every sent email in Mailpit.

**Acceptance Scenarios**:

1. **Given** `docker compose up` or the AppHost, **Then** Mailpit runs with SMTP and a web UI, and the API is configured to use it in Development.
2. **Given** Production, **Then** SMTP host, port, user, password, TLS and From address come from configuration and secrets.

### Edge Cases

- A recipient's address is rejected permanently by the server (5xx): marked Failed at once, not retried.
- Template rendering fails: marked Failed with the error, not retried.
- Thousands of digest emails at 07:00 UTC: the send job processes them in batches (e.g. 100 per run) and respects a configurable rate limit per minute.
- Sent emails are deleted 30 days after sending to keep personal data short-lived.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Application layer MUST expose `IEmailOutbox` (queue an email in the current unit of work). Infrastructure MUST implement `IEmailSender` with SMTP (MailKit).
- **FR-002**: Emails MUST be stored in the same transaction as the change that caused them, and sent by a 015 background job: one enqueued right after commit, with a one-minute sweep for any Pending email it missed.
- **FR-003**: Sending MUST retry transient failures up to 5 attempts with backoff, then mark the email Failed.
- **FR-004**: Each email MUST be sent at most once, even with several API instances.
- **FR-005**: Templates MUST exist in en, ro and ru, with HTML and plain-text bodies, and MUST encode user text.
- **FR-006**: Emails that 011 marks as optional MUST include the signed one-click unsubscribe link and the `List-Unsubscribe` header (011 FR-006).
- **FR-007**: SMTP settings MUST come from options and user secrets or environment variables, never from source code.
- **FR-008**: Sent and Failed emails MUST be deleted 30 days after their last attempt.

### Key Entities

- **OutgoingEmail** (NEW, Infrastructure persistence): `Id`, `Template`, `ToAddress`, `Language`, `ModelJson`, `Status` (Pending, Sent, Failed), `Attempts`, `NextAttemptAt`, `LastError?`, `CreatedAt`, `SentAt?`.

## Roles & Access *(mandatory)*

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| Queue emails | system only | system only | system only | through use cases |

No HTTP endpoints. An admin view of failed emails is out of scope.

## Data & Migrations

- **New or changed data**: `OutgoingEmails` table with an index on `(Status, NextAttemptAt)`.
- **Existing data**: none.
- **Retention / deletion**: FR-008.

## Platform Work

- Add `axllent/mailpit` to `compose.yaml` (SMTP 1025, UI 8025) and to AppHost.
- Add `Email:*` settings to `.env.example` and `docs/`.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 99% of emails are handed to the SMTP server within 60 seconds of the business change.
- **SC-002**: No email is sent twice when two API instances run (tested with two instances).
- **SC-003**: Every template exists in all three languages (a unit test checks the template set).

## Assumptions

- No bounce handling or delivery tracking in this version.
- One shared From address for all emails, configured per environment.

## Known Gaps

| # | Gap | Notes |
|---|-----|-------|
| 1 | The recipient's preferred language isn't looked up | Callers pass `EmailOptions.Language`; a stored preference waits for 014's `IUserLanguageProvider` (research R8) |
| 2 | Optional emails and the signed unsubscribe URL | Resolved by [011](../011-notifications/spec.md): it signs the URLs, adds `EmailOptions.UnsubscribePageUrl` for the footer, and serves the one-click endpoint |
| 3 | No admin view or requeue for Failed emails | Operators find a failure through the Error log's email ID and the `OutgoingEmails` row |
| 4 | No bounce handling or delivery tracking | Spec Assumptions |
| 5 | An interrupted send is Failed, not retried | A row still Sending after `ClaimTimeout` may or may not have reached the server, so it isn't sent again (research R6) |
| 6 | The one HTTP surface is the Development-only test endpoint | `POST /api/dev/test-email`, AdminOnly, absent outside Development (research R11) |
| 7 | SPF, DKIM and DMARC | DNS records for the From domain are set up by operations with the chosen provider |
| 8 | The provider's data processing agreement, data location and EU transfers | To settle with the provider before production, since recipient addresses and email content leave the platform |
| 9 | Copies kept by the provider | The outbox clears the model after sending and deletes rows after 30 days; what the SMTP provider keeps is outside this feature |
| 10 | Quickstart §3–§8 haven't been run by hand | The automated checks cover the same paths, including a real send to a Mailpit container (tasks T050) |
