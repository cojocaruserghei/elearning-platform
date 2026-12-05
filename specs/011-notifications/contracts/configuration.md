# Contract: Notifications Configuration

**Feature**: [../spec.md](../spec.md) | **Plan**: [../plan.md](../plan.md)

The hand-off between Backend (settings) and Platform (`.env.example`, docs), per AGENTS.md.

## `Notifications` section (`NotificationSettings`, validated on start)

| Key | Type | Default | Rules |
|-----|------|---------|-------|
| `Notifications:ApiPublicBaseUrl` | URL | — | Required; absolute http or https; the API's public origin, used for the one-click `List-Unsubscribe` URL (research R10) |
| `Notifications:Unsubscribe:Keys` | list of `{ Id, Secret }` | — | At least one; `Id` 1–255 and unique; `Secret` base64 of at least 32 bytes; **secret store only** outside Development (research R9) |
| `Notifications:Retention` | TimeSpan | `180.00:00:00` | At least 1 day (FR-009) |
| `Notifications:Digest:BatchSize` | int | 50 | 1–500; users per save (research R6) |

The footer link uses 009's `Email:PublicBaseUrl` (`{Email:PublicBaseUrl}/unsubscribe?token=…`).

Outside Development, startup fails when:
- `ApiPublicBaseUrl` is missing
- no key is configured
- a key's secret is the published development secret below

### Development (`src/EducationPlatform.Api/appsettings.Development.json`)

```json
"Notifications": {
  "ApiPublicBaseUrl": "http://localhost:5253",
  "Unsubscribe": {
    "Keys": [ { "Id": 1, "Secret": "<a fixed base64 value marked DEVELOPMENT ONLY>" } ]
  }
}
```

The development secret is public on purpose, so local unsubscribe links work after a restart. The
validator refuses it in every other environment.

### Production

Set the values with environment variables, for example
`Notifications__Unsubscribe__Keys__0__Id=1` and `Notifications__Unsubscribe__Keys__0__Secret=...`, or
with user secrets. `.env.example` lists the names with empty values.

**Rotating the key**: add a key with a higher `Id` (it signs from then on), keep the old one so existing
links keep working, and remove the old one only when links signed with it may stop working.

## Rate limiting

Policy `unsubscribe`: fixed window, 10 requests per minute per client IP, 429 when exceeded. Built like
006's catalog limiter.

## Platform changes

- `.env.example`: the `Notifications__*` names above, empty, with a comment that values go in user
  secrets or the environment.
- `docs/notifications.md` (new):
  - the settings table and key rotation
  - running the digest by hand (Hangfire dashboard, or `Jobs:Recurring:notifications.daily-digest`)
  - reading notification emails in Mailpit
  - what the unsubscribe links do
- `docs/background-jobs.md`: add the two jobs to the Recurring jobs table.

No compose or AppHost change.
