# Session recordings

Every live session is recorded ([spec 013](../specs/013-session-recordings/spec.md)). When a session
starts, the API asks LiveKit Egress to record the room with a custom layout page and write HLS (a
playlist and 6-second video segments) into the file storage bucket under
`recordings/{courseId}/{sessionId}/{recordingId}/`. LiveKit tells the API how the recording ended through a
signed webhook. Readers of the course (Admins, the course's teacher and students with an Active
enrollment) watch it through short-lived signed links; there is no download.

## Local services

`docker compose up -d postgres redis livekit egress rustfs` starts what recordings need:

| Service | Ports | Notes |
|---------|-------|-------|
| `livekit` | 7880-7882 | Now uses Redis (`infra/livekit/livekit.yaml`, `redis`), so egress can find it, and posts webhooks to `http://host.docker.internal:5253/api/webhooks/livekit` |
| `egress` | 9091 (health, 127.0.0.1) | `livekit/egress`, configured by `infra/livekit/egress.yaml`. Runs Chrome inside the container and needs `SYS_ADMIN`. One recording uses about 2 CPU cores and 2-4 GB of memory, so a machine records only a few sessions at once |
| `redis` | 6379 | Shared by the API, LiveKit and egress |
| `rustfs` | 9000 | Egress uploads the HLS files here as `http://rustfs:9000` |

The layout page is served by the Vite dev server. Run `npm run dev` in
`frontend/education-platform-web` while recording locally; egress loads
`http://host.docker.internal:5173/recording-layout.html` (the dev server allows that host name). Docker
Desktop sends `host.docker.internal` to the host's IPv4 loopback, so the dev server listens on `127.0.0.1`
(`vite.config.ts`); bound to `localhost` alone, Node listens on `::1` only and egress gets
`ERR_CONNECTION_REFUSED`. The API already listens on `127.0.0.1:5253`, which is how the webhooks arrive.

A recording stops after 4 hours (`session_limits` in `egress.yaml`).

## Settings

| Setting | Default | Notes |
|---------|---------|-------|
| `Recordings:LayoutUrl` | none | Required. The layout page as egress sees it. Locally `http://host.docker.internal:5173/recording-layout.html`; in production `https://<frontend host>/recording-layout.html` |
| `Recordings:EgressStorageEndpoint` | `Storage:S3:ServiceUrl` | The S3 endpoint as egress sees it. Locally `http://rustfs:9000`. Leave empty for AWS S3 |
| `Recordings:PlaybackLinkMinutes` | 10 | 1-10. How long a playback link and its segment links work |
| `Recordings:Playback:Keys` | none | Required. A list of `{Id, Secret}`; the first signs, all verify. Each secret at least 32 bytes. `appsettings.Development.json` has a published `dev` key for local work only; anywhere else, set real keys in environment variables or a secret store, never in `appsettings*.json` |
| `Storage:CorsOrigins` | empty | Frontend origins allowed to `GET` from the bucket. Applied when the API creates the bucket (Development only) |
| `LiveKit:ApiKey`, `LiveKit:ApiSecret` | existing | Also verify the webhooks. The secret must be at least 32 bytes |

Locally, the `dev` key in `appsettings.Development.json` works as it is. To use your own instead, put it
first so it signs (user secrets override the same index):

```powershell
dotnet user-secrets set "Recordings:Playback:Keys:0:Id" "mine" --project src/EducationPlatform.Api
dotnet user-secrets set "Recordings:Playback:Keys:0:Secret" "<at least 32 random characters>" --project src/EducationPlatform.Api
```

## Webhook

LiveKit posts every room event to `POST /api/webhooks/livekit`, signed with the API key and secret. The
API checks the signature and the body hash before acting and answers 401 otherwise. Only egress events
change anything. In production, point `webhook.urls` in the LiveKit server config at the API's public
URL. A recurring job (`recordings.reconcile`, every 10 minutes) asks egress about recordings that a
missed webhook left open.

## Bucket CORS

hls.js in the browser fetches the video segments straight from storage, so the bucket must allow `GET`
from the frontend's origin in **every environment**:

- Development: the API sets it from `Storage:CorsOrigins` when it creates the bucket.
- Elsewhere: set it on the bucket (S3 CORS configuration, or the Azure storage account's Blob service
  CORS rules): allowed origin the frontend URL, method `GET`, header `Range`, max age 600 seconds.

## Layout page in production

`recording-layout.html` is built with the SPA (`npm run build`) and must be served from the same place as
the SPA, reachable from the egress containers. It needs no sign-in: egress adds the LiveKit URL and a
recorder token to its query string.

## Retention and deletion

Recordings are kept until an Admin deletes one (`DELETE /api/recordings/{recordingId}`, or Delete on the
course's Recordings list). Only Ready and Failed recordings can be deleted. They don't count toward the
course quota. Deleting marks the row `Deleted` and removes the files in a background job
(`DeleteRecordingFilesJob`, up to 10 attempts). Watch the bucket's size: it grows with every
session.

## Quickstart prerequisites

1. `docker compose up -d postgres redis livekit egress rustfs mailpit`.
2. A playback key: the `dev` key in `appsettings.Development.json` is enough (above).
3. The API (`dotnet run --project src/EducationPlatform.AppHost`) and `npm run dev` in the frontend.
4. `docker compose logs egress` shows it connected to Redis.

Then follow [specs/013-session-recordings/quickstart.md](../specs/013-session-recordings/quickstart.md).
