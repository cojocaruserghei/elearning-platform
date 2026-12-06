# File storage and virus scanning

Course materials ([spec 012](../specs/012-course-materials/spec.md)) are stored outside PostgreSQL, in
S3-compatible storage or Azure Blob Storage, and every upload is scanned by ClamAV before students can
see it. The database keeps one `CourseMaterials` row per file with its storage key and scan status.

## Local services

`docker compose up -d rustfs clamav` starts:

| Service | Ports | Notes |
|---------|-------|-------|
| `rustfs` | 9000 (S3 API), 9001 (console at `/rustfs/console/`) | [RustFS](https://rustfs.com), an S3-compatible server. Credentials `RUSTFS_ACCESS_KEY` / `RUSTFS_SECRET_KEY`, default `education` / `dev_password_change_me` |
| `clamav` | 3310 (clamd) | Needs about 1.5 GB of memory. The first start downloads the signatures and takes a few minutes; wait until `docker compose ps clamav` reports `healthy`. `freshclam` inside the container keeps the signatures current |

Both are bound to 127.0.0.1. The AppHost lists them as external services.

## Settings

`appsettings.Development.json` points at the local services with the compose defaults. Those keys are
for local RustFS only and are public on purpose. Elsewhere, set the values as environment variables or
user secrets (`.env.example` lists the names), never in `appsettings*.json`.

| Setting | Default | Notes |
|---------|---------|-------|
| `Storage:Provider` | none | Required: `S3` (RustFS or another S3-compatible server, AWS S3) or `AzureBlob` |
| `Storage:CourseQuotaBytes` | 1073741824 (1 GB) | Per course, counting files waiting for a scan and clean files |
| `Storage:CreateBucketOnStartup` | `false` | `true` in Development. Elsewhere an operator creates the bucket or container before the API starts |
| `Storage:S3:ServiceUrl` | none | For RustFS, for example `http://localhost:9000`. Leave empty for AWS S3 and set `Region` |
| `Storage:S3:PublicServiceUrl` | `ServiceUrl` | The origin browsers use for download links, when it differs from the one the API uses |
| `Storage:S3:Region` | `us-east-1` | Sent when the API creates the bucket. RustFS refuses a bucket in another region than its own (`us-east-1` unless `RUSTFS_REGION` is set) |
| `Storage:S3:Bucket` | none | Required for `S3` |
| `Storage:S3:AccessKey`, `Storage:S3:SecretKey` | none | Required for `S3` |
| `Storage:S3:ForcePathStyle` | `false` | `true` for RustFS, which serves path-style requests only unless `RUSTFS_SERVER_DOMAINS` is set |
| `Storage:AzureBlob:ConnectionString` | none | Required for `AzureBlob`; must contain an account key so download links can be signed |
| `Storage:AzureBlob:Container` | none | Required for `AzureBlob` |
| `ClamAv:Host`, `ClamAv:Port` | `localhost`, `3310` | |
| `ClamAv:TimeoutSeconds` | 60 | Per scan |

Switching from RustFS to AWS S3 or Azure needs only these settings (012 SC-003).

## Rules for the bucket

- **No versioning.** A deleted material must be gone from storage. Turn object versioning off on the
  bucket or container.
- **Private.** No public access. Browsers download through links signed for 5 minutes, issued by the API
  after its access check.
- **Backups** follow the provider's retention policy. A file deleted by staff can live on in provider
  backups until they expire.
- The storage provider is a data processor for the uploaded files. Pick its region accordingly.
- **Recordings** (spec 013) share the bucket under `recordings/`. The player fetches their segments from
  the browser, so the bucket needs a CORS rule for the frontend's origin in every environment; see
  [session-recordings.md](session-recordings.md#bucket-cors). Recordings don't count toward the quota.

## Scanning

Each upload is stored as `Pending`, then a background job (`ScanCourseMaterialJob`, up to 10 attempts)
streams it to clamd:

- **Clean**: students can list and download it, and they get a `MaterialAdded` notification.
- **Infected**: the file is deleted from storage, the row stays as `Infected` for history, and the
  uploader gets `MaterialRejected`. The signature name goes to the log only.
- **ClamAV down**: the file stays `Pending` and hidden, and the job retries. The recurring job
  `materials.rescan-pending` (every 10 minutes) schedules a new scan for every file still `Pending`
  after 10 minutes and logs an error for every file `Pending` for more than 24 hours.

The health endpoint reports storage and ClamAV as `Degraded`, not `Unhealthy`, when they are down:
the rest of the API keeps working.

## Avatars

014 stores profile pictures in the same bucket, under the user's prefix:

| Key | What |
|-----|------|
| `users/{userId}/avatars/{uploadId}/original` | the upload as sent, until its scan finishes |
| `users/{userId}/avatars/{uploadId}.webp` | the 256x256 WebP shown as the avatar |

`uploadId` is a version 7 GUID, so it also records when the upload started.

- **Upload** (`PUT /api/me/avatar`, at most 2 MB, JPEG, PNG or WebP checked by extension and first
  bytes): the original is stored, the user's avatar goes `Pending`, and `ProcessAvatarUploadJob` (up
  to 10 attempts) runs. The old avatar stays visible meanwhile.
- **Scan, then resize**: the job scans the original with clamd first. An infected or unreadable file
  makes the upload `Rejected`; the signature goes to the log only. A clean file is decoded with
  SkiaSharp (refused above 4096 pixels on a side before decoding), turned upright from its EXIF
  orientation, cropped to a centered square, resized and written as WebP. The WebP has no EXIF data.
  Then the original and the previous avatar are deleted.
- **A newer upload wins**: the job only completes when the user's pending key is still its own;
  otherwise it deletes its files.
- **Links**: avatars are served with signed URLs valid for `AvatarLinkMinutes` (60). An expired link
  falls back to the initials in the UI.
- **ClamAV down**: the upload stays `Pending` and the job retries. The recurring job
  `profiles.rescan-pending-avatars` (every 15 minutes) schedules the job again for each upload still
  `Pending` after `PendingRescanAfterMinutes`.
- **Remove** (`DELETE /api/me/avatar`): the avatar and any pending original are deleted with
  `DeleteStoredFileJob`.

Settings, section `Profiles`:

| Setting | Default | Meaning |
|---------|---------|---------|
| `AvatarMaxBytes` | 2097152 | upload limit |
| `AvatarMaxPixels` | 4096 | largest width and height decoded |
| `AvatarSize` | 256 | side of the square WebP |
| `AvatarLinkMinutes` | 60 | lifetime of the signed URL |
| `PendingRescanAfterMinutes` | 10 | age after which the sweep schedules a pending upload again |

## Tests

The integration tests start RustFS (the same image as `compose.yaml`) and Azurite with Testcontainers. Tests marked
`[Trait("Category", "RequiresClamAv")]` scan the EICAR test string with a real ClamAV on
`localhost:3310`. Skip them when it isn't running:

```powershell
dotnet test tests/EducationPlatform.IntegrationTests/EducationPlatform.IntegrationTests.csproj --filter "Category!=RequiresClamAv"
```
