# Notifications

In-app notifications, the morning digest and their optional emails
([spec 011](../specs/011-notifications/spec.md)). A use case calls `INotificationPublisher` before its own
save, so each notification is stored in the same transaction as the change that caused it. Emails go
through the 009 outbox ([email.md](email.md)). How a later feature raises its own notifications is in
[contracts/notification-publisher.md](../specs/011-notifications/contracts/notification-publisher.md).

## What users get

| Notification | Who | Email |
|--------------|-----|-------|
| Session scheduled, rescheduled, cancelled | The course's Active students | Yes, unless they turned email off |
| Daily digest | Teachers and Active students with a session today from 07:00 UTC | Yes, unless they turned email off |
| Course invitation ([spec 008](../specs/008-course-invitations/spec.md)) | In-app for invited registered students; email for every invited student or address | Always. It is not optional, so turning email off doesn't stop it |

The bell in the header polls the unread count every 60 seconds while the tab is visible. Users turn
optional emails off in **Settings → Notifications** or with the unsubscribe link in any optional email.
Account emails such as password resets are not optional and always go out.

## Settings

All settings live in the `Notifications` section and are checked when the API starts. The full list is
in [contracts/configuration.md](../specs/011-notifications/contracts/configuration.md).

| Setting | Default | Notes |
|---------|---------|-------|
| `Notifications:ApiPublicBaseUrl` | none | Required. The API's public origin, used for the one-click unsubscribe URL |
| `Notifications:Unsubscribe:Keys` | none | At least one `{ Id, Secret }`. `Id` 1-255, unique. `Secret` is base64 of at least 32 bytes |
| `Notifications:Retention` | 180 days | Notifications older than this are deleted |
| `Notifications:Digest:BatchSize` | 50 | Users saved together by the digest, 1-500 |

The footer unsubscribe link uses 009's `Email:PublicBaseUrl` (the frontend's origin).

`appsettings.Development.json` has a signing key marked DEVELOPMENT ONLY. It is public on purpose, so
local unsubscribe links keep working after a restart. Startup fails outside Development if that key is
configured, if no key is configured, or if `ApiPublicBaseUrl` is missing. Elsewhere, set the values as
environment variables or with user secrets; `.env.example` lists the names:

```powershell
$bytes = [byte[]]::new(32); [Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
[Convert]::ToBase64String($bytes)
```

### Rotating the signing key

1. Add a key with a higher `Id` (for example `Notifications__Unsubscribe__Keys__1__Id=2` and its
   `Secret`). The highest `Id` signs every new link from then on.
2. Keep the old key: links in emails already sent still verify with it.
3. Remove the old key only when you accept that links signed with it stop working (they then show the
   "link isn't valid" message, and the user can still change the setting in Settings).

## Running the digest by hand

The digest runs at 07:00 UTC (`notifications.daily-digest`). It covers the run's UTC date, from 07:00 to
midnight, and adds at most one digest per user per day, so running it again adds nothing.

- In the Hangfire dashboard (`http://localhost:5253/hangfire`, Development only): **Recurring Jobs**,
  select `notifications.daily-digest`, **Trigger now**.
- Or run it every minute while testing, as described in
  [background-jobs.md](background-jobs.md#running-a-recurring-job-every-minute-while-testing), with the ID
  `notifications.daily-digest`.

The log line `Daily digest for {date}: {created} created, {skipped} already existed.` shows what a run did.

## Reading notification emails locally

Every email goes to Mailpit in Development (`http://localhost:8025`). Times in notification emails are in
UTC and labeled so, until user time zones exist (014). Each optional email has:

- a `List-Unsubscribe` header with the one-click API URL, and
  `List-Unsubscribe-Post: List-Unsubscribe=One-Click`, so mail clients can show their own unsubscribe
  button;
- a footer link to the frontend's `/unsubscribe` page.

## The two unsubscribe links

Both carry the same signed token, which names the user and the key that signed it. It never expires, and
it only turns optional emails off.

| Link | Who uses it | What happens |
|------|-------------|--------------|
| `{ApiPublicBaseUrl}/api/notifications/unsubscribe?token=...` | Mail clients (RFC 8058 one-click POST) | Email is turned off at once; 204 |
| `{Email:PublicBaseUrl}/unsubscribe?token=...` | People, from the footer | The page asks first and changes nothing until the button is clicked, so link scanners don't unsubscribe anyone |

The API endpoint is anonymous and limited to 10 requests per minute per client IP (policy
`unsubscribe`). Any token that doesn't verify gets the same 400 ("Invalid unsubscribe link"), and the
answer never says whether a user exists. Tokens are never logged.

## Retention

`notifications.cleanup` runs at 04:15 UTC and deletes notifications older than
`Notifications:Retention` in batches. Deleting a user deletes their notifications and preferences.
