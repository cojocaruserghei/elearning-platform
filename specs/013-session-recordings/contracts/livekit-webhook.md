# Contract: LiveKit webhook

**Feature**: [../spec.md](../spec.md) | **Research**: [../research.md](../research.md) R3

## `POST /api/webhooks/livekit`

**Anonymous**, `src/EducationPlatform.Api/Endpoints/Recordings/LiveKitWebhookEndpoint.cs`. LiveKit
posts every room event here (`infra/livekit/livekit.yaml`, `webhook.urls`).

**Request**: `Content-Type: application/webhook+json`, the event as protobuf JSON, and
`Authorization: <JWT>`. The JWT is signed with the LiveKit API secret, its issuer is the API key, and its
`sha256` claim is the Base64 SHA-256 of the exact body bytes.

The endpoint reads the raw body (no model binding) and the header, and sends
`HandleLiveKitWebhookCommand(byte[] Body, string? Authorization)`.

| Case | Status | Effect |
|------|--------|--------|
| Missing or bad JWT, wrong key, expired, or body hash mismatch | 401 | Nothing |
| Valid, not an egress event | 200 | Nothing |
| Valid egress event for an unknown egress ID | 200 | Logged at Debug |
| Valid event for a finished recording (Ready, Failed, Deleted) | 200 | Nothing |
| `egress_started` | 200 | `CorrectStartTime(egress.started_at)` |
| `egress_updated`, status `EGRESS_ENDING` | 200 | `MarkProcessing()` |
| `egress_ended`, `EGRESS_COMPLETE`, or `EGRESS_LIMIT_REACHED` with segments | 200 | `Complete(...)`, start time from the playlist, `RecordingAvailable` published, `RecordingStateChanged` sent |
| `egress_ended`, `EGRESS_FAILED`, `EGRESS_ABORTED`, or `LIMIT_REACHED` without segments | 200 | `Fail(error)`, `RecordingStateChanged` sent |
| Concurrency conflict while saving | 500 | LiveKit retries |

**Values read from `EgressInfo`**: `egress_id`, `status`, `started_at`, `ended_at` (nanoseconds since
the epoch), `error`, and from `segment_results[0]`: `playlist_name` (the key of the playlist in the
bucket), `duration` (nanoseconds), `size` (bytes), `segment_count`.

The body, the JWT and storage keys are never logged.
